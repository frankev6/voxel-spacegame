"""Build one trusted study in a fresh process, including edits to imported helpers."""
import ast
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT/'ArtSource/Wasteland'
STUDIES = ART/'studies'
sys.path[:0] = [str(ART/'r2'), str(STUDIES)]
from run import recipe
from market_walk import MERCHANTS


def sources(name):
    """Inputs for the watch. The older stalls all live in merchant.py."""
    if name in MERCHANTS:
        yield STUDIES/'market_walk.py'
        name = name if name in MERCHANTS[:4] else 'merchant'
    source = recipe(name).resolve()
    pending, seen = [source], set()
    while pending:
        path = pending.pop()
        if path in seen:
            continue
        seen.add(path)
        yield path
        # Follow local recipe helpers such as pilots.py without executing them.
        for node in ast.parse(path.read_bytes(), filename=str(path)).body:
            names = ([item.name for item in node.names] if isinstance(node, ast.Import) else
                     [node.module] if isinstance(node, ast.ImportFrom) and node.module else [])
            for module in names:
                for parent in (source.parent, STUDIES):
                    helper = parent/(module+'.py')
                    if helper.is_file():
                        pending.append(helper)
                        break


def export(name, dest):
    """Both routes use the DWM1 writer's atomic replacement on success."""
    if name in MERCHANTS:
        args = [STUDIES/'market_walk.py', name, dest]
    else:
        args = [ROOT/'tools/pv', recipe(name).resolve(), '--unity', dest]
    result = subprocess.run([sys.executable, '-B', *args], capture_output=True, text=True, timeout=180)
    if result.returncode:
        raise ValueError(f'{name} export failed: {result.stderr.strip() or result.stdout.strip()}')
