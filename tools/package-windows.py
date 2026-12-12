#!/usr/bin/env python3
"""Verify and archive the Windows x64 Mono player built by Game > Drywake."""
import argparse
import hashlib
import json
from pathlib import Path
import struct
from zipfile import ZipFile, ZIP_DEFLATED

repo = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--project', type=Path, default=repo, help='Checkout that built the player')
parser.add_argument('--output', type=Path, default=repo / 'Builds/Unity/Drywake-Windows-x64.zip')
args = parser.parse_args()
root = args.project.resolve()
build = root / 'Builds/Unity/Windows'
data = build / 'Drywake_Data'
out = args.output.resolve()
if build in out.parents or out.exists():
    parser.error('Choose a fresh ZIP path outside the player folder.')


def check_x64(path):
    with path.open('rb') as stream:
        header = stream.read(64)
        if len(header) == 64 and header[:2] == b'MZ':
            stream.seek(struct.unpack_from('<I', header, 60)[0])
            if stream.read(6) == b'PE\0\0\x64\x86':
                return
    parser.error(f'Expected an x64 Windows binary at {path}')


for binary in ('Drywake.exe', 'UnityPlayer.dll', 'D3D12/D3D12Core.dll', 'dstorage.dll', 'dstoragecore.dll',
               'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll',
               'Drywake_Data/Plugins/x86_64/lib_burst_generated.dll'):
    check_x64(build / binary)
for name in ('level0', 'globalgamemanagers', 'Managed/Game.App.dll', 'Managed/Game.Voxel.dll'):
    if not (data / name).is_file() or not (data / name).stat().st_size:
        parser.error(f'Missing player data at {name}')
if b'Assets/Game/Scenes/Drywake.unity' not in (data / 'globalgamemanagers').read_bytes():
    parser.error('The Drywake scene is absent from player settings.')
assemblies = json.loads((data / 'ScriptingAssemblies.json').read_text(encoding='utf-8-sig'))['names']
for name in assemblies:
    if not (data / 'Managed' / name).is_file():
        parser.error(f'Missing managed assembly {name}')
art = (root / 'Assets/Game/App/Drywake/Art.bytes').read_bytes()
if not art.startswith(b'DW02') or art not in (data / 'sharedassets0.assets').read_bytes():
    parser.error('The player does not contain this checkout’s complete Drywake model library.')

files = {}
for path in build.rglob('*'):
    rel = path.relative_to(build)
    if path.is_symlink():
        parser.error(f'Unexpected symlink {rel}')
    if not path.is_file() or path.suffix.lower() in ('.pdb', '.mdb') or path.name == '.DS_Store':
        continue
    if any('DoNotShip' in part or 'DontShip' in part for part in rel.parts):
        continue
    files[rel.as_posix()] = path
for family in ('inter', 'jetbrains-mono', 'michroma'):
    path = repo / 'docs/design/licenses' / (family + '-ofl-1.1.txt')
    if not path.is_file():
        parser.error(f'Missing licence for {family}')
    files['Licenses/' + path.name] = path
for path in (root / 'Library/PackageCache').glob('*/*.md'):
    if path.stem.lower().replace(' ', '') == 'thirdpartynotices':
        files['Licenses/' + path.parent.name + '.txt'] = path
files['Start here.txt'] = repo / 'docs/WINDOWS.md'
out.parent.mkdir(parents=True, exist_ok=True)
with ZipFile(out, 'x', ZIP_DEFLATED) as archive:
    for name, src in sorted(files.items()):
        archive.write(src, 'Drywake/' + name)
with ZipFile(out) as archive:
    corrupt = archive.testzip()
    if corrupt:
        parser.error(f'ZIP check failed at {corrupt}')
print(f'{out} ({len(files)} files) SHA-256 {hashlib.sha256(out.read_bytes()).hexdigest()}')
