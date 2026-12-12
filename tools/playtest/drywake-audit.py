#!/usr/bin/env python3
"""Compare imported assets to the pre-cut tree. Run in the Drywake checkout after a successful build."""
import pathlib
import re
import subprocess
import sys

base = sys.argv[1] if len(sys.argv)>1 else 'a68885ec'
def git(*args):
    return subprocess.check_output(['git',*args], text=True).splitlines()

def inventory(label,paths):
    print(label,len(paths),'files,',sum(p.endswith('.cs') for p in paths),'C# sources,',
          sum(p.endswith('.asmdef') for p in paths),'assemblies')

inventory(base,git('ls-tree','-r','--name-only',base,'--','Assets'))
inventory('current',git('ls-files','Assets'))
retired={}
for line in git('grep','-E','^guid: ',base,'--','Assets/**/*.meta'):
    _,path,guid=line.split(':',2)
    retired[guid.split()[-1]]=path
for p in pathlib.Path('Assets').rglob('*.meta'):
    m=re.search(r'^guid: (\w+)',p.read_text(),re.M)
    if m:retired.pop(m[1],None)
errors=[]
for folder in ('Assets','ProjectSettings'):
    for p in pathlib.Path(folder).rglob('*'):
        if p.suffix not in ('.asset','.mat','.unity','.tss','.uss','.uxml','.prefab','.meta','.controller','.inputactions'):continue
        for guid in set(re.findall(r'guid[:=] ?([a-fA-F0-9]{32})',p.read_text(errors='ignore'))):
            if guid in retired:errors.append(f'{p} references removed {retired[guid]}')
packed = pathlib.Path('Logs/wld/packed-assets.txt').read_text().splitlines()
for asset in sorted(set(packed)):
    if not asset.startswith('Assets/'):continue
    if asset.endswith('.unity') and asset!='Assets/Game/Scenes/Drywake.unity': errors.append(asset)
    if asset.startswith(('Assets/Game/Content/', 'Assets/Game/Art/', 'Assets/Game/Audio/')) or 'GameRoot.prefab' in asset:errors.append(asset)
for asset in ('Assets/Game/Scenes/Drywake.unity','Assets/Game/App/Drywake/Art.bytes'):
    if asset not in packed:errors.append('Not packed '+asset)
print('Checked',len(retired),'removed GUIDs and',len(set(packed)),'packed paths')
if errors:sys.exit('\n'.join(errors))
