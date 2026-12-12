"""Black-box acceptance suite. Python standard library only."""
import json, math, subprocess, tempfile, shutil
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[1]
allowed = dict(Core=[], Application=['Core'], Machine=['Core','Application'],
               Simulation=['Core','Application'], Cli=['Core','Application','Simulation','Machine'])
for p, deps in allowed.items():
    project = ET.parse(root/'src'/p/(p+'.csproj'))
    assert {Path(e.attrib['Include']).stem for e in project.iter('ProjectReference')} == set(deps)

def run(*args, code=0):
    p = subprocess.run([root/'dfid', *map(str,args)], cwd=blind, capture_output=True, text=True)
    assert p.returncode == code, (args,p.returncode,p.stderr)
    if code:
        assert not p.stdout and p.stderr
    else:
        return json.loads(p.stdout)

def put(name, value):
    path = tmp/name
    path.write_text(json.dumps(value))
    return path

with tempfile.TemporaryDirectory() as work:
    tmp = Path(work)
    blind = tmp/'isolated'
    blind.mkdir()
    f = json.loads((root.parent/'examples/cube-scenario.json').read_text())
    def geometry(code=0):
        return run('geometry','--scenario',put('case.json',f),'--format','json',code=code)
    g = geometry()
    assert [g[k+'_year'] for k in ('near','center','far')] == [-999.5,-1000,-1000.5]
    assert g['spread_years']==1 and math.isclose(g['small_angle_arcmin'],3.43774677,abs_tol=1e-8)
    assert not g['depth_measured'] and not g['reference_state_observed']
    f.update(emission_year=123,near_face_center_ly=42)
    assert geometry()==g
    f['reference_coordinate_year']=99
    assert geometry()['near_year']==g['near_year']
    f['reception_year']=1
    assert geometry()['far_year']==g['far_year']+1
    f['side_ly']=0
    geometry(2)
    run('observe',257,42,'far','probe',tmp/'bad',code=2)
    run('reconstruct',tmp/'missing',code=1)
    run('reconstruct',put('bad.json',{}),code=2)
    for mode in ['image','probe']:
        for sheet in ['near','far']:
            d=tmp/(mode+sheet)
            run('observe',8,42,sheet,mode,d)
            shutil.copyfile(d/'observation.json',blind/'x.json')
            assert len(list(blind.iterdir()))==1
            result=run('reconstruct','x.json')
            score=run('evaluate',d/'truth.json',put('estimate.json',result))
            assert result['depth']==(sheet if mode=='probe' else None)
            assert score['correct'] is (True if mode=='probe' else None)
        if mode=='image':
            assert (tmp/'imagenear/observation.json').read_bytes()==(tmp/'imagefar/observation.json').read_bytes()
    assert run('evaluate',tmp/'probenear/truth.json',tmp/'estimate.json')['correct'] is False
    run('observe',8,42,'near','image',tmp/'imagenear',code=2)
    m=dict(name='control',bytes_per_ns=1,latency_ns=0,ops_per_ns=1,launch_ns=0,lanes=1)
    t=dict(tiles=2,read_bytes=2,operations=5,write_bytes=1)
    def replay(mode='des',code=0):
        out=run('replay',put('t.json',t),put('m.json',m),mode,code=code)
        if out: return out['timing']
    # Reads finish at 2,4. One lane finishes at 7,12. Writes finish at 8,13.
    assert replay('serial')['elapsed_ns']==16
    assert replay()==dict(elapsed_ns=13,read_ns=4,compute_ns=10,write_ns=2,queue_ns=5)
    m['lanes']=2
    assert replay()['elapsed_ns']==10
    t['tiles']=1
    assert replay()==replay('serial')
    m['bytes_per_ns']=0
    replay(code=2)
    m['bytes_per_ns']=1
    t['read_bytes']=2**63-1
    replay(code=2)
print('PASS references, geometry, blind controls, evaluation, input errors, timing, overflow')
