"""Export walkable shop studies without the posing visitor or studio sets.

Run under guard from the checkout with python3 -B ArtSource/Wasteland/studies/market_walk.py.
With no arguments, rebuild the packed market. Pass a shop name and output path
to rebuild only one stall for a live trial.
"""
from contextlib import nullcontext
from pathlib import Path
import sys
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[3]
MERCHANTS = ('inverted', 'tenant', 'appraiser', 'molter', 'underbite', 'snip', 'tassel', 'doubletake')


def shop(name):
    # Load only the chosen recipe so an unfinished edit elsewhere cannot break it.
    if name == 'inverted':
        import inverted
        # Keep the island and market but leave out the distant hills and studio floor.
        inverted.pediment()
        inverted.market()
        # Bake the six lens pivots into the same static placement mesh.
        with patch.object(inverted, 'part', nullcontext):
            inverted.face(0)
    elif name == 'tenant':
        import tenant
        tenant.arcade()
        tenant.outside(staged=False)
        tenant.tenant()
        tenant.market()
    elif name == 'appraiser':
        import appraiser
        appraiser.build()
    elif name == 'molter':
        import molter
        from molter_light import Tideglass
        molter.museum(staged=False)
        molter.molter(Tideglass())
        molter.counter()
    else:
        import merchant
        draw = dict(underbite=merchant.salvage, snip=merchant.distillery,
                    tassel=merchant.shipwreck, doubletake=merchant.roadtrain)
        draw[name]()


if __name__ == '__main__':
    names, dest = MERCHANTS, ROOT / 'Logs/market039/Market.dwmodel'
    if len(sys.argv) > 1:
        if len(sys.argv) != 3 or sys.argv[1] not in MERCHANTS:
            raise SystemExit('Expected a shop name and output path.')
        names, dest = (sys.argv[1],), Path(sys.argv[2])
    import numpy
    # Same-size pigment edits within a second must bypass stale study .pyc files.
    sys.dont_write_bytecode = True
    sys.pycache_prefix = str(dest.resolve().parent/'bytecode')
    sys.path.insert(0, str(ROOT / 'ArtSource/Wasteland/r2'))
    from studio import *  # Shared recipes expect these shapes in __main__.
    import merchant, model, transfer

    model.reset()
    with patch.object(merchant, 'customer', lambda *args, **kwargs: None):
        for name in names:
            with part(name):
                shop(name)
    if tuple(key for key,(parent,_,_) in model.nodes.items() if not parent) != names:
        raise ValueError('Each complete shop must be a single root.')
    data = transfer.encode(model.batches(stock=True, rolled=False))
    transfer.save(dest, data)
    print(dest, len(data), 'bytes')
