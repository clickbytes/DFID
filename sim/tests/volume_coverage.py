"""Audit saved v1 coverage results, with no scene or estimator execution.

The confidence hit event uses only the standardized error. The posterior counts
and true-mean strata can be reconciled, but cannot be rebuilt from aggregates.
"""
from functools import cache
from hashlib import sha256
from itertools import product
import json
import math
from pathlib import Path
from statistics import NormalDist, quantiles
import sys

from volume_matrix import SCENES, average, close, require

SEEDS = range(56000, 56040)
ARMS = {'column': (1, .05), 'four': (4, .05), 'matched': (4, .1)}
STRATA = ('below_point_zero_one', 'remaining')
FIELDS = ('total', 'posterior_hits', 'confidence_hits', 'empty')
DIGEST = '8740f7320d8ca5744e91e2b7b42b42655ae4e37e0c0a98c6ac3b08e966fe902a'


@cache
def confidence_hits(seed, slabs):
    """For truth in [0,1], intersecting the confidence set cannot remove a hit."""
    key = f'dfid-volume/1/noise/32/{slabs}/{seed}'.encode()
    state = int.from_bytes(sha256(key).digest()[:8], 'little')
    mask = 2**64 - 1

    def unit():
        nonlocal state
        state = (state + 0x9E3779B97F4A7C15) & mask
        x = ((state ^ (state >> 30)) * 0xBF58476D1CE4E5B9) & mask
        x = ((x ^ (x >> 27)) * 0x94D049BB133111EB) & mask
        return ((x ^ (x >> 31)) >> 11) / 2**53

    cutoff = NormalDist().inv_cdf(.975)
    return sum(abs(math.sqrt(-2 * math.log1p(-unit())) * math.cos(math.tau * unit())) <= cutoff
               for _ in range(slabs * 32**2))


def bootstrap_indices(seed=192801, size=len(SEEDS), resamples=2000):
    """Frozen seeded .NET subtractive generator, one index per cluster in each draw."""
    modulus = 2147483647
    state = [0] * 56
    a = state[55] = 161803398 - seed
    b = 1
    for i in range(1, 55):
        state[(21*i) % 55] = b
        a, b = b, (a-b) % modulus
    for _ in range(4):
        for i in range(1, 56):
            state[i] = (state[i]-state[1+(i+30) % 55]) % modulus
    i, j = 0, 21
    for _ in range(resamples):
        sample = []
        for _ in range(size):
            i, j = i % 55 + 1, j % 55 + 1
            state[i] = (state[i]-state[j]) % modulus
            sample.append(int(state[i] / modulus * size))
        yield sample


def contrast(index, arm, draws):
    # Sort by registered seed, independently of archive row ordering.
    gains = [average(index[s, scene, 'column']['voxel_rmse'] - index[s, scene, arm]['voxel_rmse']
                     for scene in SCENES if scene != 'uniform') for s in SEEDS]
    means = [average(gains[i] for i in sample) for sample in draws]
    cuts = quantiles(means, n=1000, method='inclusive')
    return dict(mean=average(gains), lower95=cuts[24], upper95=cuts[974])


def counts(bucket, parts=None):
    total, post, conf, empty = (bucket[k] for k in FIELDS)
    require(all(type(bucket[k]) is int and bucket[k] >= 0 for k in FIELDS), 'nonnegative counts')
    require(post <= total and conf + empty <= total, 'hits or empty-set denominator')
    for key, value in [('posterior_coverage', post), ('confidence_coverage', conf), ('empty_fraction', empty)]:
        require(bucket[key] == (value / total if total else None), (key, 'fraction'))
    if parts is not None:
        for field in FIELDS:
            require(bucket[field] == sum(part[field] for part in parts), (field, 'aggregate count'))


def review(rows, decision):
    index = {(r['seed'], r['scene'], r['condition']): r for r in rows}
    require(len(index) == len(rows) and set(index) == set(product(SEEDS, SCENES, ARMS)), 'split/grid')
    for (seed, scene, arm), row in index.items():
        slabs, sd = ARMS[arm]
        require((row['slabs'], row['sd']) == (slabs, sd) and 0 <= row['voxel_rmse'] <= 1, 'measurement')
        for field in STRATA:
            counts(row[field])
        counts(row['all'], [row[f] for f in STRATA])
        require(row['all']['total'] == slabs * 32**2, 'missing reading')
        require(row['all']['confidence_hits'] == confidence_hits(seed, slabs), 'standardized noise control')
        if scene in ('uniform', 'multi-component'):
            require(row[STRATA[0]]['total'] == 0, 'true-mean floor')
        if arm == 'matched':
            standard = index[seed, scene, 'four']
            for f in STRATA:
                for k in ('total', 'confidence_hits'):
                    require(row[f][k] == standard[f][k], (k, 'paired standardized errors'))
                require(row[f]['empty'] >= standard[f]['empty'], 'empty sets must be nested')

    summaries = {x['condition']: x for x in decision['conditions']}
    require(len(decision['conditions']) == 3 and summaries.keys() == ARMS.keys(), 'summary conditions')
    draws = list(bootstrap_indices())
    contrasts, checks = {}, []
    for arm, (slabs, sd) in ARMS.items():
        summary = summaries[arm]
        require((summary['slabs'], summary['sd']) == (slabs, sd), 'condition label')
        cells = [index[s, scene, arm] for s, scene in product(SEEDS, SCENES)]
        for field in ('all', *STRATA):
            counts(summary[field], [c[field] for c in cells])
        require(set(summary['by_scene']) == set(SCENES), 'scene labels')
        for scene in SCENES:
            counts(summary['by_scene'][scene], [index[s, scene, arm]['all'] for s in SEEDS])
        mean = average(average(index[s, scene, arm]['all']['confidence_coverage']
                               for scene in SCENES) for s in SEEDS)
        close(summary['all']['confidence_coverage'], mean, 'seed-weighted coverage')
        checks.append(.94 <= mean <= .96)
        require(summary['passed'] is checks[-1], (arm, 'coverage screen'))
        if arm == 'column':
            require(summary['structured_gain'] is None, 'reference contrast')
        else:
            contrasts[arm] = contrast(index, arm, draws)
            for k, expected in contrasts[arm].items():
                close(summary['structured_gain'][k], expected, (arm, k))
    require(decision['passed'] is all(checks), 'joint screen')
    return contrasts


def audit(folder):
    expected = {'REPORT.md', 'experiment.json', 'scores.json', 'validation.json'}
    for line in (folder/'SHA256SUMS').read_text().splitlines():
        digest, name = line.split('  ', 1)
        require(name in expected, 'unexpected or duplicate checksum')
        expected.remove(name)
        require(sha256((folder/name).read_bytes()).hexdigest() == digest, name)
    require(not expected, 'incomplete checksums')
    info = json.loads((folder/'experiment.json').read_bytes())
    require(info['protocol_sha256'] == DIGEST and info['provenance']['synthetic'] is True and
            info['provenance']['hardware_ranking'] is None, 'provenance')
    require(info['protocol'] == dict(schema='dfid-volume-coverage/1', side=32, scenes=list(SCENES),
            first_seed=SEEDS.start, count=len(SEEDS), distance_ly=1000, reception_year=0, sd=.05,
            lower_acceptance=.94, upper_acceptance=.96, bootstrap_seed=192801, resamples=2000),
            'frozen design')
    rows = json.loads((folder/'scores.json').read_bytes())
    decision = json.loads((folder/'validation.json').read_bytes())
    gains = review(rows, decision)
    require(gains == review(rows[::-1], decision), 'row-order dependence')
    print('PASS coverage audit: 720 scores, 40 paired clusters, 2000 shared bootstrap draws, '
          'exact noise hits and counts, reversed row order. Tolerances abs=1e-12 rel=1e-11.')
    print('Confidence screen passed =', decision['passed'], '| gains and percentile intervals', gains)


if __name__ == '__main__':
    if len(sys.argv) != 2:
        raise SystemExit('Usage: python3 tests/volume_coverage.py COVERAGE_DIRECTORY')
    audit(Path(sys.argv[1]))
