"""Audit the recorded outputs without generating new test scenes or timing samples."""
from pathlib import Path
import gzip
import hashlib
import json
import math
import statistics
import subprocess

root = Path(__file__).resolve().parents[1]
folder = root / 'evidence/2026-12-12'
def load(name):
    return json.loads((folder/name).read_bytes())
subprocess.run(['sha256sum','--quiet','-c','SHA256SUMS'],cwd=folder,check=True)
manifest = load('manifest.json')
summary = load('summary.json')
raw = gzip.decompress((folder/'trials.json.gz').read_bytes())
assert hashlib.sha256(raw).hexdigest() == manifest['trials_sha256']
assert hashlib.sha256((folder/'summary.json').read_bytes()).hexdigest() == manifest['summary_sha256']
assert hashlib.sha256((root/'protocols/s03-v1.json').read_bytes()).hexdigest() == manifest['protocol_sha256']
rows = json.loads(raw)
assert len(rows) == 14400
assert {row['seed'] for row in rows} == set(range(100,300))
assert len({(r['seed'],r['side'],r['truth'],r['sd'],r['method']) for r in rows}) == len(rows)
for cell in summary['cells']:
    losses = []
    for row in rows:
        if (row['method'],row['sd']) != (cell['method'],cell['sd']):
            continue
        p = .5 if row['method']=='image' else 1/(1+math.exp((.5-row['probe'])/row['sd']**2))
        losses.append((int(row['truth']=='near')-p)**2)
        assert math.isclose(losses[-1],row['score']['brier'],abs_tol=1e-14)
    assert len(losses) == cell['trials'] == 1200
    assert math.isclose(statistics.mean(losses),cell['mean_brier'],abs_tol=1e-14)
primary = {c['method']: c for c in summary['cells'] if c['sd']==.5}
assert primary['probe']['lower95'] > 0 >= primary['shuffled']['lower95']
assert summary['passed'] and load('decision.json')['hardware_ranking'] is None
assert load('archive-audit.json')['decision'] == 'NO_GO'
assert load('report.json')['schema']=='dfid-s04-report/2'

for operation, args, expected in [
    ('cpu-stream',[folder/'stream.json',root/'protocols/m09-v1.json',folder/'calibration.json'],'cpu-stream.json'),
    ('stream',[folder/'stream.json',root/'protocols/m09-v1.json',root/'machines/bounded-cpu.json',
               root/'machines/bounded-offload.json'],'sweep.json'),
    ('machine',['placement',folder/'trace.json',root/'protocols/placement-v1.json'],'placement.json')]:
    replay = subprocess.check_output([root/'dfid', operation, *args])
    assert json.loads(replay) == load(expected)
print('PASS archived trial scores, digests and complete CPU, placement and acquisition timelines')
