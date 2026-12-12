"""Eroded sandstone. Solid cell occupancy first, then exposed faces and minerals."""
from __main__ import *
import numpy as np

sandstone,heart,capstone,ironstone='9b6745','e3b686','ad825d','574843'


def mineral(t,shader,coord,base):
    # Material space is world anchored. Colour and relief cross cell boundaries.
    link=t.links.new
    def feed(v,socket):
        if isinstance(v,(float,int,tuple)):
            socket.default_value=v
        else:
            link(v,socket)
    def mathnode(op,*args):
        n=node(t,'Math')
        n.operation=op
        for i,a in enumerate(args):
            feed(a,n.inputs[i])
        return n.outputs[0]
    def vec(op,a,b):
        n=node(t,'VectorMath')
        n.operation=op
        feed(a,n.inputs[0])
        feed(b,n.inputs[1])
        return n.outputs[0]
    def noise(at,scale,detail=6):
        n=node(t,'TexNoise',Scale=scale,Detail=detail,Roughness=.68)
        link(at,n.inputs['Vector'])
        return n
    def blend(a,b,v):
        n=node(t,'MixRGB')
        for i,arg in enumerate([v,a,b]):
            feed(arg,n.inputs[i])
        return n.outputs[0]
    def shade(k,w=1):
        return (base[0]*k*w,base[1]*k,base[2]*k/w,1.)
    # Distort joint planes with pressure folds. A second, finer mineral layer
    # separates the ochre sand, pale veins, iron seams and fresh rock inside.
    fold=noise(coord,.23,4).outputs['Color']
    shear=vec('ADD',coord,vec('MULTIPLY',fold,(1.2,1.2,.85)))
    layers=vec('MULTIPLY',shear,(.49,.41,4.8))
    band=noise(layers,.91,7).outputs['Fac']
    iron=noise(shear,1.86,7).outputs['Fac']
    grit=noise(coord,27,5).outputs['Fac']
    grain=noise(coord,93,4).outputs['Fac']
    vein=noise(layers,5.5,4).outputs['Fac']
    wall=ramp(t,band,[(.244,shade(.161)),(.344,shade(.492)),(.39,shade(.213)),
                      (.43,shade(.894)),(.558,shade(1.173)),(.586,shade(.478)),
                      (.636,shade(1.41,.84)),(.712,shade(.781))])
    weathered=ramp(t,iron,[(.33,shade(.105)),(.446,shade(.373,1.12)),
                           (.505,shade(.86)),(.573,shade(1.37,.86)),(.662,shade(2.15,.79))])
    joints=node(t,'TexVoronoi')
    joints.feature='DISTANCE_TO_EDGE'
    joints.inputs['Scale'].default_value=1.04
    link(vec('ADD',vec('MULTIPLY',shear,(.65,.69,1.38)),vec('MULTIPLY',noise(coord,5,3).outputs['Color'],(.12,.14,.073))),joints.inputs['Vector'])
    fissure=ramp(t,joints.outputs['Distance'],[(0,(.042,)*3+(1,)),(.012,(.109,)*3+(1,)),
                                                 (.026,(.859,)*3+(1,)),(.058,(1,1,1,1))])
    rock=blend(wall,weathered,.435)
    pits=mathnode('ADD',mathnode('MULTIPLY',grit,.67),mathnode('MULTIPLY',grain,.33))
    granules=ramp(t,pits,[(.318,(.07,.064,.064,1)),(.478,(.686,.685,.651,1)),
                          (.586,(1.233,1.164,1.161,1)),(.678,(1.92,1.952,1.997,1))])
    bedding=ramp(t,vein,[(.346,(.49,)*3+(1,)),(.401,(.573,)*3+(1,)),(.536,(1.11,)*3+(1,)),(.673,(1.4,)*3+(1,))])
    colour=vec('MULTIPLY',vec('MULTIPLY',rock,granules),vec('MULTIPLY',fissure,bedding))
    link(colour,shader.inputs['Base Color'])
    normal=None
    for height,distance,strength in [(band,.138,.675),(fissure,.065,.69),(vein,.044,.514),(pits,.017,.597)]:
        b=node(t,'Bump',Distance=distance,Strength=strength)
        link(height,b.inputs['Height'])
        if normal is not None:
            link(normal,b.inputs['Normal'])
        normal=b.outputs['Normal']
    link(normal,shader.inputs['Normal'])
    shader.inputs['Roughness'].default_value=.86


def grounded(solid):
    # Clear detached fragments, starting at the lowest occupied shelf.
    filled=np.pad(solid,1)
    first=np.flatnonzero(filled.any(axis=(0,1)))[0]
    connected=np.zeros_like(filled)
    connected[:,:,first]=filled[:,:,first]
    active=np.flatnonzero(connected)
    flat=connected.ravel()
    filled=filled.ravel()
    offsets=np.array([1,connected.shape[2],connected.shape[2]*connected.shape[1]])
    for_iteration=np.concatenate((offsets,-offsets))
    while active.size:
        around=(active[:,None]+for_iteration).ravel()
        active=np.unique(around[filled[around] & ~flat[around]])
        flat[active]=True
    return connected[1:-1,1:-1,1:-1]


def surface(solid,pitch,corner,col=sandstone,removed=None):
    # With one halo of air a face exists iff an adjacent cell is empty.
    # Separate newly exposed material even when that face points into a tunnel.
    filled=np.pad(grounded(solid),1)
    cut=np.pad(removed,1) if removed is not None else None
    verts=[[],[]]
    for i in range(3):
        d=np.eye(3,dtype='int32')
        a,b,c=d[i],d[(i+1)%3],d[(i+2)%3]
        for sign in [-1,1]:
            points=np.argwhere(filled & ~np.roll(filled,-sign,axis=i))
            if not len(points):
                continue
            core=np.zeros(len(points),dtype=bool) if cut is None else cut[tuple((points+a*sign).T)]
            offsets=np.array([b*0,b,b+c,c]) if sign>0 else np.array([c*0,c,b+c,b])
            for k,mask in enumerate([~core,core]):
                if np.any(mask):
                    verts[k].append((points[mask]-1+(a if sign>0 else 0))[:,None,:]+offsets)
    for pieces,colour in zip(verts,[col,heart]):
        if not pieces:
            continue
        v=np.concatenate(pieces,axis=0).reshape(-1,3)
        shape=np.array(filled.shape)
        keys=(v[:,0]*shape[1]+v[:,1])*shape[2]+v[:,2]
        _,ids,faces=np.unique(keys,return_index=True,return_inverse=True)
        mesh((v[ids]*pitch+corner).tolist(),faces.reshape(-1,4).tolist(),colour)


def grid(radii,pitch):
    half=np.ceil(np.array(radii)/pitch).astype(int)
    xyz=np.ogrid[tuple(slice(-v,v) for v in half)]
    return [(v.astype(np.float32)+.5)*pitch for v in xyz],-half*pitch


def erosion(x,y,z,seed=0):
    # Laterally continuous strata, weathered joints, loose scree and small chips.
    z0=z+.39*np.sin(x*.24+y*.19)+.13*np.sin(x*.693-y*.61)
    a=np.sin(1.7*z0+seed)+.47*np.sin(z0*5.2+seed)+.379*np.sin(z0*8.37)
    joints=np.abs(np.sin(x*1.41+.35*y+.14*z0+seed)*np.cos(y*1.05-x*.43))
    pitting=np.sin(x*4.3+y*.78)*np.cos(z*5.5+x*3.14)+np.sin(y*6+z*4.2)*np.sin(x*2.2+z)
    wind=np.sin(x*.861+y*.49+z*.332)*np.cos(z*.813-y*.677)
    return .36*a+.34*wind+.159*pitting-.48*np.maximum(0,1-joints*4)


def spanrock(x,y,z,width,height,depth,angle=0,cut=False):
    # A vaulted opening cut all the way through a tilted sedimentary bed.
    pitch=.25 if width<=25 else .375
    (u,v,w),corner=grid([width*1.14,depth*1.37,height*1.07],pitch)
    h=w+.385*height
    s=u/width
    weather=erosion(u,v,w)
    roof=height*(1.087+.092*np.cos(8*s+.53)+.038*np.sin(23*s)+.056*np.cos(v))
    lateral=np.abs(s)-.899+.207*h/height-.069*np.sin(h*.368+v*.25)
    front=np.abs(v+.681*np.sin(u*.48)+.69*np.sin(.86*w))-.68*depth
    outer=np.maximum(np.maximum(lateral*width,front),h-roof)
    crown=(h/(.873*height))**2+(np.abs(s+.043*np.sin(h*.47))/.483)**2
    floor=(np.abs(s+.043*np.sin(h*.47))-.483)*width
    bore=np.where(h<0,floor,(crown-1)*height*.394)
    solid=(np.maximum(outer,-bore)<weather)
    with at((x,y,z),(0,0,angle)):
        surface(solid,pitch,corner+(0,0,.385*height))


def butte(x,y,z,w,h,d=None,col=None):
    d=d or .76*w
    pitch=max(.3125,w/33,d/36,h/75)
    (u,v,b),corner=grid([.873*w,.89*d,.593*h],pitch)
    t=b/h+.5
    phase=.154*x-.19*y
    a=np.abs((u+.062*w*np.sin(5*t+phase))/w)
    r=np.abs((v+.046*d*np.cos(6*t+phase))/d)
    radial=(a**4+r**4)**.25
    rim=.554-.179*t+.031*np.sin(27*t+phase)
    weather=erosion(u,v,b,phase)
    top=b-(.467+.037*np.sin(u*.57+phase)+.047*np.cos(v*.433))*h
    solid=np.maximum((radial-rim)*min(w,d),top)<weather*max(1.,pitch*1.53)
    with at((x,y,z+h*.5)):
        surface(solid,pitch,corner,col or (sandstone if math.sin(phase)<.25 else capstone))


def tunnel():
    pitch=.375
    (x,y,z),corner=grid([15,24,10.5],pitch)
    h=z+5
    basalt=erosion(x,y,h,7)
    r=np.abs(x+.47*np.sin(.34*y))-.071*np.cos(.53*y)
    profile=(r/8.891)**4+(np.maximum(0,h-4.49)/6.214)**3
    # Avoid rectangular roof beams of raw stone. Vary the width of the adit
    # independently of the roof and bury the ribs in the walls.
    opening=profile*4.91-4.91
    solid=(opening+basalt>.089)&(np.abs(y)<21.5+basalt+.654*np.sin(x))
    with at((0,20,5)):
        surface(solid,pitch,corner,ironstone)


def breach(stage):
    # Carve a 4.5 m passage in two passes through 7 m of friable sandstone.
    from crew import suit
    from desert import drift, arch
    from sites import flats
    from kits import keel
    setup((3.517,-12.93,2.847),(-.425,.23,2.154),lens=32,look='oxide',mist=97,roll=-1)
    pitch=.5
    (x,y,z),corner=grid([14,6.5,9],pitch)
    h=z+4
    front=-3.34+erosion(x,y,z,.712)+.32*np.cos(.68*x+.17*z)+.22*np.sin(1.219*z)
    wall=(y>=front)&(y<3.43+erosion(x,y,z,21.18))&(h<8.3+1.257*np.sin(.64*x)+.263*np.cos(.73*y))
    mouth=(x> -2)&(x<2.5)&(h>=0)&(h<4.5)
    cut=wall&mouth&(y>=-4.5)&(y<4.5*(stage-1)) if stage else np.zeros_like(wall)
    with at((0,0,4)):
        surface(wall & ~cut,pitch,corner,sandstone,cut)
    drift(lambda a,b:max(0,min(1,(b-5)/13))*flats(a,b))
    arch(10,42,0,29,16,8)
    for i in range(460):
        s=pick([-1,1])
        X=s*rand(2.69,8.21)
        w=rand(.026,.483)
        box((X,rand(-4.21,-2.99),w*.383),(w,w*.81,w*.712),pick([capstone,sandstone,ironstone]))
    with at((-2.246,-4.874,.037),(0,0,-1.96)):
        suit('diver',False,1)
    with at((-3.26,10.92,flats(-3.26,10.92)*.329+.091),(0,.069,.373)):
        keel(2,True)
    if stage:
        for j in range(226):
            r=rand(.032,.31)
            x=rand(-1.881,2.328)
            box((x,rand(-5.121,-2.957),r*.47),(r*.97,r,r*.921),pick([heart,capstone,ironstone,sandstone]))
        for i in range(89):
            box((rand(-1.97,2.31),rand(-3.987,-2.712),rand(.273,4.3)),(.043,.057,.034),pick([heart,sandstone,capstone]))
    area((-4.351,-5.041,5.831),(0,-3,1.266),1012,2.3,'ffca81')
    area((1.27,-6.542,1.411),(1,-2.724,1.475),288,2.618,'adbfc9')
    finish(1616,987)
