"""Run one bounded CPU render per shot. Call with --draft for smaller previews."""
import os
from pathlib import Path
import subprocess
import sys

root=Path(__file__).resolve().parents[2]
logs=root/'Logs/wld'
logs.mkdir(exist_ok=True,parents=True)
blender=os.getenv('BLENDER','/Applications/Blender.app/Contents/MacOS/Blender')
for plate in sys.argv[1:]:
    if plate.startswith('--'):
        continue
    with (logs/(plate+'.log')).open('w') as log:
        cmd=[blender,'--background','--factory-startup','--python-exit-code','1',
             '--python',str(Path(__file__).with_name('render.py')),'--',plate]
        if '--draft' in sys.argv:
            cmd.append('--draft')
        subprocess.run(cmd,check=True,stdout=log,stderr=subprocess.STDOUT,timeout=240)
    print(plate, flush=True)
