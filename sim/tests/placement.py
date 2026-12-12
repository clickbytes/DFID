"""Exact accounting checks for the optional, uncalibrated placement model."""
import json
from pathlib import Path
import subprocess
import tempfile

sim = Path(__file__).resolve().parents[1]
protocol = json.loads((sim / 'protocols/placement-v1.json').read_text())
single = dict(id=0, read_bytes=2, write_bytes=1, operations=5, depends_on=[])


def place(tiles, code=0, **changes):
    with tempfile.TemporaryDirectory() as work:
        source, config = (Path(work) / x for x in ('trace', 'protocol'))
        source.write_text(json.dumps(dict(schema='dfid-trace/2', tiles=tiles)))
        config.write_text(json.dumps(protocol | changes))
        p = subprocess.run([sim / 'dfid', 'machine', 'placement', source, config],
                           capture_output=True, text=True, timeout=10)
        assert p.returncode == code, p.stderr
        if code:
            assert p.stderr and not p.stdout
            return
        output = json.loads(p.stdout)
        assert output['ranking_status'] == 'WITHHELD'
        assert output['operations'] == sum(t['operations'] for t in tiles)
        runs = output['runs']
        assert [x['policy'] for x in runs] == ['fixed-cpu', 'fixed-local', 'adaptive']
        for run in runs:
            rows = run['decisions']
            assert sorted(x['id'] for x in rows) == sorted(t['id'] for t in tiles)
            assert run['link_bytes'] == sum(x['cost']['link_bytes'] for x in rows)
            assert run['metadata_bytes'] == sum(x['cost']['metadata_bytes'] for x in rows)
            assert run['controller_ns'] == sum(x['controller_ns'] for x in rows)
            assert all(x['end_ns'] - x['start_ns'] == x['cost']['service_ns'] for x in rows)
        return runs


# Control 16, coherence 8, commit 8. CPU moves three payload bytes. Local needs 32 metadata.
cpu, local, adaptive = place([single])
assert cpu['link_bytes'] == 35 and cpu['elapsed_ns'] == 8 + (120 + 3) + 1 + 1 + 10
assert local['link_bytes'] == 32 and local['elapsed_ns'] == 13 + (60 + 2) + 2 + 2 + 10
assert local['metadata_bytes'] == 32 and local['decisions'][0]['local_working_bytes'] == 288
assert adaptive['elapsed_ns'] == local['elapsed_ns'] + 15 and adaptive['local_tiles'] == 1

# Admission is charged even when the payload fits but padding plus the descriptor does not.
fixed, fallback, rejected = place([single], bank_working_bytes=287)
assert fixed == cpu
for run in (fallback, rejected):
    assert run['rejections'] == 1 and run['local_tiles'] == 0
    assert run['decisions'][0]['local_status'] == 'capacity-rejected'
    assert run['link_bytes'] == cpu['link_bytes'] + 16
    assert run['metadata_bytes'] == 32 and run['elapsed_ns'] > cpu['elapsed_ns']
assert rejected['elapsed_ns'] == fallback['elapsed_ns'] + 15
assert place([single], bank_working_bytes=288)[1] == local

# A compute-heavy input flips the greedy decision. The controller still pays for evaluation.
heavy = single | dict(operations=5000)
fixed, local, adaptive = place([heavy])
assert adaptive['local_tiles'] == 0 and adaptive['rejections'] == 0
assert adaptive['elapsed_ns'] == fixed['elapsed_ns'] + 5 + 15
assert local['elapsed_ns'] > fixed['elapsed_ns']

# Reverse order, remote staging, release delay, shared bank conflicts and determinism.
chain = [single | dict(id=1, depends_on=[0]), single | dict(release_ns=12)]
for run in place(chain):
    first, last = run['decisions']
    assert first['id'] == 0 and first['ready_ns'] == 12
    assert last['ready_ns'] == first['end_ns']
    assert last['cost']['interbank_bytes'] == 1
assert all(r['decisions'][-1]['cost']['interbank_bytes'] == 0 for r in place(chain, banks=1))
pair = [single, single | dict(id=1)]
assert place(pair) == place(pair[::-1])
assert place(pair, banks=1)[1]['elapsed_ns'] > place(pair, banks=2)[1]['elapsed_ns']
place([single | dict(depends_on=[1]), single | dict(id=1, depends_on=[0])], code=2)
place([single | dict(release_ns=2**63 - 1)], code=2)
place([single], code=2, block_bytes=0)
place([single], code=2, schema='unknown')
print('PASS hypothetical placement accounting, admission, fallback, contention and abstention')
