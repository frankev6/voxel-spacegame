"""Time six independent Bobbin saves on an isolated archive of 5fbdb4c9. See PREVIZ.md."""
import hashlib
import json
from pathlib import Path
import statistics
import subprocess
import sys
import tempfile
from time import perf_counter, sleep


def compare(stock):
    study = stock/'ArtSource/Wasteland/studies/bobbin.py'
    original = study.read_text()
    assert "'span': .52" in original and '                rim()' in original
    with tempfile.NamedTemporaryFile(dir=study.parent, prefix="manual_pose", suffix=".py", delete=False) as file:
        src = Path(file.name)
        file.write(original.encode())
    start = perf_counter()
    with subprocess.Popen([sys.executable, str(stock/'tools/pv'), str(src), '--watch', '45',
                           '--variant', '3', '--views', '1'], stdout=subprocess.PIPE, text=True) as run:
        folder = Path(run.stdout.readline().strip())
        assert folder.parent == stock/'Logs/wld/r2'
        print(folder, flush=True)
        status = folder/'status.json'

        def check():
            digest = hashlib.sha256(src.read_bytes()).hexdigest()
            while perf_counter()-start < 15 and run.poll() is None:
                data = json.loads(status.read_bytes()) if status.exists() else {}
                if data.get('hash') == digest and data.get('error') != 'Rendering':
                    assert data.get('renderer') == 'Metal' and (folder/data['image']).exists(), data
                    return perf_counter()-start
                sleep(.001)
            raise TimeoutError(folder/'preview.log')

        try:
            print('Launch to stock view', round(check(),4))
            times, frames = [], set()
            for angle in (0, 7, 15, 22, 11, 3):
                code = original.replace("'span': .52", "'span': .64").replace(
                    '                rim()', f'                with at(rot=(0,{angle}*pi/180,0)):\n                    rim()')
                start = perf_counter()
                src.write_text(code)
                times.append(round(check(),4))
                frame = (folder/'fast-1.png').read_bytes()
                frames.add(hashlib.sha256(frame).digest())
                (folder/f'{angle}.png').write_bytes(frame)
                print(angle, times[-1], flush=True)
            assert len(frames) == 6
            print('Save to ready, median / total seconds', statistics.median(times), round(sum(times),4))
        finally:
            (folder/'stop').touch()
            assert run.wait(8) == 0


if __name__ == '__main__':
    compare(Path(sys.argv[1]).resolve())
