"""A shelf and rooted growth for the disposable crossing. Stamps are 0.5 m stone."""
from hashlib import blake2b
from math import sin, pi
from random import Random

import numpy as np
from habitat import scatter, spine
from strata import erosion, grounded
from studio import V, at, beam, box, part
from works_site import resolve, stamp, support, xyz


def stream(seed,key):
    return int.from_bytes(blake2b(f'{seed}/{key}'.encode(),digest_size=8).digest(),'little')


def geology(seed):
    """Stamp whole columns, then bore the opening. Leave space for both lanes and the suit."""
    boxes = []
    for key,x0,x1,z0,z1,top in [('shelf',-25,-13,-9,10,14),('spire',-22,-9,17,32,19)]:
        phase = Random(stream(seed,key)).uniform(0,2*pi)
        x,z,y = np.ogrid[x0:x1,z0:z1,0:top+3]
        t = y/top
        u = (x+.5-(x1+x0)/2)/((x1-x0)/2)
        v = (z+.5-(z1+z0)/2)/((z1-z0)/2)
        # Vary ledge width by bed. Dense cores keep the bridge of rock standing.
        q = np.maximum(abs(u+.21*t),abs(v-.17*np.sin(5*t)))
        relief = erosion(x*.5,z*.5,y*.5,phase)
        rock = np.maximum(q+.34*t-1,t-1) < .24*relief+.098*np.cos(y*1.72+phase)
        if key=='shelf':
            rock |= (abs(x+19)<3)&(abs(z)<=5)&(y<9)
            opening = ((z>=-4)&(z<4)&(y<6)) | ((z>=-3)&(z<3)&(y==6))
            rock &= ~opening
        solid = grounded(rock)
        if key=='shelf':
            solid |= opening # Back-fill the bore for the ordered cut below.
        changes = np.diff(np.pad(solid,((0,0),(0,0),(1,1))).astype(int),axis=2)
        for (i,j,y0),(_,_,y1) in zip(np.argwhere(changes==1),np.argwhere(changes==-1)):
            boxes.append(stamp(key,(x0+int(i),int(y0),z0+int(j)),(1,int(y1-y0),1),0,'stone'))
    # Keep full-height piers at both ends of the cut. Trim the ceiling in steps.
    boxes.append(stamp('tunnel',(-25,0,-4),(12,6,8),-1,'stone'))
    boxes.append(stamp('tunnel',(-25,6,-3),(12,1,6),-1,'stone'))
    return boxes


def decorate(site,density):
    if not 0 <= density <= 40:
        raise ValueError('plants must be in [0,40]')
    seed = site['seed']
    boxes = geology(seed)
    for p,rng in scatter(stream(seed,'scree'),76,(-12.5,-4.5,2.5,15),lambda x,y:0):
        x,z = int(np.floor(p.x*2)),int(p.y*2)
        if (-13<=x<=-9 and 8<=z<=14) or (-25<=x<-13 and z<10) or (-22<=x<-9 and 17<=z<32):
            continue
        boxes.append(stamp('scree',(x,0,z),(1,rng.choice((1,1,2)),1),0,'stone'))
    # Guarantee a near root beside the ridge for material and support checks.
    hero = (-12,0,11)
    boxes.append(stamp('roost',hero,(1,1,1),0,'stone'))
    site['boxes'].extend(boxes)
    # Select top surfaces by stable name so the first roots survive density changes.
    cells = resolve(boxes)['stone']
    candidates = sorted((x,y,z) for x,y,z in cells if (x,y+1,z) not in cells and (x,y+2,z) not in cells)
    Random(stream(seed,'roots')).shuffle(candidates)
    candidates.remove(hero)
    candidates.insert(0,hero)
    for i,p in enumerate(candidates[:density]):
        site['details'].append(support(f'stem_{i}',p,bank='stone'))


def fans(site,banks):
    for item in site['details']:
        if not item['node'].startswith('stem_'):
            continue
        cell = tuple(item['anchors'][0]['cell'])
        if cell not in banks['stone']:
            continue
        x,y,z = cell
        root = xyz((x+.5)*.5,(y+1)*.5,(z+.5)*.5)
        rng = Random(stream(site['seed'],item['node']))
        with at(root,(0,0,rng.random()*pi),rng.uniform(.68,1.36)), part(item['node']):
            for n in range(3):
                with at(rot=(0,0,2*pi*n/3), scale=.94-.21*n):
                    knots = spine(lambda t:(.16*t*t+.009*sin(4*t),-.19*t,1.03*t),
                                  lambda t:.052-.034*t,'194455',7)
                    for j,(t,p) in enumerate(knots[1:]):
                        side = (-1)**j
                        width = sin(t*2.82)*.216
                        a = p+V((side*width,-.054,.091))
                        b = a+V((side*width*.44,-.052,.137))
                        beam(p,a,.091,'19766c',.037,.003)
                        beam(a,b,.081,'55bd9a',.025,.003)
                        beam(p,b,.015,'ffcb83')
                        box(a,(.029,.055,.038),'be9e5f',.003)
                    box(p,(.084,.093,.124),'de442a',.012)
                    box(p+V((0,0,.068)),(.058,.07,.024),'+ffc257',.004)
            for i in range(9):
                w = rng.uniform(.035,.11)
                box((rng.uniform(-.13,.13),rng.uniform(-.13,.13),w*.2),
                    (w,w*.74,w*.46),rng.choice(('bc7640','574843','e3b686')),.003)
