"""Audit C1 and C2 using raw density blocks and exhaustive short binary rays."""
from collections import Counter
import hashlib
import itertools
import json
import math
import shutil
from pathlib import Path
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[1]
archive = root / 'evidence/resolution-v1'
sides = (16, 32, 64)
scenes = ('uniform', 'gaussian-cloud', 'filaments', 'overlapping-clouds',
          'moving-cloud', 'multi-component')
seeds = range(81000, 81008)
epsilon = 1e-12


def read(path):
    return json.loads(path.read_bytes())


def execute(*args, expected=0):
    proc = subprocess.run([root / 'dfid', 'experiment', *map(str, args)],
                          capture_output=True, timeout=60)
    assert proc.returncode == expected, (args, proc.stderr)


def check_files(folder):
    expected = {'scores.json', 'validation.json', 'experiment.json', 'witnesses.json'}
    for line in (folder / 'SHA256SUMS').read_text().splitlines():
        digest, name = line.split('  ')
        expected.remove(name)
        assert hashlib.sha256((folder / name).read_bytes()).hexdigest() == digest
    assert not expected
    meta = read(folder / 'experiment.json')
    assert meta['schema'] == 'dfid-resolution/1' and meta['truth_side'] == 64
    assert meta['noise_sd'] == meta['missing_fraction'] == meta['reception_year'] == 0
    assert meta['distance_ly'] == 1000 and meta['provenance']['synthetic']
    assert meta['controls'] == [dict(side=n, distinguished=True) for n in sides]
    keys = ('fixed_invariant uniform_control nested_monotone consistent_benefit '
            'ambiguous_interiors unique_endpoints fewer_with_four sensitivity_control')
    assert read(folder / 'validation.json') == dict.fromkeys(keys.split(), True)


def grid_scores(folder):
    rows = read(folder / 'scores.json')
    scores = {(r['scene'], r['seed'], r['slabs'], r['detector'], r['output']): r['rmse']
              for r in rows}
    assert len(rows) == len(scores) == 480
    for scene, seed, k in itertools.product(scenes, seeds, (1, 4)):
        fixed = [scores[scene, seed, k, 16, n] for n in sides]
        matched = [scores[scene, seed, k, n, n] for n in sides]
        assert all(0 <= v <= 1 for v in fixed + matched)
        assert max(fixed) - min(fixed) <= epsilon
        assert all(b <= a + epsilon for a, b in zip(matched, matched[1:]))
        if scene == 'uniform':
            assert max(fixed + matched) <= epsilon
        else:
            assert matched[0] - matched[-1] > epsilon
    return scores


def direct_rmse(field, n, k):
    # Compute residuals within each rectangular block directly from the fine cube.
    w, h = 64 // n, 64 // k
    offsets = [4096*z + 64*y + x for z, y, x in itertools.product(range(h), range(w), range(w))]
    residuals = []
    for z, y, x in itertools.product(range(0, 64, h), range(0, 64, w), range(0, 64, w)):
        start = z*4096 + y*64 + x
        block = [field[start+i] for i in offsets]
        mean = math.fsum(block) / len(block)
        residuals.append(math.fsum((v-mean)**2 for v in block))
    return math.sqrt(math.fsum(residuals) / 64**3)


def profile(ray, k):
    t = len(ray) // k
    return tuple(ray[i:i+t].count('1') for i in range(0, len(ray), t))


def ambiguity(folder):
    rows = read(folder / 'witnesses.json')
    cases = {(r['side'], r['slabs'], r['occupancy']): r for r in rows}
    assert len(rows) == len(cases) == 24
    for k in (1, 4):
        counts = Counter(profile(format(i, '016b'), k) for i in range(2**16))
        for n, q in itertools.product(sides, (0, .25, .5, 1)):
            r = cases[n, k, q]
            t = n // k
            m = int(t*q)
            a, b = r['near'], r['far']
            assert a == ('1'*m + '0'*(t-m))*k and b == a[::-1]
            assert r['exact'] and profile(a, k) == profile(b, k) == (m,)*k
            assert r['hamming_fraction'] == sum(x != y for x, y in zip(a, b)) / n
            count = math.comb(t, m)**k
            assert r['count'] == str(count)
            if n == 16:
                assert count == counts[(m,)*k]
            if 0 < q < 1:
                assert a != b and count > 1
                assert int(cases[n, 4, q]['count']) < int(cases[n, 1, q]['count'])
            else:
                assert a == b and count == 1
            if k == 1 and q == .5:
                assert profile(a, 4) != profile(b, 4)


with tempfile.TemporaryDirectory() as temp:
    out = Path(temp) / 'pilot'
    execute('resolution', '--output', out)
    execute('resolution', '--output', out, expected=2)
    execute('resolution', '--grid', 32, expected=2)
    for folder in (archive, out):
        check_files(folder)
        ambiguity(folder)
    reference = grid_scores(archive)
    fresh = grid_scores(out)
    assert all(abs(v-reference[key]) <= epsilon for key, v in fresh.items())
    samples = list(itertools.product(scenes, seeds)) if '--full' in sys.argv else [('multi-component', 81000)]
    for scene, seed in samples:
        path = Path(temp) / f'{scene}-{seed}'
        execute('run', '--grid', 64, '--noise', 0, '--universe', scene, '--seed', seed, '--output', path)
        field = read(path / 'ground-truth.json')['density']
        shutil.rmtree(path)
        for k, n in itertools.product((1, 4), sides):
            assert abs(direct_rmse(field, n, k) - fresh[scene, seed, k, n, n]) <= epsilon
    print(f'PASS C1 480 rows, raw fields checked = {len(samples)}, C2 24 witnesses and exhaustive 16-bit counts')
