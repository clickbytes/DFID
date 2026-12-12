"""Write the I09 local evidence summary. The CLI supplies the numerical results."""
import hashlib
import json
from pathlib import Path
import sys

def report(folder, mode):
    def read(name):
        return json.loads((folder / name).read_bytes())
    def digest_of(name):
        return hashlib.sha256((folder / name).read_bytes()).hexdigest()
    if digest_of('calibration.json') != 'ea6122bf2b1490f3526d726c0ded7527648099266002f2d6d9511b7efab1e7e9':
        raise ValueError('Expected reviewed M06 evidence')
    summary = read(f'{mode}/summary.json')
    manifest = read(f'{mode}/manifest.json')
    if digest_of('protocols/s03-v1.json') != manifest['protocol_sha256']:
        raise ValueError('Protocol mismatch')
    for item in ['trials', 'summary']:
        digest = hashlib.sha256((folder / mode / f'{item}.json').read_bytes()).hexdigest()
        if digest != manifest[f'{item}_sha256']:
            raise ValueError(f'S03 digest mismatch for {item}')
    instrument = read('instrument/report.json')
    calibration = read('calibration.json')
    capture = read('cpu-stream.json')
    sweep = read('sweep.json')
    if summary['mode'] != mode or sweep['quality_passed'] != instrument['quality_passed']:
        raise ValueError('Inconsistent experiment inputs')
    if read('protocols/m06-v1.json') != calibration['protocol'] or read('instrument/settings.json') != read('protocols/s04.json'):
        raise ValueError('Mismatched timing or observation settings')
    stream = read('instrument/stream.json')
    if stream['quality_passed'] != instrument['quality_passed'] or len(stream['frames']) != len(instrument['mapping']):
        raise ValueError('Stream and report disagree')
    archive = read('archive-audit.json')
    forecast = read('forecast.json')
    rank = read('rank.json')
    placement = read('placement.json')
    dirty = (folder/'worktree.txt').exists() and (folder/'worktree.txt').stat().st_size > 0
    evidence = dict(schema='dfid-review/1', revision=(folder/'revision.txt').read_text().strip(),
                    worktree_changes=dirty, archive=archive['decision'], timing_source='8a7da39',
                    placement=placement['ranking_status'], split=mode, science=summary['passed'], instrument=instrument['quality_passed'],
                    cpu_screen=calibration['qualified'], cpu_replay=capture['status'],
                    hardware_ranking=None, reason='No second calibrated platform or measured storage costs')
    (folder/'decision.json').write_text(json.dumps(evidence, indent=2)+'\n')
    lines = ['# DFID.Sim local experiment', '',
             f"Replay revision `{evidence['revision']}`, local changes = {dirty}. See source.sha256 and SHA256SUMS.",
             f"S03 {mode} split. M06 and the archived S03 holdout were collected at 8a7da39. "
             "Replay does not add independent evidence.", '',
             '## Synthetic depth and instrument checks', '',
             '| Method | Seed clusters | Brier | Gain and 95% interval | Abstention |',
             '|---|---:|---:|---|---:|']
    for c in summary['cells']:
        if c['sd'] == summary['primary_sd']:
            lines.append(f"| {c['method']} | {c['seed_count']} | {c['mean_brier']:.5f} | "
                         f"{c['mean_gain']:.5f} [{c['lower95']:.5f}, {c['upper95']:.5f}] | {c['abstention_rate']:.1%} |")
    decision = {None: 'development only', True: 'passed', False: 'failed'}[summary['passed']]
    lines.extend(['', f"S03 at SD {summary['primary_sd']} {decision}. S04 control pass = {instrument['quality_passed']}. "
                  'The noise likelihood matches the synthetic generator. No transfer to sky data was tested.',
                  '', '## Additional controls', '',
                  f"On hand-written test inputs S05 first fails at {forecast['first_failed_years']} years "
                  f"and S06 returns {rank['status']}. Neither result is an astronomical estimate.",
                  f"S07 {archive['decision']} for {archive['dataset']}. " + ', '.join(archive['blockers']) + '.',
                  '', '## Sequential projection timing', '',
                  '| Split | Side | Prediction ns | Median ns | Median absolute percentage error |',
                  '|---|---:|---:|---:|---:|'])
    for split in ['training','holdout']:
        for row in calibration[split]:
            r = row['run']
            lines.append(f"| {split} | {r['side']} | {row['projected_ns']:.1f} | "
                         f"{r['projection']['median']:.1f} | {row['median_absolute_percentage_error']:.2f}% |")
    lines.extend(['', f"M06 screen pass = {calibration['qualified']}. Peak process memory was "
                  f"{calibration['peak_resident_bytes']} bytes. This screen applies only to the timed kernel.",
                  '', '## Virtual acquisition', '',
                  '| Service model | Policy | Dropped frames | Peak frames | p95 latency ns |',
                  '|---|---|---:|---:|---:|'])
    def add(name, runs):
        for policy, r in runs.items():
            lines.append(f"| {name} | {policy} | {r['dropped']} | {r['peak_frames']} | {r['p95_latency_ns']} |")
    for result in sweep['sweep']:
        add(result['profile']['device']['name'],result['runs'])
    for key, value in capture.get('scenarios',{}).items():
        add('Sequential CPU ' + key, value['runs'])
    lines.extend(['', 'The burst policy quadruples offered load. A fault stalls the writer on the first frame.',
                  f"Placement comparison status is {placement['ranking_status']}. CPU times are repeated service "
                  "assumptions from the archived host, not measured acquisition latency.",
                  capture.get('reason',''), f"CPU stream status is {capture['status']}. Latencies exclude dropped frames. "
                  'Storage and all concurrent profiles use illustrative parameters.',
                  '', '## Decision', '', evidence['reason'] + '. Withhold architecture ranking.'])
    if not calibration['qualified']:
        lines.append('Inspect component residuals and use new holdouts before revising the timing model.')
    if not instrument['quality_passed'] or summary['passed'] is False:
        lines.append('Revisit failed controls before integrating this observation workload.')
    (folder/'REPORT.md').write_text('\n'.join(lines)+'\n')

if __name__ == '__main__':
    report(Path(sys.argv[1]), sys.argv[2])
