"""Exact controls for bounded virtual scheduling and logical trace capture."""
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

sim = Path(__file__).resolve().parents[1]


def run(*args, code=0):
    p = subprocess.run([sim / 'dfid', 'machine', *map(str, args)], text=True,
                       capture_output=True, timeout=15)
    assert p.returncode == code, (args, p.returncode, p.stderr)
    if code:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def tile(i, **kwargs):
    return {'id': i, 'read_bytes': 2, 'operations': 5, 'write_bytes': 1,
            'depends_on': [], **kwargs}


cpu = dict(name='control', bytes_per_ns=1, latency_ns=0, ops_per_ns=1, launch_ns=0, lanes=2)


with TemporaryDirectory() as work:
    source, profile = (Path(work) / name for name in ('trace.json', 'profile.json'))

    def replay(tiles, code=0, **options):
        source.write_text(json.dumps(dict(schema='dfid-trace/2', tiles=tiles)))
        profile.write_text(json.dumps({'device': cpu, 'read_capacity': 1,
                                       'write_capacity': 1, **options}))
        return run('replay', source, profile, code=code)

    # Tile 0 reads 0..2, computes 2..7, writes 7..8.
    # Tile 1 reads 2..4, waits for write credit 4..8, computes 8..13, writes 13..14.
    pair = [tile(0), tile(1)]
    blocked = replay(pair)
    assert blocked == replay(pair)
    assert blocked['elapsed_ns'] == 14
    assert blocked['reads'] == blocked['writes'] == blocked['completions'] == 2
    assert blocked['read_buffer'] == dict(peak=1, slot_ns=8, blocked_ns=2)
    assert blocked['write_buffer'] == dict(peak=1, slot_ns=12, blocked_ns=4)
    assert blocked['bank_busy_ns'] == [6] and blocked['lane_busy_ns'] == [10, 0]
    assert blocked['traffic'] == dict(read_bytes=4, write_bytes=2, operations=10,
                                      cached_read_bytes=0, bank_read_bytes=4, bank_write_bytes=2,
                                      upload_bytes=0, download_bytes=0)
    assert blocked['tiles'][1] == dict(id=1, ready_ns=0, start_ns=2, compute_start_ns=8,
                                       compute_end_ns=13, write_end_ns=14, end_ns=14, lane=0, bank=0)

    concurrent = dict(read_capacity=2, write_capacity=2)
    assert replay(pair, **concurrent)['elapsed_ns'] == 10
    assert replay(pair, device=cpu | dict(lanes=1), **concurrent)['elapsed_ns'] == 13
    assert replay(pair, banks=2, **concurrent)['elapsed_ns'] == 8
    assert replay([tile(0), tile(2)], banks=2, **concurrent)['elapsed_ns'] == 10
    assert replay([tile(0, release_ns=5)])['elapsed_ns'] == 13
    chain = replay([tile(5, depends_on=[1, 2]), tile(1), tile(2)], **concurrent)
    assert chain['tiles'][0]['ready_ns'] == 10 and chain['elapsed_ns'] == 18

    # Cache assumptions affect bank use independently of logical traffic.
    warm = replay([tile(0, cached_read_bytes=2)])
    assert warm['elapsed_ns'] == 6 and warm['traffic']['bank_read_bytes'] == 0
    assert warm['traffic']['read_bytes'] == warm['traffic']['cached_read_bytes'] == 2

    # Upload 3, read 2, launch 2, compute 5, write 1, download 2.
    offload = dict(link_bytes_per_ns=1, link_latency_ns=1, device=cpu | dict(launch_ns=2))
    streamed = replay([tile(0)], **offload)
    assert streamed['elapsed_ns'] == 15 and streamed['link_busy_ns'] == 5
    assert streamed['launch_ns'] == 2
    assert streamed['traffic']['upload_bytes'] == 2 and streamed['traffic']['download_bytes'] == 1
    resident = replay([tile(0)], resident=True, **offload)
    assert resident['elapsed_ns'] == 12 and resident['link_busy_ns'] == 2
    assert resident['traffic']['upload_bytes'] == 0 and resident['traffic']['download_bytes'] == 1
    assert replay([tile(0), tile(1, depends_on=[0])], **offload)['elapsed_ns'] == 30

    # Unknown, duplicate and cyclic dependencies, invalid resources, checked overflow.
    for bad in ([], [None], [tile(0), tile(0)], [tile(0, depends_on=[1])],
                [tile(0, depends_on=[0])], [tile(0), tile(1, depends_on=[0, 0])],
                [tile(0, depends_on=[1]), tile(1, depends_on=[0])],
                [tile(0, release_ns=-1)], [tile(0, cached_read_bytes=3)],
                [tile(0, release_ns=2**63 - 1)], [tile(0, read_bytes=2**63 - 1)]):
        replay(bad, code=2)
    for bad in (dict(read_capacity=0), dict(write_capacity=-1), dict(banks=0),
                dict(link_bytes_per_ns=-1), dict(resident=True), dict(device=None)):
        replay(pair, code=2, **bad)
    run('trace', 257, 42, code=2)
    source.write_text('{"schema":"dfid-trace/1","tiles":[]}')
    run('replay', source, sim / 'machines/bounded-cpu.json', code=2)

    # Replay the same recorded CPU work on both resource models. Outputs stay out of the cost model.
    n = 8
    trace = run('trace', n, 42)
    assert trace['schema'] == 'dfid-trace/2' and len(trace['tiles']) == n + 1
    assert trace['tiles'][-1]['depends_on'] == list(range(n))
    reports = []
    for name in ('cpu', 'offload'):
        source.write_text(json.dumps(trace))
        r = run('replay', source, sim / f'machines/bounded-{name}.json')
        assert r['reads'] == r['writes'] == r['completions'] == n + 1
        assert r['traffic']['read_bytes'] == 4 * (n**3 + n**2)
        assert r['traffic']['write_bytes'] == 4 * (n**2 + 1)
        assert r['traffic']['operations'] == n**3 + n**2
        assert r['tiles'][-1]['ready_ns'] == max(t['end_ns'] for t in r['tiles'][:-1])
        reports.append(r)
    assert reports[0]['traffic']['download_bytes'] == 0
    assert reports[1]['traffic']['download_bytes'] == 4 * (n**2 + 1)

print('PASS bounded replay, FIFO contention, dependencies, cache, offload, trace reconciliation')
