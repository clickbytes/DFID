"""Audit a saved DFID volume matrix. Uses only Python's standard library.

No scene generation, estimator invocation, new timings or external input. The
scores archive supports aggregate checks, not independent voxel reconstruction.
"""
from collections import defaultdict, deque
from hashlib import sha256
from heapq import heappop, heappush
from itertools import count, product
import json
from math import fsum, isclose, isfinite
from pathlib import Path
from statistics import quantiles
import sys

SCENES = ('uniform', 'gaussian-cloud', 'filaments', 'overlapping-clouds',
          'moving-cloud', 'multi-component')
SIZES = (16, 32, 64, 128)
NOISE = (0, 0.01, 0.05, 0.1, 0.25)
SEEDS = range(42000, 42010)
# Bytes/ns, bank latency, ops/ns, launch, lanes, read and write capacity,
# bank count, host link rate and latency. These are assumptions, not timings.
MACHINES = {
    'cpu-reference': (32, 80, 4, 10, 4, 4, 2, 2, 0, 0),
    'gpu-model': (128, 30, 64, 5000, 8, 6, 4, 2, 16, 200),
    'local-model': (64, 100, 2, 30, 8, 8, 4, 4, 0, 0),
}


def require(ok, detail):
    if not ok:
        raise ValueError(f'Volume matrix discrepancy: {detail}')


def close(x, y, detail):
    require(isclose(x, y, rel_tol=1e-11, abs_tol=1e-12), (detail, x, y))


def average(values):
    values = list(values)
    return fsum(values) / len(values)


def indices():
    """Independent subtractive PRNG for the predeclared seeded System.Random."""
    modulus = 2147483647
    state = [0] * 56
    a = state[55] = 161803398 - 81937
    b = 1
    for i in range(1, 55):
        slot = (21*i) % 55
        state[slot] = b
        a, b = b, (a-b) % modulus
    for _ in range(4):
        for i in range(1, 56):
            state[i] = (state[i] - state[1+(i+30) % 55]) % modulus
    i, j = 0, 21
    while True:
        i, j = i % 55 + 1, j % 55 + 1
        state[i] = (state[i] - state[j]) % modulus
        yield int(state[i] / modulus * len(SEEDS))


def bootstrap(gains):
    draws = indices()
    means = [average(gains[next(draws)] for _ in SEEDS) for _ in range(2000)]
    points = quantiles(means, n=1000, method='inclusive')
    return points[24], points[974]


def key(row):
    return row['scenario'], row['side'], row['noise'], row['seed']


def check_science(scores, decision):
    data = {key(r): r['metrics'] for r in scores}
    require(len(scores) == len(data) and set(data) == set(product(SCENES, SIZES, NOISE, SEEDS)),
            'Cartesian design and pair uniqueness')
    uniform, projections = True, True
    clusters = defaultdict(list)
    for k, metrics in data.items():
        scene, n, sd, seed = k
        clean = data[scene, n, 0, seed]
        for method, layers in [('column', 1), ('slabs', 4)]:
            m = metrics[method]
            size = n*n*layers
            require(m['total'] == m['measured'] == size and m['supported_fraction'] == 1, (k, method, 'support'))
            require(0 <= m['unresolved'] <= size, (k, method, 'depth count'))
            rmse, mae = m['voxel_rmse'], m['voxel_mae']
            coverage, width = m['slab_coverage95'], m['mean_interval_width']
            require(0 <= rmse <= 1 and 0 <= mae <= 1 and rmse**2-1e-12 <= mae <= rmse+1e-12,
                    (k, method, 'bounded errors'))
            require(0 <= coverage <= 1 and 0 <= width <= 1 and 0 <= m['slab_rmse'] <= 1,
                    (k, method, 'slab statistics'))
            require(coverage*size == round(coverage*size), (k, method, 'integer coverage count'))
            require(isfinite(m['max_reprojection_error']) and m['max_reprojection_error'] >= 0,
                    (k, method, 'residual'))
            # Within-slab variance stays constant when the broadcast estimate changes.
            close(rmse**2 - m['slab_rmse']**2, clean[method]['voxel_rmse']**2,
                  (k, method, 'within-slab variance'))
            if sd == 0:
                require(width == 0 and coverage == 1, (k, method, 'point intervals'))
                projections &= max(m['slab_rmse'], m['max_reprojection_error']) < 1e-12
                if scene == 'uniform':
                    uniform &= rmse < 1e-12
            else:
                require(m['unresolved'] == size and width > 0, (k, method, 'noisy depth'))
        a, b = metrics['column']['voxel_rmse'], metrics['slabs']['voxel_rmse']
        close(metrics['voxel_rmse_gain'], a-b, (k, 'paired gain'))
        nested, error = metrics['max_nested_discrepancy'], metrics['projection_identity_error']
        if sd == 0:
            # The between-slab mean square is nonnegative and at most 1/4.
            require(0 <= nested <= 1 and 0 <= error <= 1, (k, 'identity bounds'))
            require(-error-1e-12 <= a*a-b*b <= 0.25+error+1e-12, (k, 'nested projection'))
            projections &= max(nested, error) < 1e-12
        else:
            require(nested is None and error is None, (k, 'noisy identity'))
        if scene != 'uniform':
            clusters[sd, seed].append(a-b)

    strata = decision['structured']
    require([r['noise'] for r in strata] == list(NOISE), 'noise strata')
    for s in strata:
        sd = s['noise']
        gains = [average(clusters[sd, seed]) for seed in SEEDS]
        require(s['clusters'] == len(SEEDS) and all(len(clusters[sd, seed]) == 20 for seed in SEEDS),
                (sd, 'cluster sizes'))
        low, high = bootstrap(gains)
        close(s['mean_gain'], average(gains), (sd, 'macro gain'))
        close(s['lower95'], low, (sd, 'lower percentile'))
        close(s['upper95'], high, (sd, 'upper percentile'))
        rows = [m for (scene, _, noise, _), m in data.items() if scene != 'uniform' and noise == sd]
        for out, method in [('column', 'column'), ('slab', 'slabs')]:
            close(s[out+'_rmse'], average(r[method]['voxel_rmse'] for r in rows), (sd, out, 'mean RMSE'))
            close(s[out+'_coverage'], average(r[method]['slab_coverage95'] for r in rows), (sd, out, 'coverage'))
    positive = all(average(clusters[0, seed]) > 0 for seed in SEEDS)
    require(decision['uniform_control'] is uniform and decision['projection_control'] is projections and
            decision['positive_gain_in_every_seed'] is positive and
            decision['passed'] is (uniform and projections and positive), 'primary decision')


def service(n, layers, profile, result):
    """Independently replay equal-cost tiles in event order, including host transfers."""
    name = profile['device']['name']
    rate, latency, ops, launch, lanes, rcap, wcap, banks, link, delay = MACHINES[name]
    require(profile == dict(device=dict(name=name, bytes_per_ns=rate, latency_ns=latency,
                                        ops_per_ns=ops, launch_ns=launch, lanes=lanes),
                            read_capacity=rcap, write_capacity=wcap, banks=banks, link_bytes_per_ns=link,
                            link_latency_ns=delay, resident=False), (name, 'profile'))
    read, adds, write = 8*n*n, n*n+n*layers, 8*n*layers
    require(result['traffic'] == dict(read_bytes=n*read, write_bytes=n*write, operations=n*adds,
            cached_read_bytes=0, bank_read_bytes=n*read, bank_write_bytes=n*write,
            upload_bytes=n*read if link else 0, download_bytes=n*write if link else 0),
            (n, layers, name, 'logical work'))
    require(result['model'] == 'bounded-uncalibrated-v2' and result['reads'] == result['writes'] ==
            result['completions'] == n == len(result['tiles']), 'service counts or scope')
    require(result['launch_ns'] == n * launch, 'launch costs')
    events = []
    order = count()
    pending, loaded = deque(range(n)), deque()
    free = set(range(lanes))
    busy = [0] * lanes
    # Resource 0..banks-1 is a memory bank. Resource banks is the optional host link.
    until, service_time = [0] * (banks+1), [0] * (banks+1)
    elapsed = 0
    inputs = outputs = 0
    timings = [dict(id=i, ready_ns=0, bank=i % banks) for i in range(n)]
    loaded_at = [0] * n

    def transfer(tile, amount, kind, host=False):
        resource = banks if host else tile % banks
        speed, overhead = (link, delay) if host else (rate, latency)
        cost = overhead + (amount+speed-1)//speed
        until[resource] = max(until[resource], elapsed) + cost
        service_time[resource] += cost
        heappush(events, (until[resource], next(order), kind, tile))

    while pending or events or loaded:
        while inputs < rcap and pending:
            i = pending.popleft()
            timings[i]['start_ns'] = elapsed
            inputs += 1
            transfer(i, read, 'upload' if link else 'read', bool(link))
        require(events, 'deadlock')
        elapsed, _, kind, i = heappop(events)
        if kind == 'upload':
            transfer(i, read, 'read')
        elif kind == 'read':
            loaded_at[i] = elapsed
            loaded.append(i)
        elif kind == 'compute':
            free.add(timings[i]['lane'])
            transfer(i, write, 'write')
        elif kind == 'write':
            timings[i]['write_end_ns'] = elapsed
            if link:
                transfer(i, write, 'download', True)
        if kind == 'download' or (kind == 'write' and not link):
            timings[i]['end_ns'] = elapsed
            outputs -= 1
        if loaded and free and outputs < wcap:
            i = loaded.popleft()
            lane = min(free)
            free.remove(lane)
            duration = launch + (adds+ops-1)//ops
            busy[lane] += duration
            inputs -= 1
            outputs += 1
            timings[i].update(lane=lane, compute_start_ns=elapsed, compute_end_ns=elapsed+duration)
            heappush(events, (elapsed+duration, next(order), 'compute', i))
    require(timings == result['tiles'] and elapsed == result['elapsed_ns'], (n, layers, name, 'timeline'))
    require(result['bank_busy_ns'] == service_time[:-1] and result['link_busy_ns'] == service_time[-1]
            and result['lane_busy_ns'] == busy, (n, layers, name, 'resource utilization'))
    for field, a, b, peak, waiting in [
        ('read_buffer', 'start_ns', 'compute_start_ns', rcap, sum(t['start_ns'] for t in timings)),
        ('write_buffer', 'compute_start_ns', 'end_ns', wcap,
         sum(t['compute_start_ns'] - loaded_at[t['id']] for t in timings))]:
        require(result[field] == dict(peak=peak, slot_ns=sum(t[b]-t[a] for t in timings),
                                      blocked_ns=waiting), (n, layers, name, field))
    return elapsed


def check_resources(scores, profiles, trace, performance):
    require(trace['scope'] == 'illustrative float64 mean projection only', 'trace scope')
    times = {}
    for row in trace['traces']:
        n, p = row['side'], row['profile']
        k = n, p['device']['name']
        require(k not in times, 'duplicate resource trace')
        times[k] = (service(n, 1, p, row['column']), service(n, 4, p, row['slabs']))
    require(set(times) == set(product(SIZES, MACHINES)), 'size × profile coverage')
    ids = {(r['case_index'], r['machine']) for r in profiles}
    require(len(profiles) == len(ids) and ids == set(product(range(len(scores)), MACHINES)),
            'case × profile coverage')
    for row in profiles:
        case = row['case_index']
        name = row['machine']
        require((row['column_virtual_ns'], row['slabs_virtual_ns']) == times[scores[case]['side'], name],
                (case, name, 'cost reuse'))
    for control, n in zip(trace['memory_controls'], SIZES, strict=True):
        require('int32' in control['scope'] and control['profile']['line_bytes'] == 64,
                'int32 control identified separately')
        layouts = control['layouts']
        require(len(layouts) == 6 and {(r['layout'], r['order']) for r in layouts} ==
                set(product(('aos', 'soa'), ('column', 'plane', 'blocked'))), 'missing memory control')
        for r in layouts:
            accesses = n**2 + (1 if r['order'] == 'column' else 3) * n**3
            ram = r['l3_misses'] + r['l3_writebacks']
            modeled = (accesses + 4*(r['l1_misses']+r['l1_writebacks']) +
                       12*(r['l2_misses']+r['l2_writebacks']) + 75*ram + 30*r['bank_conflicts'])
            require(r['side'] == n and r['accesses'] == accesses and r['ram_bytes'] == 64*ram
                    and r['modeled_ns'] == modeled, (n, 'cache traffic'))
    stages = performance['stages']
    require(stages['timer_hz'] > 0 and stages['process_peak_bytes'] > 0, 'timer/memory')
    elapsed = 0
    for case, t in zip(scores, stages['trials'], strict=True):
        require(t['managed_bytes'] >= 8 * case['side']**3, 'missing host volume allocation')
        for field in ('generation_ns', 'measurement_ns', 'inference_ns', 'validation_ns'):
            require(type(t[field]) is int and t[field] >= 0, (key(case), field))
            elapsed += t[field]
    # The outer timer includes bookkeeping. Each stage is rounded to the closest ns.
    require(0 < elapsed <= performance['science_ms']*1e6 + 2*len(scores), 'host stage timing scope')


def audit(path):
    names = {'experiment', 'scores', 'profiles', 'validation', 'performance', 'machine-trace'}
    expected = {name+'.json' for name in names} | {'REPORT.md'}
    for line in (path/'SHA256SUMS').read_text().splitlines():
        digest, name = line.split('  ', 1)
        require(name in expected, ('unexpected or duplicate checksum', name))
        expected.remove(name)
        require(digest == sha256((path/name).read_bytes()).hexdigest(), ('checksum', name))
    require(not expected, ('missing checksum', expected))
    data = {name: json.loads((path/(name+'.json')).read_bytes()) for name in names}
    design = data['experiment']
    provenance = design.pop('provenance')
    require(provenance['hardware_ranking'] is None and provenance['synthetic'] is True, 'evidence scope')
    require(design == dict(schema='dfid-volume-matrix/1', scenes=list(SCENES), sizes=list(SIZES),
            noise=list(NOISE), machines=list(MACHINES), first_seed=SEEDS.start, repetitions=len(SEEDS),
            side_ly=1, distance_ly=1000, reception_year=0, missing=0, synthetic=True), 'protocol metadata')
    require('No hardware ranking' in (path/'REPORT.md').read_text(), 'report scope')
    check_science(data['scores'], data['validation'])
    check_resources(data['scores'], data['profiles'], data['machine-trace'], data['performance'])
    print('PASS archive audit: 1200 paired scores, 10 clusters, 2000 shared bootstrap draws per SD, '
          '24 virtual schedules, 3600 profile rows and withheld hardware ranking.')
    print('Decision passed =', data['validation']['passed'],
          '| aggregate tolerances abs=1e-12 rel=1e-11, exact virtual ns and counts.')


if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python3 tests/volume_matrix.py MATRIX_DIRECTORY')
    audit(Path(sys.argv[1]))
