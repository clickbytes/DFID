"""S04 synthetic development controls, independent detector checks and gate failures."""
from pathlib import Path
import hashlib
import json
import math
import statistics
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
protocol = root / 'protocols/s04.json'
settings = json.loads(protocol.read_text())


def read(path):
    return json.loads(path.read_text())


def run(out, source=protocol, code=0):
    p = subprocess.run([root / 'dfid', 'instrument', source, out], capture_output=True, text=True)
    assert p.returncode == code, p.stderr
    if code:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def verify_checksums(path):
    files = set()
    for entry in (path / 'SHA256SUMS').read_text().splitlines():
        digest, name = entry.split('  ')
        assert hashlib.sha256((path / name).read_bytes()).hexdigest() == digest
        files.add(path / name)
    assert files == set(path.rglob('*.json'))


def response_checks(path):
    report = read(path / 'report.json')
    assert report['quality_passed'] and report['probe_correct'] and report['equivalent_images']
    assert read(path / 'settings.json') == settings
    trace = {'tiles': 32, 'read_bytes': 4096, 'operations': 1024, 'write_bytes': 128}
    assert read(path / 'trace.json') == trace
    stream = read(path / 'stream.json')
    assert stream == dict(schema='dfid-s04-stream/1', quality_passed=True,
                          frames=[trace] * 32, frame_interval_ns=50000)
    assert len(report['mapping']) == 32
    assert set(report['cases']) == {'psf', 'ideal', 'poisson', 'sampling', 'read', 'missing', 'drift', 'combined'}
    assert report['cases']['drift']['mean_nominal_residual'] > 0
    assert report['cases']['missing']['missing'] > 0
    assert all(v['passed'] for v in report['cases'].values())
    pairs = {}
    masked = [set() for _ in range(settings["side"]**2)]
    residuals = {mode: [] for mode in ('poisson', 'read', 'combined')}
    for index, row in enumerate(report['mapping']):
        name = f'{index:03d}.json'
        assert row == dict(frame_id=index, observation=f'observations/{name}')
        truth = read(path / 'truth' / name)
        obs = read(path / row['observation'])
        raw = read(path / 'raw' / name)
        probe = read(path / 'probes' / name)
        total = sum(truth['columns'])
        assert probe['near_column_sum'] == (total if truth['depth'] == 'near' else 0)
        pairs.setdefault(truth['seed'], {})[truth['depth']] = obs
        if truth['depth'] == 'near':
            for i, count in enumerate(obs['missing']['calibrated_electrons']):
                if count is None:
                    masked[i].add(truth['columns'][i])
        for mode, image in obs.items():
            assert set(image) == {'side', 'calibrated_electrons'}
            side = 16 if mode in ('sampling', 'combined') else 32
            assert image['side'] == side
            data = image['calibrated_electrons']
            counts = raw[mode]['raw_counts']
            gain = raw[mode]['gain']
            expected = truth['expected_electrons'][mode]
            assert len(data) == len(counts) == len(expected) == side**2
            assert math.isclose(sum(expected), 2 * total, rel_tol=1e-12)
            for x, y, e in zip(data, counts, expected):
                if x is None:
                    assert y is None and mode in ('missing', 'combined')
                    continue
                assert math.isclose(x*gain, y, abs_tol=1e-10)
                if mode not in residuals:
                    assert math.isclose(x, e, abs_tol=1e-10)
                elif truth['depth'] == 'near':
                    variance = (0 if mode == 'read' else e) + (0 if mode == 'poisson' else settings['read_sd']**2)
                    residuals[mode].append((x-e)/math.sqrt(variance))
        # Corner returns two outward lobes. Independently check the first 2x2 bin.
        a = truth['columns']
        assert math.isclose(obs['psf']['calibrated_electrons'][0], 2*(0.8*a[0] + 0.1*(a[1]+a[32])))
        assert obs['sampling']['calibrated_electrons'][0] == 2*(a[0]+a[1]+a[32]+a[33])
        assert all(v >= 0 and v == int(v) for v in obs['poisson']['calibrated_electrons'])
    # Offset-seeded mask v1 never hid non-neighbouring intensities at the same pixel.
    diverse = sum(any(2 <= abs(a-b) <= 7 for a in levels for b in levels) for levels in masked)
    assert diverse > 200, diverse
    assert set(pairs) == set(range(42, 58))
    assert all(p['near'] == p['far'] for p in pairs.values())
    for mode, zs in residuals.items():
        stats = report['cases'][mode]
        assert stats['valid'] == len(zs) >= 1024
        assert abs(statistics.mean(zs)) <= 0.1 and 0.85 <= statistics.variance(zs) <= 1.15
        assert math.isclose(stats['mean_z'], statistics.mean(zs), abs_tol=1e-12)
        assert math.isclose(stats['variance_z'], statistics.variance(zs), abs_tol=1e-12)


with tempfile.TemporaryDirectory() as tmp:
    directory = Path(tmp)
    first, second = directory / 'first', directory / 'second'
    assert run(first)['quality_passed'] and run(second)['quality_passed']
    response_checks(first)
    verify_checksums(first)
    verify_checksums(second)
    assert (first / 'SHA256SUMS').read_bytes() == (second / 'SHA256SUMS').read_bytes()
    run(first, code=2)
    verify_checksums(first)
    custom = directory / 'settings.json'
    for key, value in [('schema', 'x'), ('side', 7), ('bin', 0), ('first_seed', 99),
                       ('frame_interval_ns', 0), ('pairs', 0), ('end_gain', 0),
                       ('read_sd', -1), ('missing_fraction', 2)]:
        custom.write_text(json.dumps({**settings, key: value}))
        run(directory / 'invalid', custom, 2)
        assert not (directory / 'invalid').exists()
    for name, changes in [('sparse', dict(side=8, pairs=2)), ('blind', dict(missing_fraction=1))]:
        custom.write_text(json.dumps({**settings, **changes}))
        out = directory / name
        assert not run(out, custom)['quality_passed']
        assert not read(out / 'stream.json')['quality_passed']
        stats = read(out / 'report.json')['cases']['combined']
        assert not stats['passed'] and stats['valid'] < 1024
        if name == 'blind':
            assert stats['valid'] == 0 and stats['variance_z'] is None
print('PASS S04 response, ambiguity, calibrated flux and noise diagnostics, replay export, failed gates')
