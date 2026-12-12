"""Small independent M09 schedule including a simultaneous departure and arrival."""
import json
from pathlib import Path
import subprocess
import tempfile

root = Path(__file__).resolve().parents[1]
with tempfile.TemporaryDirectory() as work:
    def save(name, value):
        path = Path(work) / name
        path.write_text(json.dumps(value))
        return path
    def invoke(source, design, code=0):
        result = subprocess.run([root/'dfid','stream',save('source',source),save('design',design),profile],
                                capture_output=True,text=True)
        assert result.returncode == code, result.stderr
        if not code:
            return json.loads(result.stdout)
        assert not result.stdout
    # Four tiles, unit time per read, compute and write. One output slot.
    # R0=1 C0=2 R1=2 W0=3 C1=4 R2=4 W1=5 C2=6 R3=6 W2=7 C3=8 W3=9.
    device = dict(name='simple', bytes_per_ns=64, latency_ns=0, ops_per_ns=16, launch_ns=0, lanes=1)
    profile = save('device',dict(device=device, read_capacity=1,write_capacity=1))
    frame = dict(tiles=4, read_bytes=64,operations=16,write_bytes=16)
    stream = dict(schema='dfid-s04-stream/1',quality_passed=True,frame_interval_ns=10,frames=[frame]*4)
    base = dict(capacity=1,burst=1,storage_bytes_per_ns=64,storage_latency_ns=0,failed_frame=None,stall_ns=0)
    design = dict(schema='dfid-acquisition/1',policies=dict(base=base, fault=dict(base,failed_frame=0,stall_ns=11),
                                                           burst=dict(base,burst=2)))
    report = invoke(stream, design)
    assert report['ranking'] is None
    row = report['sweep'][0]
    assert row['service']['elapsed_ns']==9, row['service']
    runs = row['runs']
    assert runs['base']['dropped']==0 and runs['base']['elapsed_ns']==40
    assert runs['base']['storage_bytes']==256 and runs['base']['peak_frames']==1
    assert runs['fault']['fault_injected'] and runs['fault']['p95_latency_ns']==21
    assert [f['stored_ns'] for f in runs['fault']['timeline']]==[21,None,None,40]
    assert runs['burst']['dropped']==2 and runs['burst']['storage_bytes']==128
    assert invoke(dict(stream,quality_passed=False),design)['reason']=='failed instrument controls'
    invoke(dict(stream,frames=[]),design,2)
    invoke(dict(stream,frame_interval_ns=2**63-1),design,2)
    invoke(stream,dict(design,policies={'bad':dict(base,capacity=0)}),2)
print('PASS bounded acquisition, stalls, simultaneous arrivals, conservation and abstention')

with tempfile.TemporaryDirectory() as work:
    frozen = root/'evidence/2026-12-12/calibration.json'
    kernel = json.loads(frozen.read_text())
    def replay(stream, calibration, code=0):
        proc = subprocess.run([root/'dfid','cpu-stream', save('stream',stream),
                               root/'protocols/m09-v1.json',save('m06',calibration)],
                              text=True, capture_output=True)
        assert proc.returncode == code, proc.stderr
        if not code:
            return json.loads(proc.stdout)
    assert replay(stream,kernel)['status']=='WITHHELD'
    stream['frames'] = [dict(tiles=32,read_bytes=4096,operations=1024,write_bytes=128)] * 32
    copied = replay(stream,kernel)
    assert copied['status']=='EXPLORATORY'
    measured = json.loads(subprocess.check_output([root/'dfid','cpu-stream', save('stream',stream),
                                                  root/'protocols/m09-v1.json', frozen]))
    assert measured['status']=='CPU_KERNEL_ONLY'
    assert measured['scenarios']['median']['service_ns']==21116
    assert replay(dict(stream,quality_passed=False),kernel)['status']=='WITHHELD'
    replay(stream,dict(kernel,qualified=False),2)
    kernel['holdout'][0]['run']['projection']['ns']=[1]*41
    replay(stream,kernel,2)
    assert replay(stream,dict(kernel,qualified=False))['status']=='WITHHELD'
print('PASS CPU screen recomputation, failed controls and scope checks')
