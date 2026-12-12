#!/bin/zsh
# g.sh <cmd> [--args]  Run a Unity CLI command against the open Editor and print just the result.
. "$(dirname "$0")/_env.sh"
c=$1; shift
unity command "$c" "$@" --timeout 60 --format json 2>&1 | python3 -c "
import json,sys
raw=sys.stdin.read()
try: d=json.loads(raw)
except Exception: print(raw[:4000]); sys.exit()
if not d.get('success'): print('ERR', json.dumps(d.get('errors'))[:2000]); sys.exit(1)
r=d['data']['result']
print(r if isinstance(r,str) else json.dumps(r, indent=1)[:8000])"
