"""S07 offline manifest audit and synthetic residual controls."""
from pathlib import Path
import copy
import hashlib
import json
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
folder = root / 'protocols/archive'
candidate = folder / 'lglbs.json'
control = folder / 'synthetic.json'
catalog = folder / 'approvals.json'
pairs = folder / 'synthetic-pairs.json'


def cli(*args, code=0):
    p = subprocess.run([root / 'dfid', 'archive', *args], text=True, capture_output=True)
    assert p.returncode == code, p.stderr
    if code:
        assert not p.stdout and p.stderr
        return
    return json.loads(p.stdout)


def read(path):
    return json.loads(path.read_text())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


decision = cli('audit', candidate, catalog)
assert decision == read(folder / 'lglbs-decision.json')
assert decision['decision'] == 'NO_GO' and 'UNVERIFIED_DATA_LICENSE' in decision['blockers']
# A denied manifest must never read the requested payload.
assert cli('replay', candidate, catalog, folder / 'does-not-exist') == decision
assert read(control)['calibration_sha256'] == digest(folder / 'synthetic-calibration.json')
audit = cli('audit', control, catalog)
assert audit['decision'] == 'ELIGIBLE' and audit['kind'] == 'synthetic'
replay = cli('replay', control, catalog, pairs)
assert replay['audit'] == audit and replay['pairs_sha256'] == digest(pairs)
scores = replay['scores']
assert [r['improvement'] for r in scores['regions']] == [3, 3, 1, -1]
assert (scores['mean_squared_candidate_z'], scores['mean_squared_baseline_z'],
        scores['mean_paired_improvement']) == (0.75, 2.25, 1.5)

with tempfile.TemporaryDirectory() as work:
    work = Path(work)
    altered, reviews, data = (work / f'{name}.json' for name in ('manifest', 'reviews', 'data'))

    def synthetic_revision(fields):
        altered.write_text(json.dumps({**read(control), **fields}))
        book = read(catalog)
        book['reviews'][0]['manifest_sha256'] = digest(altered)
        reviews.write_text(json.dumps(book))

    # Every check below must fail even with a matching review digest.
    for field, value, reason in [
        ('version', '', 'UNVERIFIED_PROVENANCE'),
        ('source_sha256', '0'*64, 'UNVERIFIED_PROVENANCE'),
        ('license_evidence', 'unknown', 'UNVERIFIED_DATA_LICENSE'),
        ('unit', None, 'MISSING_CALIBRATION'),
        ('calibration_sha256', 'bad', 'MISSING_CALIBRATION'),
        ('fit_lineage', ['TEST-A'], 'UNVERIFIED_HOLDOUT_LINEAGE'),
        ('held_out_lineage', ['X','X'], 'UNVERIFIED_HOLDOUT_LINEAGE'),
        ('input_tracer', 'secondary', 'TRACERS_NOT_DISTINCT'),
        ('pairs_sha256', None, 'MISSING_RESIDUAL_INPUT_DIGEST')
    ]:
        synthetic_revision({field: value})
        denied = cli('audit', altered, reviews)
        assert denied['decision'] == 'NO_GO' and denied['blockers'] == [reason]

    synthetic_revision({'version': '2'})
    assert cli('audit', altered, catalog)['blockers'] == ['MISSING_APPROVAL']
    for flag in ['permission_verified','calibration_verified','lineage_verified']:
        book = read(catalog)
        book['reviews'][0][flag] = False
        reviews.write_text(json.dumps(book))
        assert cli('audit', control, reviews)['decision'] == 'NO_GO'
    book = read(catalog)
    book['reviews'].append(copy.copy(book['reviews'][0]))
    reviews.write_text(json.dumps(book))
    cli('audit', control, reviews, code=2)

    data.write_bytes(pairs.read_bytes()+b' ')
    cli('replay', control, catalog, data, code=2)
    for field, value in [('sigma', 0), ('region', 'B'), ('lineage', 'train-1'), ('candidate', 1e300)]:
        table = read(pairs)
        table['rows'][0][field] = value
        data.write_text(json.dumps(table))
        synthetic_revision({'pairs_sha256': digest(data), 'source_sha256': digest(data)})
        cli('replay', altered, reviews, data, code=2)
    for field in ['unit','tracer','calibration_id','dataset']:
        data.write_text(json.dumps({**read(pairs), field: 'wrong'}))
        synthetic_revision({'pairs_sha256': digest(data), 'source_sha256': digest(data)})
        cli('replay', altered, reviews, data, code=2)
print('PASS S07 no-go decision, explicit review, provenance, isolation and synthetic residual checks')
