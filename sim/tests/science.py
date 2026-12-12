"""S03 CLI regression suite using only development scenes."""
import hashlib
import json
import math
import statistics
import subprocess
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
protocol = root / 'protocols/s03-v1.json'


def run(*args, code=0):
    proc = subprocess.run([root / 'dfid', *map(str, args)], cwd=blind,
                          capture_output=True, text=True)
    assert proc.returncode == code, (args, proc.stderr)
    if code:
        assert proc.stderr and not proc.stdout
    else:
        return json.loads(proc.stdout)


def put(name, value):
    path = tmp / name
    path.write_text(json.dumps(value))
    return path


def read(path):
    return json.loads(path.read_text())


with tempfile.TemporaryDirectory() as work:
    tmp = Path(work)
    blind = tmp / 'blind'
    blind.mkdir()
    for name, seed in [('a', 1002), ('b', 1002), ('c', 1003)]:
        run('noisy', 8, 7, 'near', seed, 0.5, tmp / name)
    a, b, c = [read(tmp / name / 'observation.json') for name in 'abc']
    assert a == b and a['schema'] == 'dfid-noisy-observation/1'
    assert a['data']['columns'] == c['data']['columns']
    assert a['data']['probe'] != c['data']['probe']
    assert set(a['data']) == {'side', 'columns', 'probe', 'variance'}
    assert a['data']['variance'] == 0.25
    for noise, sd in [(7, 1), (-7, 1), (12, -1), (12, 0), (12, 'NaN'), (12, '1e300')]:
        run('noisy', 8, 7, 'far', noise, sd, tmp / 'invalid', code=2)
    assert not (tmp / 'invalid').exists()

    def estimate(x, variance=0.25, code=0):
        obj = dict(a, data=dict(a['data'], probe=x, variance=variance))
        result = run('reconstruct', put('blind/input.json', obj), code=code)
        if not code:
            assert result['schema'] == 'dfid-probability-estimate/1'
            return result['data']

    assert estimate(None, None) == {'status': 'UNKNOWN', 'probability_near': 0.5}
    assert estimate(0.5) == {'status': 'INFERRED', 'probability_near': 0.5}
    assert estimate(0)['status'] == 'INFERRED'
    assert math.isclose(estimate(0)['probability_near'] + estimate(1)['probability_near'], 1)
    assert estimate(-1e308, 1e-300)['probability_near'] == 0
    assert estimate(1e308, 1e-300)['probability_near'] == 1
    assert list(blind.iterdir()) == [blind / 'input.json']
    for x, v in [(None, 1), (1, None), (1, 0), (1, -1)]:
        estimate(x, v, code=2)
    for bad in [dict(a, schema='new'), dict(a, truth='near'), dict(a, data=None)]:
        run('reconstruct', put('blind/input.json', bad), code=2)
    estimated = run('reconstruct', put('blind/input.json', a))
    score = run('evaluate', tmp / 'a/truth.json', put('estimate.json', estimated))
    p = estimated['data']['probability_near']
    assert math.isclose(score['brier'], (1 - p)**2) and not score['abstained']
    for bad in [dict(estimated, schema='other'), dict(estimated, data=dict(status='UNKNOWN', probability_near=0))]:
        run('evaluate', tmp / 'a/truth.json', put('estimate.json', bad), code=2)

    run('study', 'development', put('tampered.json', {}), tmp / 'invalid', code=2)
    summary = run('study', 'development', protocol, tmp / 'first')
    assert summary == run('study', 'development', protocol, tmp / 'second')
    assert summary['mode'] == 'development' and summary['passed'] is None
    manifest = read(tmp / 'first/manifest.json')
    for key, path in [('protocol', protocol), ('summary', tmp / 'first/summary.json'),
                      ('trials', tmp / 'first/trials.json')]:
        assert hashlib.sha256(path.read_bytes()).hexdigest() == manifest[key + '_sha256']
    trials = read(tmp / 'first/trials.json')
    z = [(t['probe'] - int(t['truth']=='near')) / t['sd'] for t in trials if t['method']=='probe']
    assert len(set(z)) == 2400 and abs(statistics.mean(z)) < .1 and .85 < statistics.variance(z) < 1.15
    assert trials == read(tmp / 'second/trials.json')
    assert len(trials) == 7200 and {t['seed'] for t in trials} == set(range(100))
    groups = {(x['sd'], x['method']): x for x in summary['cells']}
    assert len(groups) == 12
    for sd in [0.1, 0.5, 1, 2]:
        assert groups[sd, 'image']['abstention_rate'] == 1
        assert groups[sd, 'image']['mean_brier'] == 0.25
        for side in [8, 32, 64]:
            cell = [t for t in trials if t['sd'] == sd and t['side'] == side]
            signal = [t['probe'] for t in cell if t['method'] == 'probe']
            shuffled = [t['probe'] for t in cell if t['method'] == 'shuffled']
            assert len(signal) == 200 and signal != shuffled and sorted(signal) == sorted(shuffled)
        losses = [[] for _ in range(100)]
        for t in trials:
            if t['sd'] == sd and t['method'] == 'probe':
                probability = 1 / (1 + math.exp((0.5 - t['probe']) / sd**2))
                brier = (probability - (t['truth'] == 'near'))**2
                assert math.isclose(t['score']['brier'], brier, abs_tol=1e-14)
                losses[t['seed']].append(brier)
        means = [statistics.mean(g) for g in losses]
        cell = groups[sd, 'probe']
        assert all(len(g) == 6 for g in losses)
        assert math.isclose(cell['mean_gain'], 0.25 - statistics.mean(means))
        assert math.isclose(cell['seed_variance'], statistics.variance(means), rel_tol=1e-6)
        assert cell['lower95'] <= cell['mean_gain'] <= cell['upper95']
    assert groups[0.5, 'probe']['lower95'] > 0 >= groups[0.5, 'shuffled']['lower95']
    assert summary['sample_estimate'] <= read(protocol)['holdout']['count']
print('PASS S03 schemas, probability, scoring, independent streams, paired development and shuffle')
