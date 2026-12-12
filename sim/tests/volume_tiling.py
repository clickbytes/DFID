"""B2 deterministic accounting oracle. No generation of scientific scenes or timing samples."""
from functools import lru_cache
import hashlib
from itertools import product
import json
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
SPEC = ROOT / 'protocols/placement-v1.json'
BUDGETS = (128, 16384, 65536, 262144)
POLICIES = ('fixed-cpu', 'fixed-local', 'adaptive')


def invoke(path, code=0):
    p = subprocess.run([ROOT/'dfid', 'experiment', 'tiling', path], capture_output=True, timeout=60)
    assert p.returncode == code, p.stderr
    if code:
        assert not p.stdout and p.stderr
    return p.stdout


def ceil(n, d):
    return (n+d-1)//d


def expected(n, k, row, budget, spec, policy):
    """Charge each distinct width independently, then replay ordered link and bank reservations."""
    cpu_only = policy == 'fixed-cpu'
    adaptive = policy == 'adaptive'
    dispatch = spec['dispatch_ns'] + (0 if cpu_only else spec['admission_ns'])
    dispatch += spec['selection_ns'] if adaptive else 0
    block = spec['block_bytes']
    desc = spec['metadata_per_block']

    @lru_cache(maxsize=None)
    def costs(w, local):
        payload = 8*(n+k)*w
        count = ceil(payload, block)
        rejected = not cpu_only and count*(block+desc) > budget
        metadata = desc*(count if local else int(rejected))
        moved = (0 if local else payload) + spec['coherence_per_block']*count
        moved += spec['control_bytes']*(1 + int(rejected)) + spec['commit_bytes']
        messages = 2 if local else 5 if rejected else 4
        link = messages*spec['message_ns'] + ceil(moved, spec['link_bytes_per_ns'])
        memory = ceil(payload+metadata, spec['bank_bytes_per_ns'])
        compute = ceil((n+k)*w, spec['local_ops_per_ns' if local else 'cpu_ops_per_ns'])
        return (rejected, metadata, moved, link, memory, compute, link+memory+compute+spec['commit_ns'])

    banks = [0]*spec['banks']
    cpu = link = local_count = rejected_count = 0
    total_link = total_memory = total_compute = total_moved = total_metadata = 0
    tiles = n*len(row)
    for i in range(tiles):
        w = row[i % len(row)]
        bank = i % len(banks)
        begin = max(dispatch*(i+1), link, banks[bank])
        start = max(begin, cpu)
        host = costs(w, False)
        local = costs(w, True)
        if not cpu_only and not host[0] and (not adaptive or begin+local[-1] < start+host[-1]):
            actual = local
            local_count += 1
            start = begin
        else:
            actual = host
            cpu = start + host[-1]
        rejected_count += int(actual[0])
        total_metadata += actual[1]
        total_moved += actual[2]
        total_link += actual[3]
        total_memory += actual[4]
        total_compute += actual[5]
        link = start + actual[3]
        banks[bank] = start + actual[-1]
    return dict(policy=policy, elapsed_ns=max(banks), controller_ns=dispatch*tiles,
                link_ns=total_link, memory_ns=total_memory, compute_ns=total_compute,
                commit_ns=spec['commit_ns']*tiles, link_bytes=total_moved,
                metadata_bytes=total_metadata, local_tiles=local_count, fallback_tiles=rejected_count,
                cpu_preferred=0 if cpu_only else tiles-local_count-rejected_count)


def inspect(study, spec):
    assert study['schema'] == 'dfid-volume-tiling/1' and study['protocol'] == spec
    assert study['ranking_status'] == 'WITHHELD' and study['hardware_ranking'] is None
    archived = json.loads((ROOT/'evidence/placement-v1/projection.json').read_bytes())
    original = {(r['side'], r['slabs'], p['policy']): p['reports'][0]
                for r in archived['rows'] for p in r['policies']}
    rows = study['rows']
    assert [(r['side'], r['slabs'], r['bank_working_bytes']) for r in rows] == list(
        product((16,32,64,128,256), (1,4), BUDGETS))
    for r in rows:
        n, k, budget = r['side'], r['slabs'], r['bank_working_bytes']

        def footprint(w):
            return ceil(8*(n+k)*w, spec['block_bytes'])*(spec['block_bytes'] + spec['metadata_per_block'])

        # Exhaustive search is independent of the closed-form selector.
        fit = max(w for w in range(n+1) if footprint(w) <= budget)
        assert r['max_fit_width'] == fit and r['selected_width'] == (fit or n)
        widths = {n, fit, max(1, fit//2), max(1, fit//4)} if fit else {n}
        candidates = {c['width']: c for c in r['candidates']}
        assert set(candidates) == widths and len(widths) == len(r['candidates'])
        adaptive = {}
        for w, c in candidates.items():
            spans = [list(range(start, min(start+w, n))) for start in range(0,n,w)]
            assert [x for span in spans for x in span] == list(range(n))
            lengths = list(map(len, spans))
            assert c['tiles'] == n*len(lengths) and c['remainder'] == n % w
            assert c['peak_working_bytes'] == footprint(w) and c['fits'] == (w <= fit)
            assert c['read_bytes'] == 8*n**3 and c['write_bytes'] == 8*k*n**2
            assert c['operations'] == n**3 + n**2*k
            assert [run['policy'] for run in c['runs']] == list(POLICIES)
            for run in c['runs']:
                policy = run['policy']
                assert run == expected(n,k,lengths,budget,spec,policy), (n,k,budget,w,policy)
                if policy == 'adaptive':
                    adaptive[w] = run
                if w == n and budget == 65536 and n <= 128:
                    base = original[n,k,policy]
                    assert base['resource'] == 'base'
                    assert all(run[f] == base[f] for f in run if f != 'policy')
        selected = adaptive[fit or n]
        assert r['selection_ns'] == spec['selection_ns']
        assert r['adaptive_ns'] == selected['elapsed_ns'] + spec['selection_ns']
        assert r['row_adaptive_ns'] == adaptive[n]['elapsed_ns']
        assert r['reduction_ns'] == r['row_adaptive_ns'] - r['adaptive_ns']
        assert r['link_bytes_saved'] == adaptive[n]['link_bytes'] - selected['link_bytes']
        if fit:
            assert selected['fallback_tiles'] == 0
            elapsed, neg_width = min((a['elapsed_ns'], -w) for w,a in adaptive.items() if w <= fit)
            assert r['oracle'] == dict(width=-neg_width, adaptive_ns=elapsed + spec['selection_ns'])
        else:
            assert budget == 128 and r['oracle'] is None
            assert selected['fallback_tiles'] == n and selected['local_tiles'] == 0
        if n == 256 and k == 4 and budget == 65536:
            assert fit == 27 and candidates[fit]['remainder'] == 13
            assert candidates[fit]['tiles'] == 2560 and r['oracle']['width'] == 13


def main():
    spec = json.loads(SPEC.read_bytes())
    raw = invoke(SPEC)
    assert raw == invoke(SPEC)
    if len(sys.argv) > 1:
        assert json.loads(raw) == json.loads(Path(sys.argv[1]).read_bytes()), 'archived output changed'
    sweep = json.loads(raw)
    assert sweep['protocol_sha256'] == hashlib.sha256(SPEC.read_bytes()).hexdigest()
    inspect(sweep, spec)

    with tempfile.TemporaryDirectory() as work:
        path = Path(work)/'control.json'
        # Development fixture with an exact oracle tie, distinct from the protocol capture.
        tie = spec | dict(banks=8, block_bytes=64, control_bytes=32, message_ns=78,
                          bank_bytes_per_ns=8, commit_ns=15)
        path.write_text(json.dumps(tie))
        study = json.loads(invoke(path))
        row = next(r for r in study['rows'] if
                   (r['side'], r['slabs'], r['bank_working_bytes']) == (32,1,16384))
        assert row['oracle'] == dict(width=32, adaptive_ns=13255+15)
        for width in (16,32):
            assert expected(32,1,[width]*(32//width),16384,tie,'adaptive')['elapsed_ns'] == 13255

        for changes in (dict(bank_working_bytes=0), dict(selection_ns=0), dict(metadata_per_block=-1),
                        dict(block_bytes=0), dict(banks=0), dict(schema='unknown'),
                        dict(block_bytes=2**63-1), dict(dispatch_ns=2**63-1)):
            path.write_text(json.dumps(spec | changes))
            invoke(path, 2)
    print('PASS B2 full-row baseline, partial rows, per-tile costs, no-fit fallback, oracle ties and overflow')


if __name__ == '__main__':
    main()
