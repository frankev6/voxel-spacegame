#!/usr/bin/env python3
"""Rebuild the self-contained local drive. Requires the repo fonts and Blender."""
import argparse
import base64
import gzip
import os
from pathlib import Path
import subprocess

here=Path(__file__).resolve().parent
root=here.parents[1]
logs=root/'Logs/drywake'
output=root/'Builds/Drywake/index.html'
fonts=root/'Assets/Game/UI/Theme/Fonts'
blender=os.environ.get('BLENDER','/Applications/Blender.app/Contents/MacOS/Blender')
source=['reach','rock','grid','drive','shaders','renderer','sound','play']

def encode(data):
    return base64.b64encode(data).decode('ascii')

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--reuse-art',action='store_true',help='Use the previous Blender export for JS/CSS iteration')
    args=parser.parse_args()
    logs.mkdir(parents=True,exist_ok=True)
    output.parent.mkdir(parents=True,exist_ok=True)
    if not args.reuse_art:
        with (logs/'art.log').open('w') as log:
            subprocess.run([blender,'-b','--factory-startup','--python-exit-code','1','--python',
                str(here/'geometry.py'),'--',str(logs/'art.bin')],stdout=log,stderr=subprocess.STDOUT,check=True,timeout=150)
    page=(here/'shell.html').read_text()
    for tag,family,name in [('INTER','Inter','Inter-SemiBold'),('JET','JetBrainsMono','JetBrainsMono-Regular')]:
        font=(fonts/family/('FNT_'+name+'.ttf')).read_bytes()
        if len(font)<20000:
            raise ValueError('Missing Git LFS font '+name)
        page=page.replace('@'+tag+'@',encode(font))
        page+='\n<!--\n'+(fonts/family/'OFL.txt').read_text()+'\n-->'
    page=page.replace('@SOURCE@','\n'.join((here/(file+'.js')).read_text() for file in source))
    page=page.replace('@ART@',(logs/'art.json').read_text())
    page=page.replace('@MESHES@',encode(gzip.compress((logs/'art.bin').read_bytes(),6,mtime=0)))
    temp=output.with_suffix('.tmp')
    temp.write_text(page)
    temp.replace(output)
    print(output,output.stat().st_size,'bytes')

if __name__=='__main__': main()
