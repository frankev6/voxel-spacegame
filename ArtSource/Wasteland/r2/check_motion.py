"""Mac-only motion checks. Use one disposable rig and independent rest builds."""
import hashlib
import json
from pathlib import Path
import struct
import subprocess
import sys
import tempfile
from time import perf_counter

import numpy as np

import metal, model
from pose_review import prepare
from studio import at, box, part, rod, V

root = Path(__file__).resolve().parents[3]
pv = [sys.executable, str(root/'tools/pv')]


def compare():
    # A raised, slanted load above a pale floor exposes normal direction, attachment and shadow.
    metal.width,metal.height = 1280,720
    eye = V((2,-4,2.8))
    delta = V((0,0,.6))-eye
    x,y,_ = delta.to_track_quat('-Z','Y').T
    camera = metal.lens(eye,delta.normalized(),x,y,delta.length,38,V((-.45,-.68,.9)).normalized(),
                        ('b2e3dd','2761a3','fff0ae'),80)
    def build(t):
        model.reset()
        box((0,0,-.04),(12,14,.08),'fff0ca')
        with part('load'),at((t,0,.6+t*.5),(0,t,0)):
            box((0,0,0),(.74,.52,.26),'84351f')
        with part('line'):
            rod((t,0,.6+t*.5), (t,0,1.65),.045,'0a6472',8)
        return list(model.batches())

    def delta_pose(t):
        c,s=np.cos(t),np.sin(t)
        arm=np.array(((c,0,s,t-.6*s),(0,1,0,0),(-s,0,c,.6+t*.5-.6*c),(0,0,0,1)))
        line=np.eye(4)
        line[0,3]=t
        line[2,2]=(1.05-t*.5)/1.05
        line[2,3]=1.65*(1-line[2,2])
        return dict(matrices=dict(load=arm,line=line),hidden=set())

    def rgb(raw):
        return np.frombuffer(raw,'u1').reshape(-1,720,1280,3)
    moves=[0,.35,.7,.5,.1,0.]
    samples = list(map(delta_pose,moves))
    samples[4]['hidden'] = {'load','line'}
    mesh,poses,_ = prepare(build(0), samples)
    frames=rgb(metal.draw([camera]*6,mesh,[],None,perf_counter(),poses))
    assert np.array_equal(frames[0],frames[-1])
    reduced = metal.draw([camera]*6,mesh,[],None,perf_counter(),poses,step=4)
    assert frames.reshape(6,180,4,320,4,3).mean(axis=(2,4)).astype('u1').tobytes() == reduced
    for index in (0,1,2,4):
        parts = [row for row in build(moves[index]) if row[0] not in samples[index]['hidden']]
        fresh = b''.join(model.metal_mesh(parts))
        actual=rgb(metal.draw([camera],fresh,[],None,perf_counter()))[0]
        d=abs(actual.astype(int)-frames[index])
        # A new rest build resets the wear coordinates. A small grit difference is expected.
        print('Rebuilt pose', index, 'mean error', round(d.mean(), 4))
        assert d.mean() < .5 and (d>32).mean() < .001, 'posed light or contact differs from a rebuild'


def watch():
    source=root/'ArtSource/Wasteland/studies'
    with tempfile.TemporaryDirectory(dir=root/'Logs') as temp:
        src=Path(temp)/'rig.py'
        text=f'import sys\nsys.path.insert(0,{str(source)!r})\n'+(source/'counterweight.py').read_text()
        src.write_text(text)
        with subprocess.Popen([*pv,str(src),'--poses','lift','--variant','1','--views','3',
                               '--watch','35'],stdout=subprocess.PIPE,text=True) as run:
            folder=Path(run.stdout.readline().strip())
            assert folder.parent==root/'Logs/wld/r2'
            def peek():
                path=Path(subprocess.check_output([*pv,str(folder),'--peek'],text=True,timeout=8).strip())
                data=json.loads((folder/'status.json').read_text())
                assert struct.unpack('>II',path.read_bytes()[16:24])==(960,360)
                assert len(data['poses'])==6 and data['poses'][-1]['time'] < 2.
                proof=f"GPU geometry uploads=1 bytes={data['geometryBytes']} matrices={data['matrixBytes']} frames=6"
                assert proof in (folder/'preview.log').read_text() and not (folder/'motion.mp4').exists()
                return hashlib.sha256(path.read_bytes()).digest()
            try:
                original=peek()
                src.write_text(text+'\nDESIGN["drop"]=8.\n')
                assert original!=peek()
                src.write_text('broken!')
                bad=subprocess.run([*pv,str(folder),'--peek'],capture_output=True,text=True,timeout=8)
                assert bad.returncode and 'SyntaxError' in bad.stderr and not (folder/'peek.png').exists()
                src.write_text(text)
                assert original==peek()
            finally:
                (folder/'stop').touch()
                assert run.wait(8)==0


if __name__=='__main__':
    compare()
    watch()
    print('Motion pose parity, shadows, closure, six poses from one upload and recovery passed')
