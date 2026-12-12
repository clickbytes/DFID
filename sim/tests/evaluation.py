"""S05 and S06 contract controls. Does not read real observations or generate trajectories."""
from copy import deepcopy
import json
import math
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
forecast = json.loads((root / 'protocols/s05-control.json').read_text())
ranking = json.loads((root / 'protocols/s06-control.json').read_text())


def score(command, obj, code=0):
    with tempfile.TemporaryDirectory() as work:
        request = Path(work) / 'request.json'
        request.write_text(json.dumps(obj))
        result = subprocess.run([root / 'dfid', command, request], cwd=work, text=True, capture_output=True)
        assert result.returncode == code, result.stderr
        if code:
            assert not result.stdout and result.stderr
        else:
            return json.loads(result.stdout)


out = score('forecast-score', forecast)
assert (out['supported_through_years'], out['first_failed_years']) == (1, 2)
first, second, third = out['horizons']
assert first['metrics'] == dict(persistence_mse=5, baseline_mse=1, forecast_mse=0.25,
                                mean_gain=4.75, coverage95=1, max_balance_error=0)
assert second['reason'] == 'persistence' and second['status'] == 'UNKNOWN'
assert third['metrics'] is None and third['reason'] == 'after-first-failure'
for override, reason in [
    (dict(budget=dict(before=1, after=2, net_change=0)), 'conservation'),
    (dict(lower95=2, upper95=2.9), 'coverage'),
    (dict(truth=None), 'missing-evidence'),
    (dict(forecast=None), 'missing-evidence'),
    (dict(budget=None), 'missing-evidence'),
    (dict(baseline=3), 'simple-baseline')
]:
    data = deepcopy(forecast)
    rows = data['horizons'][0]['cases']
    rows[0].update(override)
    if reason == 'simple-baseline':
        rows[1]['baseline'] = rows[1]['truth']
    out = score('forecast-score', data)
    assert out['supported_through_years'] is None and out['horizons'][0]['reason'] == reason
for bad in [dict(scene='A'), dict(initial=2), dict(lower95=10)]:
    data = deepcopy(forecast)
    data['horizons'][1]['cases'][1].update(bad)
    score('forecast-score', data, code=2)
score('forecast-score', dict(forecast, horizons=forecast['horizons'][::-1]), code=2)

out = score('rank-score', ranking)
assert out == score('rank-score', ranking)
assert out['stable_order'] == ['A', 'B', 'C'] and out['status'] == 'STABLE'
base = out['scenarios'][0]
# C_delta = [[1,.25],[.25,1]] including both off-diagonal cross terms.
assert math.isclose(base['scores'][0]['distance_squared'], 16/15)
assert base['control']['recall_at_k'] == 1 and base['control']['false_matches'] == 0
assert 0 < base['control']['mean_shuffled_recall_at_k'] < 1
swapped = score('rank-score', dict(ranking, planted_ids=['B']))
assert swapped['stable_order'] == out['stable_order']
assert swapped['scenarios'][0]['control']['false_matches'] == 1

for key, value in [('scale_ly', 500), ('shape', 'cube-side'), ('frame', 'other'),
                   ('epoch_years', [0]), ('mode', 'REF'), ('resolution_id', 'other'),
                   ('selection_id', 'other'), ('completeness_id', 'other')]:
    data = deepcopy(ranking)
    data['scenarios'][0]['candidates'][0]['region']['support'][key] = value
    out = score('rank-score', data)
    assert out['stable_order'] is None and out['status'] == 'UNKNOWN'
    assert out['scenarios'][0]['scores'][0]['distance_squared'] is None

for field, value in [('values', [None, 0]), ('basis', []), ('covariance', None),
                     ('covariance', [[1, 0], [1, 1]]), ('covariance', [[1, 1], [1, 1]]),
                     ('cross_covariance', None), ('cross_covariance', [[-3, 0], [0, -3]]),
                     ('cross_covariance', [[1, .25], [.25, 1]])]:
    data = deepcopy(ranking)
    item = data['scenarios'][0]['candidates'][0]
    target = item if field == 'cross_covariance' else item['region']
    target[field] = value
    out = score('rank-score', data)
    assert out['stable_order'] is None and out['scenarios'][0]['order'] is None
    assert out['scenarios'][0]['scores'][0]['distance_squared'] is None

data = deepcopy(ranking)
data['scenarios'][1]['candidates'][0]['region']['values'] = [10, 0]
assert score('rank-score', data)['status'] == 'UNSTABLE'
data['scenarios'][1]['candidates'][0]['region']['values'] = [2, 1]
assert score('rank-score', data)['scenarios'][1]['status'] == 'AMBIGUOUS'
for mode in ['TRAJ', 'REF']:
    data = deepcopy(ranking)
    for scenario in data['scenarios']:
        for profile in [scenario['reference']] + [c['region'] for c in scenario['candidates']]:
            profile['support']['mode'] = mode
            if mode == 'TRAJ':
                profile['support']['epoch_years'] = [-5, -4]
                profile['basis'] = profile['basis'][:1]
    assert score('rank-score', data)['status'] == 'STABLE'

print('PASS S05 paired horizons, budget, coverage and S06 support, covariance, stability and controls')
