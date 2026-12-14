"""Export the eight complete shop studies without the posing visitor or studio sets.

Run under guard from the checkout with python3 -B ArtSource/Wasteland/studies/market_walk.py.
Coordinates and scale remain in the original study frames. Placement belongs to Unity.
"""
from contextlib import nullcontext
from pathlib import Path
import sys
from unittest.mock import patch

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'ArtSource/Wasteland/r2'))
from studio import *  # Shared recipes expect these shapes in __main__.
import model, transfer
import merchant, inverted, tenant, appraiser, molter


def shops():
    # The preview intentionally marks the island and market as scenery. Include
    # both here, leaving out only the distant hills and the studio ground plane.
    with part('inverted'):
        inverted.pediment()
        inverted.market()
        # Bake the six lens pivots into the same static placement mesh.
        with patch.object(inverted, 'part', nullcontext):
            inverted.face(0)
    with part('tenant'):
        tenant.arcade()
        tenant.outside(staged=False)
        tenant.tenant()
        tenant.market()
    with part('appraiser'):
        appraiser.build()
    with part('molter'):
        molter.museum(staged=False)
        molter.molter()
        molter.counter()
    for name, draw in [('underbite', merchant.salvage), ('snip', merchant.distillery),
                       ('tassel', merchant.shipwreck), ('doubletake', merchant.roadtrain)]:
        with part(name):
            draw()


if __name__ == '__main__':
    model.reset()
    with patch.object(merchant, 'customer', lambda *args, **kwargs: None):
        shops()
    if len(model.nodes) != 8 or any(parent for parent, _, _ in model.nodes.values()):
        raise ValueError('Each complete shop must be a single root.')
    data = transfer.encode(model.batches(stock=True, rolled=False))
    dest = ROOT / 'Logs/market039/Market.dwmodel'
    transfer.save(dest, data)
    print(dest, len(data), 'bytes')
