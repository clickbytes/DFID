"""B7 tiny parity controls and optional independent replay of archived timing data."""
import hashlib
from itertools import product
import json
from pathlib import Path
import subprocess
import sys
import tempfile

from host_tiling import ROOT, draws, oracle, verify_arm

PROTOCOL = ROOT/'protocols/host-locality-v1.json'
HASH = '09a935dea9e6a3c17c7d2087cc9acf956d5d93773e4ab31b0d7bf5f850f4306d'


def development():
    assert hashlib.sha256(PROTOCOL.read_bytes()).hexdigest() == HASH
    cli = [ROOT/'dfid', 'experiment']
    results = json.loads(subprocess.check_output([*cli, 'host-locality-check'], timeout=10))
    assert [(r['side'], r['slabs'], r['label']) for r in results] == list(
        product([12, 20], [1, 4], range(4)))
    for row in results:
        assert row['output_sha256'] == oracle(row['side'], row['slabs'], 83021)
    with tempfile.TemporaryDirectory() as work:
        changed = Path(work)/'changed.json'
        changed.write_bytes(PROTOCOL.read_bytes() + b' ')
        proc = subprocess.run([*cli, 'host-locality', changed], capture_output=True, timeout=10)
        assert proc.returncode == 2 and not proc.stdout and b'frozen' in proc.stderr
    print('PASS B7 full row, duplicate, plane, partial band and protocol digest guard')


def audit(capture):
    assert capture['protocol_sha256'] == HASH
    assert capture['design'] == json.loads(PROTOCOL.read_bytes())
    assert capture['hardware_ranking'] is None and capture['configuration'] == 'Release'
    assert capture['core'] >= 0 and capture['tiering'] == '0' and capture['timer_hz'] > 0
    assert all(len(entry['sha256']) == 64 for entry in capture['binaries'])
    phase = capture['phase']
    assert min(phase.values()) > 0
    results = capture['results']
    assert [(x['side'], x['slabs']) for x in results['trials']] == list(
        product((108,148,188,228,128,256),(1,4)))
    boot = draws(370739)
    indices = [[int(next(boot)*41) for _ in range(41)] for _ in range(2000)]
    ticks = 0
    control = primary = True
    for trial in results['trials']:
        n, k = trial['side'], trial['slabs']
        assert len(trial['samples']) == 41 and len(trial['arms']) == 4
        assert len(bytes.fromhex(trial['output_sha256'])) == 32
        order = [0,1,2,3]
        shuffle = draws(68917 + 10*n+k)
        for sample in trial['samples']:
            for i in range(3):
                j = i + int(next(shuffle)*(4-i))
                order[i], order[j] = order[j], order[i]
            assert order == sample['order'], (n, k, order, sample['order'])
            assert len(sample['ticks']) == 4 and all(type(t) is int and t > 0 for t in sample['ticks'])
            ticks += sum(sample['ticks'])
        for i, arm in enumerate(trial['arms']):
            assert arm['label'] == ['row','duplicate','plane','block'][i]
            assert arm['width'] == n
            verify_arm(arm, trial, i, capture['timer_hz'], indices)
        duplicate = trial['arms'][1]['reduction']
        check = abs(duplicate['median']) <= .05
        assert trial['control_passed'] is check
        control &= check
        gain = trial['arms'][2]['reduction']
        if n in (128,256):
            passed = None
            assert trial['role'] == 'diagnostic'
        else:
            passed = gain['median'] >= .05 and gain['lower95'] > 0
            assert trial['role'] == 'primary'
            primary &= passed
        assert trial['plane_passed'] is passed
    assert ticks * 1000 / capture['timer_hz'] <= phase['elapsed_ms'] + .001
    assert results['control_passed'] is control and results['primary_passed'] is primary
    assert results['passed'] is (control and primary)
    print('PASS B7 order, paired bootstrap and screen. Screen passed =', results['passed'])


if __name__ == '__main__':
    development()
    if len(sys.argv) > 1:
        audit(json.loads(Path(sys.argv[1]).read_bytes()))
