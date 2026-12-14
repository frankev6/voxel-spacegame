"""Two-span test stand. Integer stamps are Unity X, Y up, Z. Detail uses study axes."""
from studio import box, rod, beam, cable, part, scenery, trim, steel, paint, nick, brass, beacon, iron
from shelf import decorate, fans
from works_site import stamp, support, supported, state, surfaces, xyz

CASE = 'works'
DESIGN = dict(seed=17, pipe=0, low=0, plants=19, probe=0)
VIEWS = [((18,20,10),(-2,0,1.63),30),((-6.35,-.1,1.2),(-2.6,-1,1.72),39),
         ((-6,0,1.12),(-1,0,1.15),33),
         ((-4.4,1.7,1.45),(-9,0,1.62),25), ((-4.1,-4.27,1.15),(-5.78,-5.73,1),42)]
SUN = (-.7,.45,.8)
FOG = 55


def layout():
    shift = DESIGN['pipe']
    if abs(shift)>2 or DESIGN['low'] not in (0,1):
        raise ValueError('pipe in [-2,2] cells, low=0 or 1')
    boxes = []
    def put(*args):
        boxes.append(stamp(*args))

    def lane(key, x, radius, color):
        # Stay a cell short of the span. Even the last tyre step has a real gap.
        for sign in (-1,1):
            for i in range(9):
                z = 52-4*i
                d = 3 if i==8 else 4
                start = z-d if sign>0 else -z
                put(key,(x-radius,0,start),(2*radius,i+1,d),1)
                for side in (-1,1):
                    edge = x-radius if side<0 else x+radius-1
                    put(key,(edge,i,start),(1,1,d),color if i%3 else 8)
                put(key,(x-1,i,start+1),(2,1,1),4)
        put(key,(x-radius,8,-16),(2*radius,1,32),1)
        for edge in (x-radius,x+radius-1):
            put(key,(edge,8,-16),(1,2,32),color)
            for z in range(-15,16,6):
                put(key,(edge,9,z),(1,1,2),11 if color==6 else 7)
        for z in range(-15,16,4):
            put(key,(x-1,8,z),(2,1,2),4)

    lane('main',0,12,3)
    lane('bypass',32,10,6)
    # The opening is an ordered subtraction through the independent causeway.
    put('causeway',(22,0,-16),(20,8,32),2)
    put('arch',(22,0,-8),(20,8,16),-1)
    left, right = [-11,7,-12],[10,7,11]
    for x,y,z in (left,right):
        put('shoe',(x-1,0,z-1),(3,7,3),2)
        put('band',(x-1,4,z-1),(3,1,3),5)
        put('pin',(x,y,z),(1,1,1),8)
    if DESIGN['low']:
        put('lintel',(0,7,-2),(1,1,4),8)
    pipe = [-13,8,6+shift]
    put('leak',pipe,(1,1,1),14)
    deck, alternate = [0,8,0],[32,8,0]
    details = [support('copper',pipe), support('cable',left,right,every=False),
               support('plating',deck), support('detour',alternate)]
    site = dict(version=1,controls=dict(DESIGN),origin=[-38,0,-31],seed=DESIGN['seed'],low=DESIGN['low'],left=left,right=right,
                pipe=pipe,deck=deck,alternate=alternate,boxes=boxes,details=details)
    site['pack'] = dict(name='pack',actor='diver',frame='world',points=[[0,0,-9],[0,5,-13]])
    site['routes'] = [dict(name='under',actor='diver',frame='site',points=[[-4.5,0,0],[4.5,0,0]])]
    for key,x in [('upper',0),('alternate',8)]:
        points = [[x,y,z] for y,z in [(0,-17),(0,-13),(2.25,-4),(2.25,4),(0,13),(0,17)]]
        site['routes'].append(dict(name=key,actor='keel',frame='site',points=points))
    decorate(site,DESIGN['plants'])
    return site


def details(site,banks):
    visible = {d['node'] for d in site['details'] if supported(d,banks)}
    x,y,z = [(i+.5)*.25 for i in site['pipe']]
    if 'copper' in visible:
        # The splash origin is directly beneath this cell's centre.
        with part('copper',xyz(x,y,z)):
            rod(xyz(x,y,z),xyz(x-.23,y,z),.109,'cd6638',24)
            rod(xyz(x-.23,y,z),xyz(x-.26,y,z),.126,iron,24)
            rod(xyz(x-.26,y,z),xyz(x-.27,y,z),.084,brass,24)
            for offset in (.06,.14,.21):
                rod(xyz(x-offset,y,z),xyz(x-offset-.024,y,z),.123,nick,20)
            rod(xyz(x,y-.17,z),xyz(x,y,z),.085,'e99849',24)
            rod(xyz(x,y-.17,z),xyz(x,y-.14,z),.098,trim,24)
            rod(xyz(x,y-.17,z),xyz(x,y-.175,z),.068,beacon,20)
    if 'cable' in visible:
        with part('cable'):
            for side in (-1,1):
                x = 2.89*side
                for h in (2.82,2.99):
                    cable((x,-3.62,h),(x,3.62,h),.21,.022,iron)
                for v in (-3.62,3.62):
                    box((x,v,2.79),(.126,.16,.7),steel,.012)
                    box((x,v,3.12),(.154,.194,.08),beacon,.012)
                    for h in (2.82,2.99):
                        box((x,v,h),(.18,.18,.08),brass,.006)
    for node,origin,width,coat in [('plating',0,3,paint),('detour',8,2.5,trim)]:
        if node not in visible:
            continue
        with part(node):
            for side in (-1,1):
                x = origin+side*(width+.017)
                for i in range(8):
                    v = i-3.5
                    box((x,v,2.21),(.045,.98,.34),coat,.014)
                    box((x+side*.024,v,2.22),(.032,.9,.23),steel,.008)
                    beam((x+side*.05,v-.4,2.13),(x+side*.05,v+.4,2.31),.055,coat)
                    for dy in (-.47,.47):
                        rod((x,v+dy,2.21),(x+side*.057,v+dy,2.21),.036,nick,8)


def build(variant):
    global SITE
    SITE = layout()
    probe = DESIGN['probe']
    if probe not in (0,1,2):
        raise ValueError('probe 0 for art, 1 for intact routes or 2 after cuts')
    if probe:
        import routes
    banks = state(SITE,routes.CUTS if probe==2 else ())
    surfaces(banks)
    details(SITE,banks)
    fans(SITE,banks)
    with scenery():
        if probe:
            routes.overlay(SITE,probe,VIEWS)
        box((0,0,-.1),(90,90,.2),'ad825d')
