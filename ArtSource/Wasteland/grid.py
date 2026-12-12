"""Early half-metre study, retained for the comparison in the first chapter.

X across, Y towards the tail, Z up. Positions are minimum cell corners.
Rows are [kind, x, y, z, paint, quarter turns]. Only horizontal rotations
are offered in this study. The actual builder supports all 24 orientations.
"""

SIZES = dict(wheel=[1,3,3], seat=[1,2,2], ramp=[1,2,1], bike=[1,2,2],
             cab=[2,2,2], big=[3,10,10], engine=[1,2,1])
DYES = dict(car='ff500e', milk='fff1cf', bone='c8b58e', gold='f7aa15',
            dark='2e3c48', tire='181d29', alloy='69787a', tide='02877f', red='bc3620')


def size(row):
    w,d,h=SIZES.get(row[0],[1,1,1])
    return (d,w,h) if row[5]%2 else (w,d,h)


def plan(version='stock'):
    rows=[]
    def put(kind,x,y,z,dye='dark',rot=0):
        rows.append([kind,x,y,z,dye,rot])
    if version=='needle':
        for y in (-3,1):
            put('bike',0,y,0,'tide')
            put('fork',0,y if y==1 else -2,2,'alloy')
        put('slope',0,-3,2,'milk')
        put('bar',0,-2,3,'car')
        put('cube',0,-1,2,'tide')
        put('saddle',0,0,2,'tire')
        put('core',0,-1,1,'gold')
        put('vent',0,0,1)
        put('stop',0,2,2,'tide')
        put('mast',0,1,3,'car')
        return rows
    crawler=version=='climber'
    base='tide' if crawler else 'car'
    for y in range(-5,5):
        for x in range(-2,2):
            outer=x in (-2,1)
            if y==-5:
                put('lamp' if outer else 'vent',x,y,1,base if outer else 'dark')
            elif y==4:
                put('stop' if outer else 'cube',x,y,1,'dark')
            elif (x,y)==(-1,1):
                put('core',x,y,1,'gold')
            elif outer and y in (-1,0):
                put('brace',x,y,1,'alloy')
            else:
                put('cube',x,y,1,'dark' if outer else 'alloy')
    for x in (-3,2):
        for y in (-4,2):
            put('wheel',x,y,0,base)
    for x in (-2,1):
        put('hip',x,-5,2,base,0 if x==1 else 3)
        put('slope',x,-4,2,base,1 if x==1 else 3)
        put('cube',x,-3,2,base)
        put('cube',x,-2,2,'milk')
        for y in (-1,0,1,2):
            put('cube' if y!=2 else 'vent',x,y,2,base if y!=2 else 'dark')
        put('ramp',x,3,2,base,2)
        put('brace',x,-2,3,'dark')
        put('brace',x,1,3,'alloy')
        put('slope',x,-2,4,base)
        for y in [-1,0]:
            put('brace',x,y,4,'dark')
        put('cube',x,1,4,base)
        put('slope',x,2,3,base,2)
    for x in (-1,0):
        put('ramp',x,-5,2,'milk' if x==0 else base)
        put('vent',x,-3,2)
        put('cube',x,-2,2,'dark')
        put('seat',x,-1,2,'tire')
        put('vent',x,1,2,'alloy')
        put('brace',x,1,3)
        put('lamp',x,-2,4,'dark')
        put('cube',x,1,4,'milk')
        put('engine',x,2,2,'alloy')
        put('jet' if version=='lift' else 'box',x,4,2,'tide' if version=='lift' else 'gold')
    put('mast',-2,1,5,base)
    if crawler:
        for x in (-3,2):
            put('wheel',x,-1,0,'tide')
            for y in range(-1,3):
                put('cube',x,y,3,'gold' if y==1 else 'tide')
        for x in range(-2,2):
            for y in (3,4):
                put('box',x,y,3,'bone' if y==4 else 'gold')
        put('turret',1,1,5,'red')
    if version=='wreck':
        return [a for a in rows if not (a[1]>=1 and a[2]<=-3)]
    return rows


def check(plan):
    cells={}
    for i,row in enumerate(plan):
        w,d,h=size(row)
        for x in range(row[1],row[1]+w):
            for y in range(row[2],row[2]+d):
                for z in range(row[3],row[3]+h):
                    key=(x,y,z)
                    if key in cells:
                        raise ValueError((row,plan[cells[key]]))
                    cells[key]=i
    remaining=set(cells)
    stack=[remaining.pop()]
    while stack:
        p=stack.pop()
        for i in range(3):
            for step in [-1,1]:
                n=list(p)
                n[i]+=step
                n=tuple(n)
                if n in remaining:
                    remaining.remove(n)
                    stack.append(n)
    if remaining:
        raise ValueError(('isolated cells',remaining))
    return len(cells)


if __name__=='__main__':
    plans={name:plan(name) for name in ['stock','lift','climber','wreck','needle']}
    for name,rows in plans.items():
        print(name,len(rows),check(rows))
