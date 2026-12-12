"""Independent checks for logical float64 projections under the placement model."""
import hashlib
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
spec = json.loads((root / 'protocols/placement-v1.json').read_text())


def experiment(config, code=0):
    with tempfile.TemporaryDirectory() as work:
        path = Path(work) / 'spec.json'
        path.write_text(json.dumps(config))
        p = subprocess.run([root/'dfid', 'experiment', 'placement', path],
                           capture_output=True, text=True, timeout=20)
        assert p.returncode == code, p.stderr
        if code:
            assert p.stderr and not p.stdout
            return
        return json.loads(p.stdout)


def ceil(n, d):
    return (n+d-1)//d


def trace_digest(n, per_tile):
    tiles = [dict(id=i, **per_tile, depends_on=[], release_ns=0, cached_read_bytes=0) for i in range(n)]
    raw = json.dumps(dict(schema='dfid-trace/2', tiles=tiles), separators=(',', ':'))
    return hashlib.sha256(raw.encode()).hexdigest()


study = experiment(spec)
assert study['ranking_status'] == 'WITHHELD' and study['hardware_ranking'] is None
params = {v['resource']: v['parameters'] for v in study['variants']}
assert params == dict(base=spec, link=spec | dict(link_bytes_per_ns=32),
                      memory=spec | dict(bank_bytes_per_ns=64),
                      compute=spec | dict(cpu_ops_per_ns=32, local_ops_per_ns=8))
assert [(r['side'], r['slabs']) for r in study['rows']] == [(n,k) for n in (16,32,64,128) for k in (1,4)]
for row in study['rows']:
    n, k = row['side'], row['slabs']
    tile = dict(read_bytes=8*n*n, operations=n*(n+k), write_bytes=8*n*k)
    assert row['workload'] == dict(tiles=n, **tile)
    assert all(row[field] == n*v for field, v in tile.items())
    digest = trace_digest(n, tile)
    payload = tile['read_bytes'] + tile['write_bytes']
    blocks = ceil(payload, spec['block_bytes'])
    footprint = blocks*(spec['block_bytes'] + spec['metadata_per_block'])
    assert row['local_working_bytes'] == footprint
    assert row['capacity_margin_bytes'] == spec['bank_working_bytes'] - footprint
    assert (footprint > spec['bank_working_bytes']) == (n == 128)
    policies = {p['policy']: p for p in row['policies']}
    assert set(policies) == {'fixed-cpu', 'fixed-local', 'adaptive'}
    for policy, p in policies.items():
        reports = p['reports']
        assert [x['resource'] for x in reports] == ['base', 'link', 'memory', 'compute']
        for run in reports:
            cfg = params[run['resource']]
            assert run['trace_sha256'] == digest
            assert run['reduction_ns'] == reports[0]['elapsed_ns'] - run['elapsed_ns']
            local = run['local_tiles']
            fallback = run['fallback_tiles']
            assert fallback == (n if n == 128 and policy != 'fixed-cpu' else 0)
            assert local + fallback + run['cpu_preferred'] == (0 if policy == 'fixed-cpu' else n)
            # All rows are identical. There are no cached inputs or remote dependencies.
            common = cfg['control_bytes'] + blocks*cfg['coherence_per_block'] + cfg['commit_bytes']
            assert run['link_bytes'] == n*common + (n-local)*payload + fallback*cfg['control_bytes']
            assert run['link_bytes_saved_vs_cpu'] == local*payload - fallback*cfg['control_bytes']
            assert run['metadata_bytes'] == (blocks*local + fallback)*cfg['metadata_per_block']
            assert run['compute_ns'] == (local*ceil(tile['operations'], cfg['local_ops_per_ns'])
                                         + (n-local)*ceil(tile['operations'], cfg['cpu_ops_per_ns']))
            assert run['controller_ns'] == n*({'fixed-cpu': 8, 'fixed-local': 13, 'adaptive': 28}[policy])
            assert run['commit_ns'] == n*cfg['commit_ns']
            assert run['elapsed_lower_bound_ns'] == max(run[f] for f in
                ['link_ns','controller_ns','cpu_busy_ns','busiest_bank_ns'])
            assert n/run['elapsed_ns'] <= run['tiles_per_ns_upper_bound'] == n/run['elapsed_lower_bound_ns']
            if local in (0, n):
                messages = 2 if local else 5 if fallback else 4
                link = messages*cfg['message_ns'] + ceil(run['link_bytes']//n, cfg['link_bytes_per_ns'])
                mem = ceil(payload + run['metadata_bytes']//n, cfg['bank_bytes_per_ns'])
                assert run['link_ns'] == link*n and run['memory_ns'] == mem*n
                service = link + mem + (run['compute_ns'] + run['commit_ns'])//n
                assert run['busiest_bank_ns'] == (n//2)*service
                if not local:
                    assert run['elapsed_ns'] == run['controller_ns']//n + n*service
        improvements = {r['resource']: r['reduction_ns'] for r in reports}
        assert p['modeled_bottleneck'] == max(improvements, key=improvements.get)
        assert p['positive_maxima'] == [p['modeled_bottleneck']]

# Exact ties and saturated rate changes must not be interpreted as measured bottlenecks.
tie = experiment(spec | dict(link_bytes_per_ns=10**9, bank_bytes_per_ns=8,
                             cpu_ops_per_ns=1, local_ops_per_ns=1))
first = tie['rows'][0]['policies'][0]
assert first['modeled_bottleneck'] == 'tie' and first['positive_maxima'] == ['memory', 'compute']
flat = experiment(spec | dict(link_bytes_per_ns=10**9, bank_bytes_per_ns=10**9,
                              cpu_ops_per_ns=10**9, local_ops_per_ns=10**9))
assert all(p['modeled_bottleneck'] == 'no-positive-reduction' for r in flat['rows'] for p in r['policies'])
experiment(spec | dict(link_bytes_per_ns=2**62), 2)
experiment(spec | dict(bank_working_bytes=0), 2)
print('PASS projection traces, transfer savings, capacity fallback, service and sensitivity identities')
