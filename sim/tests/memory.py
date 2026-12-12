"""A1 deterministic checks. No hardware timings or new holdout exposures in CI."""
import hashlib
import json
import math
import statistics
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
profile = json.loads((root / 'protocols/memory-cache.json').read_text())


def run(*args, code=0):
    p = subprocess.run([root / 'dfid', 'memory', *map(str, args)], capture_output=True,
                       text=True, timeout=30)
    assert p.returncode == code, p.stderr
    if not code:
        return json.loads(p.stdout)
    assert p.stderr and not p.stdout


small = run('matrix', 2)
assert small['profile'] == dict(profile, warm=False)
assert small['verified_image_sum'] == 44
assert len(small['rows']) == 6
for row in small['rows']:
    column = row['order'] == 'column'
    # Separate line-aligned image. Eight source words fit one line in SoA and two in AoS.
    lines = 2 if row['layout'] == 'soa' else 3
    assert row['accesses'] == (12 if column else 28)
    assert row['l1_misses'] == row['l2_misses'] == row['l3_misses'] == lines
    assert row['ram_bytes'] == lines * 64
    assert row['modeled_ns'] == row['accesses'] + lines * (4 + 12 + 75)
# Nine columns across each of nine rows require one complete block and a partial block.
for side in [9, 16, 20, 32]:
    matrix = run('matrix', side)
    assert matrix == run('matrix', side)
    assert side**3 <= matrix['verified_image_sum'] <= 9 * side**3
    for row in matrix['rows']:
        assert row['accesses'] == side**2 + side**3 * (1 if row['order'] == 'column' else 3)
        assert row['accesses'] >= row['l1_misses'] >= row['l2_misses'] >= row['l3_misses']
        assert row['ram_bytes'] == (row['l3_misses'] + row['l3_writebacks']) * 64

with tempfile.TemporaryDirectory() as work:
    def inspect(side, order='column', layout='soa', code=0, **changes):
        path = Path(work) / 'settings.json'
        path.write_text(json.dumps(profile | changes))
        return run('inspect', side, order, layout, path, code=code)

    warm = inspect(2, warm=True)
    assert warm['l1_misses'] == warm['ram_bytes'] == 0
    assert warm['modeled_ns'] == 12

    # 0,4,W8,1,5,W9,2,6,W10,3,7,W11. Each access misses. Three dirty victims.
    levels = {x: dict(profile[x], sets=1, ways=1) for x in ('l1', 'l2', 'l3')}
    cells = inspect(2, line_bytes=4, banks=1, bank_row_bytes=4, sync_ns=7, **levels)
    assert cells['l1_misses'] == cells['l2_misses'] == cells['l3_misses'] == 12
    assert cells['l1_writebacks'] == cells['l2_writebacks'] == cells['l3_writebacks'] == 3
    assert cells['ram_bytes'] == 60 and cells['bank_conflicts'] == 11
    assert cells['sync_ns'] == 21
    assert cells['modeled_ns'] == 12 + 15 * (4 + 12 + 75) + 11 * 30 + 21

    base = inspect(16)
    remote = inspect(16, numa_nodes=2, remote_ns=40)
    assert base['remote_bytes'] == 0 and remote['remote_bytes'] == 8192
    assert remote['modeled_ns'] == base['modeled_ns'] + 128 * 40
    assert inspect(9, 'blocked', sync_ns=50)['sync_ns'] == 50
    assert inspect(9, 'plane', sync_ns=50)['sync_ns'] == 400
    for changes in [dict(l1=None), dict(l2=dict(sets=0, ways=2, ns=1)), dict(banks=0),
                    dict(line_bytes=3), dict(sync_ns=-1), dict(numa_nodes=0)]:
        inspect(2, code=2, **changes)
    inspect(2, order='garbage', code=2)
    inspect(2, layout='garbage', code=2)
    run('matrix', 129, code=2)
    run('matrix', 1, code=2)
print('PASS A1 scalar parity, trace accounting, LRU, dirty eviction, banks, synchronization and NUMA')

# Recompute the decision from the saved 2952 wall samples. Never retime holdouts.
archive = root / 'evidence/memory-a1'
protocol = root / 'protocols/memory-v1.json'
capture = json.loads((archive / 'capture.json').read_text())
assert hashlib.sha256((archive / 'capture.json').read_bytes()).hexdigest() == \
    '05ca5ac3fb2a7fc4434f654a0a8e3b62ab5349bb08c6e6fd94f9e520a69f0066'
assert hashlib.sha256(protocol.read_bytes()).hexdigest() == capture['protocol_sha256']
assert capture['protocol'] == json.loads(protocol.read_text())
assert capture['tiering'] == '0' and capture['ranking'] is None
assert len(capture['screens']) == 6
sums = {}
failures = []
for screen in capture['screens']:
    train = screen['training']
    held = screen['holdout']
    assert [r['side'] for r in train] == [16, 20, 24, 32, 64, 80, 112, 124, 128]
    assert [r['run']['side'] for r in held] == [40, 72, 104]
    for r in train + [item['run'] for item in held]:
        side = r['side']
        assert sums.setdefault(side, r['image_sum']) == r['image_sum']
        assert r['batch'] == math.ceil(65536 / side**3)
        w = r['wall']
        values = sorted(w['ns'])
        assert len(values) == 41 and min(values) > 0
        assert (w['p10'],w['median'],w['p90']) == (values[4],values[20],values[36])
        assert math.isclose(r['ns_per_voxel'], values[20] / side**3)
    speeds = {r['side']: r['ns_per_voxel'] for r in train}
    baseline = statistics.median(speeds.values())
    passed = True
    for test in held:
        n = test['run']['side']
        lo = max(k for k in speeds if k < n)
        hi = min(k for k in speeds if k > n)
        rate = (speeds[lo] * (hi-n) + speeds[hi] * (n-lo)) / (hi-lo)
        for expected, predicted, error in [(rate, 'interpolated_ns', 'median_absolute_percentage_error'),
                                           (baseline, 'baseline_ns', 'baseline_error')]:
            ns = expected * n**3
            assert math.isclose(test[predicted], ns)
            mape = statistics.median(100*abs(t-ns)/t for t in test['run']['wall']['ns'])
            assert math.isclose(test[error], mape)
        passed &= test['median_absolute_percentage_error'] <= 20
    reversed_order = any(a['run']['wall']['p90'] < b['run']['wall']['p10'] and
                         a['interpolated_ns'] > b['interpolated_ns'] for a in held for b in held)
    assert reversed_order == screen['reversed']
    assert (passed and not reversed_order) == screen['passed']
    if not screen['passed']:
        failures.append((screen['order'], screen['layout']))
assert failures == [('column', 'aos')] and not capture['passed']

# Compare all cold summaries and the primary warm stride diagnostic with the archived controls.
with tempfile.TemporaryDirectory() as work:
    cache = json.loads((archive / 'cache.json').read_text())
    assert set(cache) == {'16','20','124','128'}
    for n, result in cache.items():
        matrix = run('matrix', n)
        assert matrix['verified_image_sum'] == sums[int(n)] and matrix['rows'] == result['cold']
        assert inspect(n, warm=True) == result['warm'][0]
print('PASS A1 recorded raw timings, split, fit, negative result and stride replay')
