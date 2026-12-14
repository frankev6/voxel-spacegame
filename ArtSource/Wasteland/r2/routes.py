"""Crossing preflight in Unity metres. Only the native test can report a traversal."""
from collections import defaultdict
from bisect import bisect_right
import math

import fit
import works_site as site

CELL = site.CELL['works']
GAP = CELL / 2
CLEAR = 'clear at sampled points'
# Valley's 2 x 7 x 2 suit stands .009 m above the floor, allowing .005 m penetration.
SUIT = .25, -.25, .25, 1.75 + .009 - .005
CUTS = ('pipe', 'left', 'right')


def keel():
    parts = list(fit.stock())
    def low(axis):
        return min(p['min'][axis] for p in parts) * CELL
    def high(axis):
        return max(p['min'][axis] + p['cells'][axis] for p in parts) * CELL
    hubs = [tuple(float(c) for c in fit.center(p)[::2]) for p in parts if p['profile'] == 6]
    return (max(-low(0),high(0)), low(2), high(2), high(1)), hubs


def samples(points, radius):
    """Visit endpoints, cell crossings and intervening poses. Sweep turns at the corner."""
    run = 0
    prior = None
    for segment, (a,b) in enumerate(zip(points, points[1:]),1):
        dx,dy,dz = (j-i for i,j in zip(a,b))
        length = math.hypot(dx,dz)
        if length == 0:
            raise ValueError(f'Segment {segment} has no horizontal run')
        heading = math.atan2(dx,dz)
        if prior is not None and radius:
            angle = math.remainder(heading-prior,math.tau)
            count = math.ceil(abs(angle)*radius/GAP)
            for i in range(1,count):
                yield segment, a, prior+angle*i/count, run
        count = math.ceil(math.dist(a,b)/GAP)
        times = {i/count for i in range(count+1)}
        for start,end in zip(a,b):
            lo,hi = sorted((start,end))
            for index in range(math.floor(lo/CELL)+1, math.ceil(hi/CELL)):
                times.add((index*CELL-start)/(end-start))
        for t in sorted(times):
            yield segment, (a[0]+t*dx,a[1]+t*dy,a[2]+t*dz), heading, run+t*length
        run += length
        prior = heading


def columns(banks):
    """Index on the smaller grid while preserving the offending bank and cell."""
    cells = defaultdict(list)
    for bank, solid in banks.items():
        step = site.CELL[bank]
        size = round(step/CELL)
        for x,y,z in solid:
            item = (y*step,(y+1)*step,bank,(x,y,z))
            for i in range(size*x,size*(x+1)):
                for k in range(size*z,size*(z+1)):
                    cells[i,k].append(item)
    for col in cells.values():
        col.sort()
    return cells


def sweep(route, cells, origin):
    diver = route['actor'] == 'diver'
    if not diver and route['actor'] != 'keel':
        raise ValueError('Expected a diver or keel route')
    bounds, hubs = (SUIT,[]) if diver else keel()
    half,back,front,height = bounds
    radius = math.hypot(half,max(front,-back))
    points = route['points']
    if len(points)<2:
        raise ValueError('Expected a start and goal')
    distance = [0.]
    for a,b in zip(points,points[1:]):
        distance.append(distance[-1]+math.dist(a[::2],b[::2]))
    def level(d):
        if d<=0: return points[0][1]
        if d>=distance[-1]: return points[-1][1]
        i = bisect_right(distance,d)
        mix = (d-distance[i-1])/(distance[i]-distance[i-1])
        return points[i-1][1]*(1-mix)+points[i][1]*mix

    checked = 0
    def fail(cell, reason, available, required, bank='works'):
        local = [(c+.5)*site.CELL[bank] for c in cell]
        world = [c+d for c,d in zip(local,origin)]
        return checked, dict(segment=segment,pose=list(p),local=local,world=world,bank=bank,
                             cell=list(cell),worldCell=[math.floor(c/site.CELL[bank]) for c in world],
                             reason=reason,available=available,required=required)
    for segment,p,heading,run in samples(points,0 if diver else radius):
        checked += 1
        x,y,z = p
        s,c = (0,1) if diver else (math.sin(heading),math.cos(heading))
        # Use a narrow height band about the requested floor. A ceiling or a
        # second roadway above the actor must never replace the chosen surface.
        for side,offset in hubs or [(0,0)]:
            axis = level(run+offset)
            found = False
            for along in ((0,) if diver else (-CELL,CELL,0)):
                i = math.floor((x+side*c+s*(offset+along))/CELL)
                k = math.floor((z-side*s+c*(offset+along))/CELL)
                levels = [0]+[v[1] for v in cells.get((i,k),())]
                floor = min(levels,key=lambda h:abs(h-axis))
                if abs(floor-axis) <= (.39 if diver else .33):
                    found = True
                    break
            if not found:
                return fail((i,math.ceil(axis/CELL)-1,k),'missing support',floor,axis)
        # Project each candidate column onto the car axes as well as the world
        # axes. This tests the full rectangular envelope during a turn.
        extent = CELL*.5*(abs(s)+abs(c))
        span = (front-back)*.5
        mid = (front+back)*.5
        rx = abs(s)*span+abs(c)*half
        rz = abs(c)*span+abs(s)*half
        for i in range(math.floor((x+s*mid-rx)/CELL),math.ceil((x+s*mid+rx)/CELL)):
            dx = (i+.5)*CELL-x
            for k in range(math.floor((z+c*mid-rz)/CELL),math.ceil((z+c*mid+rz)/CELL)):
                dz = (k+.5)*CELL-z
                along = s*dx+c*dz
                if abs(along-mid)>=span+extent-1e-8 or abs(c*dx-s*dz)>=half+extent-1e-8:
                    continue
                base = floor if diver else level(run+along)
                for below,above,bank,cell in cells.get((i,k),()):
                    if above <= base+(.39 if diver else .33):
                        continue
                    if below < base+height:
                        return fail(cell,'headroom',max(0.,below-base),height,bank)
                    break
    return checked,None


def report(layout):
    """Check the two crossing states. Do not infer pack flight from a pair of positions."""
    paths = layout['routes']
    actors = {p['name']:p['actor'] for p in paths}
    if (len(paths)!=3 or actors!={'under':'diver','upper':'keel','alternate':'keel'}
            or any(p['frame']!='site' for p in paths)):
        raise ValueError('Expected under, upper and alternate crossing routes')
    # The input fixtures walk +X and drive +Z. Never certify an edited bend
    # by driving straight from its first point to its last.
    for path in paths:
        axis = 0 if path['actor']=='diver' else 2
        points = path['points']
        if len(points)<2 or any(a[2-axis]!=b[2-axis] or a[axis]>=b[axis]
                                 for a,b in zip(points,points[1:])):
            raise ValueError(f"{path['name']} / native trial requires a straight increasing route")
    pack = layout['pack']
    if (pack['name'],pack['actor'],pack['frame'],len(pack['points']))!=('pack','diver','world',2):
        raise ValueError('Expected the Diver pack launch and ledge in world metres')
    settings = ' '.join(f'{k}={v}' for k,v in layout['controls'].items() if k!='probe')
    cases = []
    summary = []
    ok = True
    for state,cuts in [('intact',()), ('cut',CUTS)]:
        grid = columns(site.state(layout,cuts))
        for path in paths:
            name = path['name']
            expected = 'blocked' if ((name=='upper' and cuts) or
                                     (name=='under' and layout['low'] and not cuts)) else 'clear'
            count,issue = sweep(path,grid,layout['origin'])
            status = 'blocked' if issue else CLEAR
            if issue:
                summary.append(f"{state} {name} {issue['reason']} at {issue['bank']} {issue['cell']} "
                               f"{issue['available']:.3f} vs {issue['required']:.3f} m")
            if expected=='clear':
                match = issue is None
            elif name=='upper':
                match = bool(issue and issue['reason']=='missing support' and
                             issue['bank']=='works' and -16<=issue['cell'][2]<16)
            else:
                match = bool(issue and issue['reason']=='headroom' and issue['bank']=='works'
                             and issue['cell'][:2]==[0,7] and -2<=issue['cell'][2]<2)
            if not match:
                ok = False
                summary.append(f"{state} {name} expected {expected}, got {status}")
            cases.append(dict(state=state,name=name,actor=path['actor'],frame='site',samples=count,match=match,
                              action='walk' if name=='under' else 'drive',start=path['points'][0],goal=path['points'][-1],
                              maxGap=GAP,status=status,expected=expected,first=issue))
    launch,ledge = pack['points']
    # Optimistic steady flight at DriveDiver's 11 m/s up, 15 m/s across.
    # This warns about long burns. Only PlayMode sees the ledge and real fuel.
    burn = .34*max(abs(ledge[1]-launch[1])/11,math.dist(launch[::2],ledge[::2])/15)
    if burn>=1:
        summary.append('pack may need more than one tank')
    cases.append(dict(state='stock',name='pack',actor='diver',frame='world',samples=0,action='fly and return',
                      start=launch,goal=ledge,estimatedBurn=burn,status='unverified',expected='native only',first=None))
    return dict(seed=layout['seed'],command=f'tools/try crossing {settings} --scene works --check',
                cases=cases,ok=ok,summary=' · '.join(summary))


def overlay(layout, probe, views):
    """Opt-in Metal guide. Use view 3 to see the first obstruction at full size."""
    from studio import beam, box, rod
    from works_site import xyz
    result = report(layout)
    state = 'intact' if probe==1 else 'cut'
    routes = {r['name']:r['points'] for r in layout['routes']}
    print('ROUTES',result['summary'],flush=True)
    for row in result['cases']:
        if row['state'] != state:
            continue
        points = routes[row['name']]
        diver = row['actor']=='diver'
        thickness = .027 if diver else .05
        color = '+39ddff' if diver else '+39ff8c'
        if row['first'] and not diver:
            color = '+ff9c2c'
        # Keep the track visible above the 25 cm stair risers.
        for a,b in zip(points,points[1:]):
            x,h,z = a
            u,j,v = b
            for dx in ([0] if diver else [-1.25,1.25]):
                beam(xyz(x+dx,h+.32,z),xyz(u+dx,j+.32,v),thickness,color)
        issue = row['first']
        if not issue:
            continue
        x,y,z = issue['local']
        red = '+ff2244'
        if diver:
            views[2] = (xyz(x-2.95,.81,z+1.25),xyz(x,1,z),24)
            box(xyz(x,y,z),(.263,1.015,.266),red)
            px,py,pz = issue['pose']
            for side in (-.25,.25):
                for edge in (-.25,.25):
                    q = px + edge
                    rod(xyz(q,py,pz+side),xyz(q,py+1.75,pz+side),.01,color,6)
                for h in (.01,1.75):
                    rod(xyz(px-.25,py+h,pz+side),xyz(px+.25,py+h,pz+side),.01,color,6)
                    rod(xyz(px+side,py+h,pz-.25),xyz(px+side,py+h,pz+.25),.01,color,6)
        else:
            views[2] = (xyz(x-6,5,z+2.9),xyz(x,y,z+1),31)
            for d in (-.25,.25):
                beam(xyz(x-1,y+.45,z+d),xyz(x+1,y+.45,z-d),.08,red)
            rod(xyz(x,.02,z),xyz(x,y+.45,z),.035,red,6)
