"""Background Mac smoke test. Use Python, NumPy and Metal."""
import hashlib
from pathlib import Path
import struct
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parents[3]
pv = [sys.executable, str(root/'tools/pv')]


def size(image):
    return struct.unpack('>II', image.read_bytes()[16:24])


def check():
    (root/'Logs').mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=root/'Logs') as temp:
        src = Path(temp)/'revision.py'
        helper = src.with_name('palette_test.py')
        helper.write_text("plate='ff4019'")
        code = """from studio import box, part
from palette_test import plate
VIEWS = [((1,-3,1),(0,0,0),44),((-2,-2,2),(0,0,0),38)]
DESIGN = dict(width=.5)
def build(variant):
    with part('body'):
        box((0,0,0), (DESIGN['width'],.4,.8), plate, .013)
"""
        src.write_text(code)
        asset = src.with_suffix('.dwmodel')
        with subprocess.Popen([*pv,str(src),'--watch','30','--unity',str(asset)], stdout=subprocess.PIPE, text=True) as worker:
            folder = Path(worker.stdout.readline().strip())
            assert folder.parent == root/'Logs/wld/r2'
            def peek(ok=True):
                result = subprocess.run([*pv,str(folder),'--peek'], text=True, capture_output=True, timeout=6)
                if not ok:
                    assert result.returncode and not result.stdout
                    return result.stderr
                assert result.returncode == 0, result.stderr
                assert size(Path(result.stdout.strip())) == (640,360)
                full = folder/'fast-1.png'
                assert size(full) == (1280,720)
                return hashlib.sha256(full.read_bytes()).digest()
            try:
                original = peek()
                first = asset.read_bytes()
                assert first.startswith(b'DWM1')
                src.write_text(code.replace('=.5','=1.1'))
                assert original != peek()
                changed = asset.read_bytes()
                assert first != changed
                src.write_text('incomplete edit!')
                assert 'SyntaxError' in peek(False) and not (folder/'peek.png').exists()
                assert asset.read_bytes() == changed
                src.write_text(code)
                assert original == peek() and asset.read_bytes() == first
                helper.write_text("plate='55ccee'")
                assert 'helper changed' in peek(False)
            finally:
                (folder/'stop').touch()
                worker.wait(8)
            assert worker.returncode == 0
        output = subprocess.check_output([*pv,str(src),'width=.3,.5,.3','--views','1','2'],text=True)
        path = Path(output.split('s ',1)[-1].strip())
        assert size(path) == (960,360)
        for view in ('fast-1.png','fast-2.png'):
            a,b,c = [(path.parent/letter/view).read_bytes() for letter in 'ABC']
            assert a == c and a != b
        # The helper changed, even if both writes shared a timestamp.
        subprocess.run([*pv,str(src),'--unity',str(asset)],check=True,timeout=10)
        assert asset.read_bytes() != first
        stamp = asset.stat().st_mtime_ns
        subprocess.run([*pv,str(src),'--unity',str(asset)],check=True,timeout=10)
        assert asset.stat().st_mtime_ns == stamp
        # Changing a dependency invalidates a one-shot preview as well.
        helper.write_text("plate='1166aa'")
        folder = path.parent
        assert 'helper changed' in peek(False)
        # The first failed save already imported the palette. A subsequent
        # edit must not export the cached palette with the new source hash.
        src.write_text(code+"\nraise ValueError('broken first save')")
        with subprocess.Popen([*pv,str(src),'--watch','20','--unity',str(asset)],
                              stdout=subprocess.PIPE,stderr=subprocess.PIPE,text=True) as worker:
            folder = Path(worker.stdout.readline().strip())
            try:
                assert 'broken first save' in peek(False)
                helper.write_text("plate='92a245'")
                src.write_text(code)
                assert 'helper changed' in peek(False)
                assert asset.stat().st_mtime_ns == stamp
            finally:
                (folder/'stop').touch()
                worker.wait(8)
            assert worker.returncode and 'No drafts produced' in worker.stderr.read()
        print('720p, Unity transfer, unchanged output, warm revision, error recovery, dependency freshness, shutdown and paired views passed.')


if __name__ == '__main__':
    check()
    from check_motion import compare, watch
    compare()
    watch()
