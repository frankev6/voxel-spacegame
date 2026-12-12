"""Integer placement plans shared by the turntable, hideout and repair bench."""
import itertools

kits = ['foundry','trestle']
# Width, depth and height before turning. These are clearance boxes. All
# shapes, including arches and trusses, reserve their full building volume.
names = [
    ['Key','Brick','Slab','Batter','Pier','Plate'],
    ['Joint','Tie','Girder','Gusset','Tower','Grating'],
]
sizes = [
    [(1,1,1),(2,2,1),(3,2,1),(2,4,2),(1,2,3),(4,4,1)],
    [(1,1,1),(2,2,1),(3,2,1),(2,6,2),(1,1,4),(4,4,1)],
]
hardware=['Wheel','Seat','Jet']
dims=[(2,6,6),(3,3,6),(2,3,2)]


def place(k,plan):
    def add(i,x,y,z,q=0,c='coat'):
        w,d,h=(sizes[k]+dims)[i]
        if q%2:
            w,d=d,w
        plan.append([i,x,y,z,w,d,h,q,c])
    return add


def keel(k):
    plan=[]
    put=place(k,plan)
    for x in [-4,0]:
        for y in range(-10,10,4):
            put(5,x,y,2,0,'trim')
    for x in [-6,4]:
        for y in [-10,4]:
            put(6,x,y,0)
    for x in [-3,0]:
        put(7,x,-2,3)
    # Same three pieces across the leading edge and the parapet at home.
    for x,i in [(-4,2),(-1,1),(1,2)]:
        put(i,x,-11,3,0,'mark' if i==1 else 'coat')
    for x in [-4,-2,0,2]:
        d=sizes[k][3][1]
        put(3,x,-9,4,0,'coat' if abs(x+1)==3 else 'trim')
        for y in range(-9,-3,2):
            put(1,x,y,3,0,'trim')
        if k!=1:
            put(1,x,-5,5,0,'coat' if x in (-4,2) else 'mark')
    for s in [-1,1]:
        x=-4 if s<0 else 3
        for y in [-3,1]:
            put(4,x,y,3,0,'trim')
        for y in [-1,0]:
            put(0,x,y,3)
        for y in [-10,4]:
            # Two rotated slabs cover a wheel. Each is still 3 by 2 by 1.
            for yy in [y,y+3]:
                put(2,-6 if s<0 else 4,yy,6,1,'coat' if yy==y else 'trim')
        for y in ([-8] if k==1 else [-8,5]):
            put(0,x,y,6,0,'mark')
        put(8,-4 if s<0 else 2,7,3)
        for y in [3,5]:
            put(1,-4 if s<0 else 2,y,3,0,'trim')
        put(3,-4 if s<0 else 2,10-d,5,2)
    for y in [2,6]:
        put(5,-2,y,3,0,'trim')
        put(5,-2,y,4)
    if k==0:
        for x in [-4,3]:
            for y in [-4,-3,-2,-1,0,1]:
                put(0,x,y,6,0,'trim')
        put(5,-2,-2,9)
    elif k==1:
        for x in [-4,2]:
            put(3,x,-3,9,2,'trim')
    return plan


def house(k,phase=1):
    # A shack with a ramp opening, a two-cell-thick parapet and a second storey.
    plan=[]
    put=place(k,plan)
    for x in range(-16,16,4):
        for y in range(-12,12,4):
            put(5,x,y,0,0,'trim')
    def row(x,y,z,q,n):
        for j in range(n):
            for i,t in [(2,0),(1,3),(2,5)]:
                put(i,x+(0 if q else j*8+t),y+(j*8+t if q else 0),z,q,
                    'mark' if z in (4,13) else 'coat' if z>2 else 'trim')
    for z in range(1,11):
        row(-16,10,z,0,4)
        row(-16,-6,z,1,2)
        if z<5 or z>=9:
            row(14,-6,z,1,2)
        else:
            for y in [-6,0,8]:
                put(1,14,y,z)
        row(-16,-8,z,0,1)
        if z<4 or z>=9:
            row(8,-8,z,0,1)
        else:
            put(1,14,-8,z)
    for x in range(-16,16,4):
        for y in range(-8,12,4):
            put(5,x,y,11,0,'trim')
    if phase>0:
        for z in range(12,20):
            for y in [10,-2]:
                if z in [12,13,19] or y==10:
                    row(-16,y,z,0,2)
                else:
                    for x in [-16,-9,-2]:
                        put(1,x,y,z)
            for x in [-16,-2]:
                row(x,0,z,1,1)
                put(1,x,8,z)
        for x in range(-16,0,4):
            for y in range(-4,12,4):
                put(5,x,y,20)
        for z in range(12,15):
            row(14,-6,z,1,2)
            row(0,10,z,0,2)
    if phase==2:
        plan=[p for p in plan if (p[1]+p[4]/2-14)**2+(p[2]+p[5]/2+4)**2+(p[3]-9)**2>47]
    return plan


def blend(plan,home=False):
    # A shared inventory. 0..5 are cast parts, 6..8 the original hardware,
    # 9..14 the corresponding truss library. Never shrink a clearance to swap.
    result=[]
    for entry in plan:
        p=entry.copy()
        i,x,y,z=p[:4]
        if i<6 and sizes[0][i]==sizes[1][i]:
            light=(i==5 and z>0) or (i==2 and z>=12) if home else (
                (i==2 and (y>=4 or y==-7)) or (i==5 and z>2) or
                (i in (1,0) and y>=-4) or (i==5 and y in (-2,2)))
            if light:
                p[0]+=9
        result.append(p)
    return result


def validate(plan):
    occupied={}
    for p in plan:
        axes=[range(a,a+b) for a,b in zip(p[1:4],p[4:7])]
        for cell in itertools.product(*axes):
            assert cell not in occupied,(cell,p,occupied.get(cell))
            occupied[cell]=p
    # A connected plan can be assembled by adding one face neighbour at a time.
    seen=set()
    queue=[next(iter(occupied))]
    steps=[(-1,0,0),(1,0,0),(0,-1,0),(0,1,0),(0,0,-1),(0,0,1)]
    while queue:
        cell=queue.pop()
        if cell in seen:
            continue
        seen.add(cell)
        for step in steps:
            other=tuple(a+b for a,b in zip(cell,step))
            if other in occupied and other not in seen:
                queue.append(other)
    assert len(seen)==len(occupied),('Disconnected plan',set(occupied).difference(seen))
    return len(occupied)


if __name__=='__main__':
    for k,key in enumerate(kits):
        car,home=keel(k),house(k)
        assert [p[0] for p in car if p[2]==-11]==[2,1,2]
        assert any(p[:8]==[2,4,-10,6,2,3,1,1] for p in car)
        assert len(home)-len(house(k,0))==197
        assert len(home)-len(house(k,2))==45
        for plan in car,house(k,0),home,house(k,2):
            print(key,len(plan),validate(plan))
    from fleet import write
    write()
