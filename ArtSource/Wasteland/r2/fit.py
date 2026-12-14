"""Sample the Keel corner in rig metres. This deliberately has no workshop authority."""
import itertools
import math

import numpy as np

import garage_fleet
from trial import CELL


def center(part):
    return (np.array(part['min']) + .5*np.array(part['cells']))*CELL


def stock():
    for profile,x,y,z,w,d,h,turn,_ in garage_fleet.plans()[0]:
        yield dict(profile=profile, min=[x,z,-y-d], cells=[w,h,d], turn=turn)


def touch(part, adjacent):
    """A face needs positive area. Two zero spans mean edge contact only."""
    a,b = np.array(part['min']), np.array(adjacent['min'])
    span = np.minimum(a+part['cells'],b+adjacent['cells'])-np.maximum(a,b)
    return bool(np.all(span >= 0) and np.sum(span == 0) == 1)


def probe(cell, wheel, plan):
    q = dict(min=cell, cells=[1,1,1])
    start = np.array(wheel['min'])
    end = start+wheel['cells']
    if cell[1] == end[1] and start[0] <= cell[0] < end[0] and start[2] <= cell[2] < end[2]:
        return 'Wheel travel'
    if not any(touch(p,q) for p in plan):
        return 'Needs support'
    return 'Face contact'


def seat_boxes(seat):
    """Socket, torso, head and entry extents from GarageDesigns.Seat and Workshop.BlocksSeat."""
    saddle = seat['profile'] == 23
    a = seat['turn']*math.pi/2
    forward = np.array([math.sin(a),0,math.cos(a)])
    socket = center(seat)+forward*(.055 if saddle else .068)+[0,.18 if saddle else -.385,0]
    head = socket+forward*(.38 if saddle else .035)+[0,.695 if saddle else .765,0]
    torso = socket + [0,.18,0]
    facing = np.array([forward[2],0,-forward[0]]) * (1 if socket[0] >= 0 else -1)
    entry = socket + [0,.41,0]
    lo = np.minimum(entry-.15, entry+facing*3.1)
    hi = np.maximum(entry+.15, entry+facing*3.1)
    return dict(socket=socket.tolist(), head=head.tolist(), torso=torso.tolist(),
                opening=[((lo+hi)*.5).tolist(),(hi-lo).tolist()],
                suit=[((head+torso)*.5).tolist(),(abs(head-torso)+.36).tolist()])


def axes(steer):
    a = np.radians(steer)
    return np.cos(a), np.sin(a)


def sweep(hub, rubber, boxes, droop, bump, lock, limit=257):
    """Signed point/box distances on a coarse tread. Report the worst sampled point."""
    half, radius = rubber
    # Include centre, both locks, travel endpoints and the start of guard rise.
    # Bound the worst simultaneous movement by translation + the outer arc.
    reach = math.hypot(half,radius)
    stops = sorted({-droop,0.,min(.1,bump),bump})
    gaps = np.diff(stops)
    na = max(1,math.ceil(math.radians(lock)*reach/(CELL*.25)))
    nv = np.maximum(1,np.ceil(gaps/(CELL*.25))).astype(int)
    targets = list(itertools.product((-lock,0.,lock),stops))
    for x,y,n in zip(stops,stops[1:],nv):
        targets.extend(itertools.product(np.linspace(-lock,lock,2*na+1),
                                         np.linspace(x,y,n+1)))
    targets = list(dict.fromkeys(targets))
    if limit < 1:
        raise ValueError('Sample limit must be positive')
    steer,travel = np.array(targets[:limit]).T
    c,s = axes(steer[:,None])
    angles = np.arange(96)*(math.pi/48)
    x = np.repeat(np.linspace(-half,half,7),len(angles))
    z = np.tile(radius*np.sin(angles),7)
    y = np.tile(radius*np.cos(angles),7)
    points = np.stack((c*x+s*z,travel[:,None]+y,c*z-s*x),axis=2)+hub
    worst = np.inf
    for box in boxes:
        delta = points-box['center']
        delta[:,:,1] -= np.maximum(0,travel-.10)[:,None]
        q = abs(delta)-np.array(box['size'])*.5
        d = np.linalg.norm(np.maximum(q,0),axis=2)+np.minimum(np.max(q,axis=2),0)
        i,j = np.unravel_index(d.argmin(),d.shape)
        if d[i,j] < worst:
            worst = d[i,j]
            found = dict(minimum=float(worst), steer=float(steer[i]), travel=float(travel[i]),
                         point=points[i,j].tolist(), pair='tyre / '+box['name'])
    complete = len(targets) <= limit
    return dict(found, samples=len(steer), complete=complete, limit=limit,
                issue='Visual clash' if worst < 0 else '' if complete else 'Sample limit',
                maxStep=float(math.radians(lock)*reach/na+max(gaps/nv)) if complete else None)


def report(data, snapshot=None, *, limit=257):
    """Plain Python path for tools/try and --inspect text. Positions are Unity local."""
    parts = data['parts']
    if data.get('case') != 'keel' or sorted(p['profile'] for p in parts) != [2,6]:
        raise ValueError('Keel inspection needs a type 6 wheel and its type 2 guard')
    guard,wheel = sorted(parts,key=lambda p:p['profile'])
    if not guard.get('boxes') or not wheel.get('rubber'):
        raise ValueError('Declare guard boxes and draw the tyre before fitting() for a sweep')
    hub = center(wheel)
    source = 'unaudited stock estimates'
    if snapshot is not None:
        if (any(wheel[k] != snapshot[k] for k in ('min','cells','turn','profile')) or
                not np.allclose(snapshot['hub'],hub,atol=.0001,rtol=0)):
            raise ValueError('Stock snapshot does not match wheel slot or hub')
        source = f"native revision {snapshot['revision']}"
    else:
        snapshot = dict(droop=.33,bump=.236,steer=39.,radius=.75,width=.50)
    bounds = [snapshot[k] for k in ('droop','bump','steer','radius','width')]
    if not all(math.isfinite(v) and 0 < v <= maximum
               for v,maximum in zip(bounds,(1,1,90,2,2))):
        raise ValueError('Invalid travel, angle or wheel dimensions')
    if not np.allclose(bounds[3:], [wheel['cells'][1]*CELL/2,wheel['cells'][0]*CELL]):
        raise ValueError('Stock snapshot dimensions disagree with the fitting')
    halfwidth = snapshot['width']*.5
    left,right = wheel['width']
    if hub[0] < 0:
        left,right = -right,-left
    result = sweep(hub,wheel['rubber'],guard['boxes'],*bounds[:3],limit)
    plan = list(stock())
    seat = next(p for p in plan if p['profile']==7 and p['min'][0]==0)
    tests = [(4,6,7),(6,6,10)]
    tests = [dict(cell=list(cell),status=probe(cell,wheel,plan)) for cell in tests]
    status = result['issue'] or 'clear at sampled points'
    summary = (f"{result['pair']} {result['minimum']*1000:+.1f} mm at {result['steer']:+.1f}° "
               f"and {result['travel']*1000:+.0f} mm, {status} "
               f"({result['samples']}/{limit}, {source})")
    return dict(result, summary=summary, hub=hub.tolist(), probes=tests,
                trim=[float(-left-halfwidth),float(right-halfwidth)], seat=seat_boxes(seat),
                lift=max(0,result['travel']-.10), lock=snapshot['steer'],
                bump=snapshot['bump'], droop=snapshot['droop'])


def lines(data, result):
    yield result['summary']
    for part in data['parts']:
        yield f"{part['id']} at {part['min']} reserves {part['cells']}, turn {part['turn']}"
    yield "Trim overhang L / R %+.0f / %+.0f mm (visual only), moving lip +%.0f mm" % (
          result['trim'][0]*1000, result['trim'][1]*1000, result['lift']*1000)
    for p in result['probes']:
        yield f"Probe {p['cell']} — {p['status']}"
    opening = ' × '.join(f'{d:.2f}' for d in result['seat']['opening'][1])
    yield f"Driver opening {opening} m. Workshop verdict requires Unity."


def inspect(recipe, options, chunks):
    """Add study-only witnesses. The encoder already saw the unposed rest mesh."""
    import hashlib
    import json
    from pathlib import Path
    import model
    import shapes
    from transfer import _axes
    from trial import ROOT

    snapshot = None
    if options.get('snapshot'):
        snapshot = json.loads(Path(options['snapshot']).read_text())
        art = ROOT/'Assets/Game/App/Drywake/Art.bytes'
        if snapshot['stockSha256'] != hashlib.sha256(art.read_bytes()).hexdigest():
            raise ValueError('Stale stock snapshot')
    data = dict(case=recipe.get('CASE'), parts=list(model.fittings.values()))
    result = report(data, snapshot)
    for line in lines(data,result):
        print('FIT',line)
    if options.get('export_only'):
        return chunks
    layers = set(options['inspect'].split(','))
    if 'fit' in layers:
        layers.update(('cells','faces','axis','sweep'))
    guard,wheel = sorted(data['parts'],key=lambda p:p['profile'])
    hub = np.array(result['hub'])
    rose = np.array([0,result['lift'],0])
    stroke = np.array([0,result['travel'],0])
    blue, gold, pink = '+36ebff', '+ffb334', '+ff2255'
    sign = pink if result['issue'] else '+32ff94'

    def draw(a,b,color,r=.007):
        shapes.rod(_axes.T @ a,_axes.T @ b,r,color,6)

    def frame(c,size,color,r=.006):
        half = np.array(size)*.5
        for i in range(3):
            for a,b in itertools.product((-1,1),repeat=2):
                offset = np.roll([0,a,b],i)*half
                edge = np.eye(3)[i]*half
                draw(c+offset-edge,c+offset+edge,color,r)

    if 'sweep' in layers:
        # Pose the displayed mesh, leaving rest transforms, sockets and model
        # untouched. Only the examined moving pair is driven here.
        angle = math.radians(result['steer'])
        turn = shapes.Euler((0,0,angle)).to_matrix()
        base = _axes.T @ hub
        for i,(node,color,v) in enumerate(chunks):
            if node == wheel['node']:
                chunks[i] = node,color, (v-base) @ turn.T + base + _axes.T @ stroke
            if node == guard['node']:
                chunks[i] = node,color, v + _axes.T @ rose
    model.clear_geometry()
    with model.scenery():
        if 'cells' in layers:
            for p in (wheel,guard):
                frame(center(p), np.array(p['cells'])*CELL,blue)
                lo = np.array(p['min'])*CELL
                for j in range(3):
                    for i in range(1,p['cells'][j]):
                        tick = lo+np.eye(3)[j]*(i*CELL)
                        draw(tick,tick+np.eye(3)[(j+1)%3]*.05,blue,.005)
            for p in result['probes']:
                frame((np.array(p['cell'])+.5)*CELL,[CELL]*3,pink)
        if 'faces' in layers:
            for p in stock():
                for part in (wheel,guard):
                    if touch(part,p):
                        a,b = np.array(p['min']),np.array(part['min'])
                        lo,hi = np.maximum(a,b),np.minimum(a+p['cells'],b+part['cells'])
                        frame((lo+hi)*CELL*.5,(hi-lo)*CELL,gold,.009)
        if 'axis' in layers:
            origin = hub + (stroke if 'sweep' in layers else 0)
            c,s = axes(result['steer'] if 'sweep' in layers else 0)
            arm = .55*np.array([c,0,-s])
            draw(origin-arm,origin+arm,blue,.017)
            draw(hub-[0,.4,0],hub+[0,.4,0],gold,.011)
        if 'sweep' in layers:
            hit = np.array(result['point'])
            for p in guard['boxes']:
                frame(np.array(p['center'])+rose,p['size'],sign)
            # Show both locks at the stroke endpoints, including the
            # uncovered arc beyond the wheel's reserved footprint.
            half,radius = wheel['rubber']
            for lock in (-result['lock'],result['lock']):
                c,s = axes(lock)
                for elevation in (result['bump'],-result['droop']):
                    rs = np.linspace(-math.pi*.5,math.pi*.5,25)
                    x = math.copysign(half,lock)
                    arc = hub+np.stack((c*x+s*radius*np.sin(rs),elevation+radius*np.cos(rs),
                                       c*radius*np.sin(rs)-s*x),axis=1)
                    for a,b in zip(arc,arc[1:]):
                        draw(a,b,'e9bf85',.004)
            for axis in np.eye(3):
                draw(hit-.092*axis,hit+.092*axis,sign,.012)
            side = 1 if hit[0] > hub[0] else -1
            draw(hit,hit+[side*.55,.06,0],sign,.009)
            eye = hit + [side*1.21,.015,-.42]
            recipe['VIEWS'][2] = (_axes.T @ eye,_axes.T @ hit,46)
        if 'seat' in layers:
            seat = result['seat']
            frame(*seat['opening'],gold)
            frame(*seat['suit'],blue)
            draw(seat['torso'],seat['head'],blue,.034)
            frame(np.array(seat['head']),[.36]*3,blue)
            with shapes.at(_axes.T @ seat['socket'] + [0,.068,-.365]):
                from studio import chair
                chair()
            recipe['VIEWS'][0] = ((4.3,3.54,3.28),(1,-.5,1.51),37)
    return chunks + list(model.batches())
