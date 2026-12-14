"""Lift the right exhaust in metres. Try tools/try outlets lift=.18 --scene outlets."""
from math import pi

from studio import at, box, jet, part, socket

DESIGN = {'lift': .18}
VIEWS = [((2.5,4,1.6),(0,0,0),45)]


def build(variant):
    lift = DESIGN['lift']
    if not -.2 <= lift <= .4:
        raise ValueError('lift outside fixture clearance [-.2,.4] m')
    for sign, name in [(-1,'L'),(1,'R')]:
        with at((sign*.75,0,0)), part('jet_'+name):
            with at((0,0,lift if sign>0 else 0)):
                jet(active=False)
                socket('exhaust_'+name,(0,.375,0))
    with at((0,0,.74)), part('pack'):
        box((0,.262,.901),(.745,.14,.25),'435262',.018)
        for sign, name in [(-1,'L'),(1,'R')]:
            with at((sign*.25,.334,.823),(-pi/2,0,0)):
                socket('pack_'+name)
