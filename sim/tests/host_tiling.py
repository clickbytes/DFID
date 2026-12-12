"""B4 development parity and optional archived timing audit. No host study is started."""
from functools import lru_cache
import hashlib
from itertools import product
import json
import math
from pathlib import Path
import statistics
import struct
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
PROTOCOL = ROOT/'protocols/host-tiling-v1.json'
HASH = 'bcbffdb5649f350feb2bea7bf0c4f1d6c221d54bb0a36e40bfe15381409e77b3'


def draws(seed):
    """Emulate the .NET seeded subtractive stream using integers."""
    modulus = 2147483647
    state = [0]*56
    a = state[55] = 161803398-seed
    b = 1
    for i in range(1, 55):
        state[(21*i) % 55] = b
        a, b = b, (a-b) % modulus
    for _ in range(4):
        for i in range(1, 56):
            state[i] = (state[i]-state[1+(i+30) % 55]) % modulus
    i, j = 0, 21
    while True:
        i, j = i % 55 + 1, j % 55 + 1
        state[i] = (state[i]-state[j]) % modulus
        yield state[i] * (1.0 / modulus)


@lru_cache(maxsize=4)
def oracle(n, k, seed=73019):
    data = draws(seed)
    output = [0.] * (k*n*n)
    for slab in range(k):
        for _ in range(n//k):
            for i in range(slab*n*n, (slab+1)*n*n):
                output[i] += 1-next(data)
    packed = b''.join(struct.pack('<d', total/(n//k)) for total in output)
    return hashlib.sha256(packed).hexdigest()


def development():
    assert hashlib.sha256(PROTOCOL.read_bytes()).hexdigest() == HASH
    cli = [ROOT/'dfid', 'experiment']
    results = json.loads(subprocess.check_output([*cli, 'host-tiling-check'], timeout=10))
    assert [(r['side'], r['slabs'], r['width']) for r in results] == [
        (n,k,w) for n,k in product([16,32],[1,4]) for w in (n,3,5)]
    for row in results:
        assert row['output_sha256'] == oracle(row['side'], row['slabs'])
    with tempfile.TemporaryDirectory() as work:
        changed = Path(work)/'changed.json'
        changed.write_bytes(PROTOCOL.read_bytes() + b' ')
        proc = subprocess.run([*cli, 'host-tiling', changed], capture_output=True, timeout=10)
        assert proc.returncode == 2 and not proc.stdout and b'frozen' in proc.stderr
    print('PASS B4 bit-exact float64 projection on development sides and protocol digest guard')


def verify_arm(arm, trial, label, frequency, indices):
    rounds = trial['samples']
    observations = [sample['ticks'][label] for sample in rounds]
    median = statistics.median(observations)
    assert math.isclose(arm['median_ns'], median*1e9/frequency, rel_tol=1e-12)
    if label == 0:
        assert arm['reduction'] is None
        return
    gains = [1-sample['ticks'][label]/sample['ticks'][0] for sample in rounds]
    medians = [statistics.median(gains[i] for i in draw) for draw in indices]
    intervals = statistics.quantiles(medians, n=1000, method='inclusive')
    for key, value in [('median', statistics.median(gains)),
                       ('lower95', intervals[24]), ('upper95', intervals[974])]:
        assert math.isclose(arm['reduction'][key], value, rel_tol=1e-12, abs_tol=1e-14)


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
        product((64,88,160,192,224,128,256),(1,4)))
    boot = draws(270733)
    indices = [[int(next(boot)*41) for _ in range(41)] for _ in range(2000)]
    ticks = 0
    control = primary = True
    for trial in results['trials']:
        n, k = trial['side'], trial['slabs']
        assert len(trial['samples']) == 41 and len(trial['arms']) == 3
        assert len(bytes.fromhex(trial['output_sha256'])) == 32
        order = [0,1,2]
        shuffle = draws(58913 + 10*n+k)
        for sample in trial['samples']:
            for i in range(2):
                j = i + int(next(shuffle)*(3-i))
                order[i], order[j] = order[j], order[i]
            assert order == sample['order'], (n, k, order, sample['order'])
            assert len(sample['ticks']) == 3 and all(type(t) is int and t > 0 for t in sample['ticks'])
            ticks += sum(sample['ticks'])
        fit = max(w for w in range(1,n+1) if math.ceil(8*(n+k)*w/256)*288 <= 65536)
        for i, arm in enumerate(trial['arms']):
            assert arm['label'] == ['full','fit','half'][i]
            assert arm['width'] == [n, fit, max(1, fit//2)][i]
            verify_arm(arm, trial, i, capture['timer_hz'], indices)
        gain = trial['arms'][1]['reduction']
        if n == 64:
            passed = abs(gain['median']) <= .05
            assert trial['role'] == 'control'
            control &= passed
        elif n in (128,256):
            passed = None
            assert trial['role'] == 'diagnostic'
        else:
            passed = gain['median'] >= .05 and gain['lower95'] > 0
            assert trial['role'] == 'primary'
            primary &= passed
        assert trial['passed'] is passed
    assert ticks * 1000 / capture['timer_hz'] <= phase['elapsed_ms'] + .001
    assert results['control_passed'] is control and results['primary_passed'] is primary
    assert results['passed'] is (control and primary)
    print('PASS B4 raw samples, within-round order, paired bootstrap and screen. Screen passed =',
          results['passed'])


if __name__ == '__main__':
    development()
    if len(sys.argv) > 1:
        audit(json.loads(Path(sys.argv[1]).read_bytes()))
