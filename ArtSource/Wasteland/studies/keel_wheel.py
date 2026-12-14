"""Keel front right. Change guard by whole cells, leaving the mount in place."""
from math import pi

import garage_fleet as garage
from studio import at, box, fitting, part, scenery, socket, wheel

CASE = 'keel'
DESIGN = {'guard': 0}
VIEWS = [((4.67,-4.45,2.04),(1.11,-1.84,1.06),38),
         ((5.85,-1.75,.96),(1.25,-1.75,1.03),40),
         ((2.92,-3.34,.91),(1.16,-1.98,1.5),44)]
SUN = (.53,-.9,.85)
FOG = 32


def build(variant):
    corner_study(variant, DESIGN['guard'])


def corner_study(variant, lift, tread=None):
    import kits
    plan = garage.plans()[0]
    corner = [p for p in plan if p[1] >= 0 and p[2] < -3]

    def slot(profile, x, y):
        item, = [p for p in corner if p[:3] == [profile,x,y]]
        corner.remove(item)
        _,x,y,z,w,d,h,q,_ = item
        return at(((x+w/2)*.25,(y+d/2)*.25,(z+h/2)*.25), (0,0,q*pi/2))

    with slot(6,4,-10), part('tyre'):
        wheel()
        garage.wheel_trim()
        if tread:
            tread()
        socket('hub')
        fitting('keel_wheel', profile=6, mount='hub', axle=(1,0,0), travel=(0,0,1))
    with slot(2,4,-10), part('guard'):
        socket('guard_mount')
        with at((0,0,lift*.25)):
            plates = garage.keel_guard()
            fitting('keel_guard', profile=2, mount='guard_mount', boxes=plates)
            with at(rot=(0,0,-pi/2)):
                socket('lip')
                garage.guard_lip()
    with slot(9,3,-8), part('carrier'):
        garage.keel_joint()
    with scenery():
        if not variant:
            with slot(11,4,-7):
                garage.keel_truss()
            kits.assembly(0,corner,far=True)
        box((0,0,-.081),(25,25,.16),'574843')
