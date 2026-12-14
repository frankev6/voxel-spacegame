"""The original Diver. Four-face pack, takeoff and the common comparison saddle."""
from studio import at, box
from math import sin, cos
from random import Random
from pilots import controls, stage, stroke
import crew

VIEWS=[((0,-6.59,2.005),(-.02,0,1.043),53.)]
SUN=(-.61,-.64,.78)
SKY=('ffc99e','287ac9','ffe2b7')
FOG=21


def flare(x):
    rng=Random(481 if x>0 else 318)
    for j in range(10):
        a=j*.62832
        u,v=cos(a),sin(a)
        f=rng.uniform(.85,1.14)
        stroke([(x+.043*u,.043*v,-.36,.045),
                (x+.061*u,.052*v,-.524,.046),
                (x+.072*u,.069*v,-.641*f,.054),
                (x+.122*u,.084*v,-.862*f,.039),
                (x+.171*u,.165*v,-1.039*f,.003)],
               '+4abcff',n=9,samples=3,
               bands=[(.76,'+43eeff'),(1.56,'+fff9ac'),(2.29,'+ff8c26'),(2.95,'+ff5221')])
        for i in range(4):
            box((x+rng.uniform(-.187,.187),rng.uniform(-.13,.13),rng.uniform(-1.183,-.846)),
                (.009,.009,rng.uniform(.028,.062)),'+ffad43',0,(u*.425,v*.43,a))


def build(variant=0):
    stage(0)
    # The stock stance from the playable character, with a swath of dust blown off the lip.
    with at((-.932,-.093,.238),(.194,-.08,-.633)):
        crew.suit(burn=True,plume=flare)
    with at((1.136,.234,0),(0,0,-2.143)):
        controls()
        with at((0,-.028,-.337)):
            crew.suit(seated=True)
    rng=Random(769)
    for j in range(131):
        t=j/131
        a=4.17+rng.uniform(-1,1)
        z=rng.uniform(.012,.22)*(1-t)
        x=-.535+t*sin(a)*1.19
        y=.238+t*cos(a)*.846
        w=rng.uniform(.008,.039)
        box((x,y,z),(w,w*.829,w*.928),rng.choice(('ad825d','d98746','e3b686')),0,(j,x,y))
