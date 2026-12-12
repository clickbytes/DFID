"""Recompute the M06 model and gate independently on small non-study inputs."""
import json
import math
from pathlib import Path
import statistics
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
protocol = json.loads((root / 'protocols/m06-v1.json').read_text())
protocol.update(training=[10, 14], holdout=[11, 13], warmup=2, repetitions=30)
with tempfile.TemporaryDirectory() as work:
    path = Path(work) / 'fixture.json'
    def invoke(options, expected):
        path.write_text(json.dumps(options))
        run = subprocess.run([root / 'dfid', 'calibrate', path], text=True, capture_output=True)
        assert run.returncode == expected, run.stderr
        if expected == 0:
            return json.loads(run.stdout)
        assert not run.stdout and run.stderr

    result = invoke(protocol, 0)
    invoke(dict(protocol, holdout=[11, 10]), 2)
    invoke(dict(protocol, repetitions=29), 2)
    invoke(dict(protocol, max_median_absolute_percentage_error=100), 2)
    invoke(dict(protocol, training=None), 2)

assert result['measurement_phase']['allocated_bytes'] > 0
assert result['measurement_phase']['elapsed_ms'] > 0
assert result['measurement_phase']['process_cpu_ms'] >= 0
median = statistics.median
train = [p['run'] for p in result['training']]
for group in ['training', 'holdout']:
    assert [p['run']['side'] for p in result[group]] == protocol[group]
    for p in result[group]:
        run = p['run']
        for field in ('copy', 'addition', 'projection'):
            samples = run[field]['ns']
            assert len(samples) == 30 and min(samples) > 0
            assert math.isclose(median(samples), run[field]['median'])
bandwidth = median(8 * r['side']**3 / r['copy']['median'] for r in train)
rate = median(r['side']**3 / r['addition']['median'] for r in train)
def total(side):
    return 4 * (side**3 + side**2) / bandwidth + side**3 / rate

multiplier = median(r['projection']['median'] / total(r['side']) for r in train)
passed = True
for p in result['holdout']:
    prediction = total(p['run']['side']) * multiplier
    assert math.isclose(prediction, p['projected_ns'])
    error = median(abs(1 - prediction / v) * 100 for v in p['run']['projection']['ns'])
    assert math.isclose(error, p['median_absolute_percentage_error'], abs_tol=1e-10)
    passed &= error <= 20
a, b = [p['run']['projection'] for p in result['holdout']]
assert result['reversed'] == (b['p90'] < a['p10'])
assert result['qualified'] == (passed and not result['reversed'])
print('PASS independent calibration fit, holdout errors and decision')
