"""Pack the shared, procedural Blender library into the native player's TextAsset."""
from pathlib import Path
import json
import struct
import sys

source=Path(sys.argv[1])
target=Path(sys.argv[2])
library=json.loads(source.with_suffix('.json').read_text())
raw=source.read_bytes()
target.parent.mkdir(parents=True, exist_ok=True)
with target.open('wb') as out:
    out.write(b'DW02')
    out.write(struct.pack('<i',len(library['meshes'])))
    for key,(start,n,m) in library['meshes'].items():
        out.write(struct.pack('<B',len(key))+key.encode('ascii'))
        out.write(struct.pack('<ii',n,m))
        out.write(raw[start:start+16*n+4*m])
    out.write(struct.pack('<i',len(library['plans'])))
    for plan in library['plans']:
        out.write(struct.pack('<i',len(plan)))
        for part in plan:
            out.write(struct.pack('<9i',*part[:8],['coat','trim','mark'].index(part[8])))
print(target, target.stat().st_size)
