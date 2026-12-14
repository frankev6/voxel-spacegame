"""A second tread on Keel's existing hub. Staggered mud paddles are visual only."""
from math import pi
from studio import at, box, rubber, steel
from keel_wheel import CASE, SUN, VIEWS, FOG, corner_study

DESIGN = {'guard': 1, 'paddles': 20}


def tread():
    n = DESIGN['paddles']
    if not 8 <= n <= 32:
        raise ValueError('paddles needs 8 to 32')
    for i in range(n):
        with at(rot=(i*2*pi/n,0,0)):
            for side in (-1,1):
                with at((side*.118,0,.735), (0,0,.42*side)):
                    box((0,0,0),(.251,.069,.156),rubber,.012)
                    box((0,-.016,.071),(.234,.041,.024),steel,.006)


def build(variant):
    corner_study(variant, DESIGN['guard'], tread)
