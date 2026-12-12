"""Audit saved B1/B3 summaries without generating observations or fitting models.

Digests check reuse of identical inputs. The aggregate record cannot establish
the underlying scene or recompute individual residuals without raw arrays.
"""
from hashlib import sha256
from itertools import product
import json
from math import fsum, isfinite, sqrt
from pathlib import Path
import re
from statistics import quantiles
import sys

from volume_coverage import bootstrap_indices
from volume_matrix import SCENES, average, close, require

PROTOCOL_DIGEST = 'fa364bfa69798f095323d691f6c396a83cd208cf5f76c1d15d63ab14af75e47d'
STRATA = ('low', 'other')
METHODS = ('baseline', 'sparse')


def checksum(text):
    return bool(re.fullmatch('[a-fA-F0-9]{64}', text)) and int(text, 16) != 0


def allocations(protocol, records):
    result = {}
    conditions = {r['name']: r for r in protocol['conditions']}
    require(len(records) == len(conditions) and {r['name'] for r in records} == conditions.keys(),
            'allocation conditions')
    ref = protocol['reference_sd']
    for entry in records:
        name = entry['name']
        config = conditions[name]
        h, f = config['setup'], config['read_fraction']
        for k, key, budget in [(1, 'column', config['one_budget']), (4, 'four', config['four_budget'])]:
            reading = entry[key]
            require(reading['slabs'] == k and reading['budget_per_ray'] == budget, 'allocated support')
            t = budget/k - h
            require(t > 0, 'nonpositive exposure')
            shot, read = ref**2*(1-f)/t, ref**2*f/t**2
            sd = sqrt(shot + read)
            for label, expected in [('setup_total', k*h), ('exposure_per_reading', t),
                                    ('shot_variance', shot), ('read_variance', read),
                                    ('noise_sd', sd), ('column_equivalent_sd', sd/sqrt(k))]:
                close(reading[label], expected, (name, k, label))
            result[name, k] = sd
        # The target for K=4 is the precision of the K=1 reference under that condition.
        ratio = (2*result[name, 1]/ref)**2
        t = ((1-f)+sqrt((1-f)**2 + 4*ratio*f))/(2*ratio)
        close(entry['required_four_budget'], 4*(t+h), (name, 'budget inverse'))
    return result


def interval(record, parts=None):
    n, hits, score = (record[k] for k in ('count', 'hits', 'score_sum'))
    require(type(n) is int and type(hits) is int and 0 <= hits <= n, 'interval counts')
    # A hit only contributes width <= 1. A miss contributes at most 40 on the unit support.
    require(0 <= score <= hits + 40*(n-hits), 'interval score bound')
    if n:
        close(record['coverage'], hits/n, 'stratum coverage')
        close(record['mean_score'], score/n, 'mean interval score')
    else:
        require(record['coverage'] is None and record['mean_score'] is None, 'empty stratum')
    if parts is not None:
        require(n == sum(p['count'] for p in parts) and hits == sum(p['hits'] for p in parts), 'pooled counts')
        close(score, fsum(p['score_sum'] for p in parts), 'pooled interval score')


def cells(protocol, rows, sds):
    seeds = range(protocol['first_seed'], protocol['first_seed'] + protocol['count'])
    names = [c['name'] for c in protocol['conditions']]
    index = {(r['seed'], r['scene'], r['condition'], r['slabs']): r for r in rows}
    require(len(index) == len(rows) and set(index) == set(product(seeds, SCENES, names, [1, 4])),
            'duplicate, missing or unexpected cell')
    unique = {}
    for (seed, scene, condition, k), row in index.items():
        key = (seed, scene, condition, k)
        close(row['sd'], sds[condition, k], (key, 'per-reading SD'))
        digest = row['observation_sha256']
        require(checksum(digest), (key, 'observation digest'))
        identity = (seed, scene, k, sds[condition, k])
        require(unique.setdefault(digest.lower(), identity) == identity, (key, 'unexpected digest reuse'))
        weight = row['weight']
        require(0 <= weight <= 1 and row['iterations'] == (0 if weight in (0, 1) else 48), (key, 'fit'))
        if weight == 0:
            require(row['baseline'] == row['sparse'], (key, 'zero-weight baseline'))
        if k == 1 and condition == 'extra':
            require(row == dict(index[seed, scene, 'matched', 1], condition='extra'), 'identical K1 replay')
        reference = index[seed, scene, 'matched', k]['baseline']['low']['count']
        if scene in ('uniform', 'multi-component'):
            require(reference == 0, (key, 'true-mean floor'))
        for method in METHODS:
            score = row[method]
            require(0 <= score['voxel_rmse'] <= 1, (key, method, 'voxel RMSE'))
            for part in STRATA:
                interval(score[part])
            require(score['low']['count'] == reference and
                    score['other']['count'] + reference == k * protocol['side']**2, (key, 'support'))
    require(len(unique) == len(rows) - len(seeds)*len(SCENES), 'only matched/extra K=1 digests repeat')
    return seeds, names, index


def gain(summary, values, draws):
    means = [average(values[i] for i in sample) for sample in draws]
    cuts = quantiles(means, n=1000, method='inclusive')
    close(summary['mean'], average(values), 'paired cluster mean')
    close(summary['lower95'], cuts[24], 'paired cluster lower bound')
    close(summary['upper95'], cuts[974], 'paired cluster upper bound')
    return cuts[24]


def review(protocol, rows, decision, sds):
    seeds, names, index = cells(protocol, rows, sds)
    draws = list(bootstrap_indices(protocol['bootstrap_seed'], len(seeds), protocol['resamples']))
    conditions = decision['conditions']
    require(len(conditions) == len(names) and {c['name'] for c in conditions} == set(names), 'summary labels')
    structured = [s for s in SCENES if s != 'uniform']
    checks = {}
    for condition in conditions:
        name = condition['name']

        def rmse(seed, scene, k, method):
            return index[seed, scene, name, k][method]['voxel_rmse']

        for k, geometry in [(1, condition['column']), (4, condition['four'])]:
            require(geometry['slabs'] == k, 'geometry label')
            group = [index[s, scene, name, k] for s, scene in product(seeds, SCENES)]
            close(geometry['mean_weight'], average(r['weight'] for r in group), 'mean fitted weight')
            for method in METHODS:
                summary = geometry[method]
                close(summary['mean_rmse'], average(r[method]['voxel_rmse'] for r in group), 'all scenes')
                require(set(summary['rmse_by_scene']) == set(SCENES), 'scene labels')
                for scene in SCENES:
                    close(summary['rmse_by_scene'][scene], average(rmse(s, scene, k, method) for s in seeds),
                          (scene, method, k, 'scene RMSE'))
                for part in STRATA:
                    interval(summary[part], [r[method][part] for r in group])

            bounds = []
            for label, subset in [('structured_gain', structured), ('uniform_gain', ['uniform'])]:
                paired = [average(rmse(s, scene, k, 'baseline') - rmse(s, scene, k, 'sparse')
                                  for scene in subset) for s in seeds]
                bounds.append(gain(geometry[label], paired, draws))
            if name == 'matched' and k == 4:
                checks['structured_improved'] = bounds[0] > 0
                checks['uniform_protected'] = bounds[1] >= -protocol['uniform_margin']
                counts = [geometry['sparse'][part] for part in STRATA]
                checks['both_strata_covered'] = all(
                    c['count'] > 0 and protocol['coverage_floor'] <= c['hits']/c['count'] <= protocol['coverage_ceiling']
                    for c in counts)
        for method in METHODS:
            paired = [average(rmse(s, scene, 1, method) - rmse(s, scene, 4, method)
                              for scene in structured) for s in seeds]
            gain(condition[method+'_depth_gain'], paired, draws)
    for label, expected in checks.items():
        require(decision[label] is expected, label)
    require(decision['passed'] is all(checks.values()), 'joint decision')


def audit(folder):
    expected = {'REPORT.md', 'scores.json', 'validation.json', 'performance.json', 'experiment.json'}
    for line in (folder/'SHA256SUMS').read_text().splitlines():
        digest, name = line.split('  ', 1)
        require(name in expected, 'duplicate or unexpected checksum')
        expected.remove(name)
        require(sha256((folder/name).read_bytes()).hexdigest() == digest, name)
    require(not expected, 'incomplete checksums')
    info = json.loads((folder/'experiment.json').read_bytes())
    raw = (Path(__file__).resolve().parents[1]/'protocols/depth-budget-v1.json').read_bytes()
    require(sha256(raw).hexdigest() == PROTOCOL_DIGEST == info['protocol_sha256'], 'frozen design digest')
    protocol = json.loads(raw)
    require(info['protocol'] == protocol and protocol['scenes'] == list(SCENES), 'frozen design')
    provenance = info['provenance']
    require(provenance['synthetic'] is True and provenance['hardware_ranking'] is None and
            provenance['binary_sha256'] and all(checksum(h) for h in provenance['binary_sha256'].values()),
            'synthetic scope and binary provenance')
    performance = json.loads((folder/'performance.json').read_bytes())
    for name in ('loop_ms', 'baseline_ms', 'sparse_ms', 'peak_bytes'):
        require(isfinite(performance[name]) and performance[name] > 0, ('performance', name))
    require(performance['baseline_ms'] + performance['sparse_ms'] <= performance['loop_ms']
            and performance['scope'], 'host timing scope')
    sds = allocations(protocol, info['allocations'])
    rows = json.loads((folder/'scores.json').read_bytes())
    validation = json.loads((folder/'validation.json').read_bytes())
    review(protocol, rows, validation, sds)
    review(protocol, rows[::-1], validation, sds)
    print('PASS 1536 depth scores, exposure budgets, paired controls, both strata, 24 bootstrap contrasts, '
          'reversed rows and joint decision. Screen passed =', validation['passed'])


if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python3 -B tests/depth_budget.py ARCHIVE_DIRECTORY')
    audit(Path(sys.argv[1]))
