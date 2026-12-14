"""Four portraits at an isolated roadside stall, variants 0 through 3."""
from math import sin, cos, pi
from random import Random
from studio import at, beam, box, rod, ring, cable, V, iron, brass, trim, steel, paint, light, beacon, soot
import crew, strata

VIEWS = [((2.1,-9.5,3.34),(-.08,0,2.00),34)]
SUN = (-.68,-.85,.78)
SKY = ('ffbb95','287ac9','ffe2b7')
FOG = 42
BONE, GOLD, RUST, NAVY, HIDE = 'f1d39a','efa836','743320','263448','6e4033'
ORANGE, CYAN, YELLOW = '+ff6926','+76fff8','+ffbc44'


def pill(p,size,c):
    box(p,size,c,min(size)*.32)


def disk(p,r,c,d=.04):
    x,y,z=p
    rod((x,y,z),(x,y-d,z),r,c,24)


def stripe(a,b,w,c):
    beam(a,b,w,c,w*.83,w*.13)


def curve(knots,widths,palette):
    for i,(a,b) in enumerate(zip(knots,knots[1:])):
        w=widths[i]
        c=palette[i%len(palette)]
        stripe(a,b,w,c)
        pill(a,(w,w,w),c)


def eye(p,r,glow,roll=0,slit=False):
    with at(p,(0,roll,0),r):
        disk((0,0,0),1.08,soot,.19)
        disk((0,-.19,0),.84,glow,.07)
        disk((-.12,-.27,.02),.54,iron,.04)
        disk((-.32,-.32,.16),.13,light,.03)
        if slit:
            box((0,-.24,.57),(1.95,.25,.85),NAVY,.1)
            box((0,-.36,.21),(1.94,.06,.08),brass,.01)
        else:
            ring((0,-.2,0),(0,1,0),1.01,.086,brass,24)


def finger(p,s,c,scale=1):
    with at(p,(0,0,-.22*s),scale):
        pill((0,0,0),(.59,.47,.32),c)
        for j in (-1,0,1):
            with at((j*.195,-.21,0),(.23,j*.11,.09*j)):
                pill((0,-.092,-.012),(.184,.32,.244),c)
                pill((0,-.231,-.14),(.157,.185,.26),c)
                box((0,-.328,-.151),(.131,.034,.163),BONE,.023)
                if j==1:
                    box((0,-.222,-.061),(.199,.25,.072),GOLD,.018)


def roadside():
    rng=Random(36)
    box((0,0,-.24),(160,160,.47),'ad825d')
    for i in range(290):
        x,y=rng.uniform(-7,7),rng.uniform(-5,10)
        a=rng.uniform(.02,.15)
        box((x,y,0),(a,a*.6,.42*a),rng.choice(('9b6745','e3b686','ad825d','574843')),0,(0,0,x))
    for x,y,w,h in ((-16,12,9,8.6),(-11,15,4,6.1),(-3,21,7,3.3),(7,17,6,8.7),
                    (-23,25,7,12),(1,30,5,6.2),(13,26,7,10.4),(-9,28,12,4.1)):
        strata.butte(x,y,-.54,w,h)
    for s in (-1,1):
        for i in range(8):
            x,y=s*rng.uniform(3.8,6),rng.uniform(2,7)
            for j in range(3):
                box((x+j*.053,y,j*.2),(.85-j*.2,.72,.24),'9b6745')
    with at((-2.02,-1.84,0),(0,0,2.41)):
        crew.suit()


def crate(p,w,c,turn=0):
    with at(p,(0,0,turn),w):
        box((0,0,.37),(.98,.81,.74),NAVY,.05)
        box((0,-.405,.37),(.88,.047,.57),c,.015)
        box((0,-.436,.37),(.51,.04,.17),iron,.01)
        box((-.07,-.459,.37),(.28,.02,.082),BONE)
        for x in (-.34,.34):
            box((x,0,.37),(.085,.91,.82),steel,.014)
            box((x,-.456,.53),(.15,.044,.16),brass,.007)
            box((x,-.48,.53),(.094,.033,.064),iron)
        for z in (.03,.72):
            box((0,0,z),(1.04,.84,.085),c,.016)


def bottle(p,w,c):
    with at(p,scale=w):
        for z,r,h,col in ((0,.21,.62,c),(.04,.225,.065,steel),(.49,.222,.058,steel),
                          (.6,.13,.088,brass),(.67,.09,.088,iron),(.75,.115,.047,GOLD)):
            rod((0,0,z),(0,0,z+h),r,col,12)
        box((0,-.21,.28),(.22,.04,.12),BONE,.016)
        box((0,-.235,.28),(.091,.023,.076),c)


def shade(kind):
    color=[paint,'ce8b23','743264',trim][kind]
    for s in (-1,1):
        x=s*2.98
        box((x,.6,2.1),(.139,.16,4.25),iron,.02)
        for j in range(10):
            box((x,.6,.45*j+.11),(.17,.19,.055),brass if j%3==0 else trim,.01)
        beam((s*2.4,.6,1),(x,.6,2.1),.1,steel)
        beam((x,.6,4.15),(x,-.96,3.91),.1,steel)
        cable((x,-.93,3.89),(x*1.69,1.7,0),.23)
        if kind!=0:
            for i in range(3):
                a=.37+i*.38
                z=[2.77,3.37,3.01][i]
                rod((x,.6-a,4.14-.15*a),(x,.6-a,z),.016,iron)
                box((x,.6-a,z),(.209,.18,.32),color,.032)
                box((x,.5-a,z),(.128,.037,.217),YELLOW if i%2==0 else light,.018)
    if kind in (0,2):
        for i in range(-6,7):
            x=.484*i
            z=4.02-.18*cos(i*.24)
            if kind==2 and abs(i)<4:
                continue
            c=color if kind==2 or i%3 else BONE
            box((x,.39,z+.24),(.486,2.44,.05),c,.01,(.18,.0,0))
            box((x,-.8,z-.1),(.478,.053,.26+.03*sin(i*34)),c,.01)
            box((x,-.831,z-.18),(.461,.022,.04),GOLD)
    for s in (-1,1):
        x=s*2.96
        beam((x,.69,4.2),(x*.581,.69,4.2),.105,steel)
        beam((x,.69,3.59),(x*.794,.69,4.2),.075,brass)
        for j in range(4):
            p=(s*(2.86-j*.281),.49,3.72+.177*cos(j*3+kind))
            cable((p[0],.6,4.21),p,.035)
            if j%2:
                ring((p[0],.49,p[2]-.143),(0,1,0),.133,.026,brass,22)
                box((p[0],.49,p[2]-.285),(.104,.134,.077),BONE,.017)
            else:
                box(p,(.135,.06,.231),color,.018,(0,.11*j,.1*j))
                box((p[0],.49,p[2]-.115),(.152,.101,.059),brass,.015)
                for i in range(3):
                    box((p[0]+(i-1)*.052,.49,p[2]-.201),(.032,.059,.173-.047*i),BONE)


def rack(kind):
    # Shady pricing. The metal clips on the right hide the last few tallies.
    color=[paint,GOLD,'743264',trim][kind]
    with at((1.57,-.956,.651),(0,-.089,.123)):
        box((0,0,0),(.794,.073,.591),color,.045)
        box((0,-.046,0),(.734,.04,.482),NAVY,.029)
        for j in range(3):
            for i in range(3+j):
                box((-.274+i*.103,-.076,.129-j*.128),(.031,.032,.093),BONE,.005,(0,.264,0))
        for j in range(2):
            box((.184+j*.113,-.081,.071),(.095,.052,.456),brass,.018)
            box((.184+j*.113,-.124,.132),(.056,.037,.141),iron,.009)
    for j in range(3):
        cable((-1.599,-.81,.928),(-.25-.19*j,-.914,.716),.331+.104*j,.018,iron if j!=1 else color)
    # Loose wheels and spare parts. Each dealer carries a different lot.
    with at((2.338,-1.533,.402),(.15,.12,.367),.907):
        for i in range(2):
            rod((0,.244*i,0),(0,.244*i-.21,0),.408,iron if kind!=2 else brass,24)
            for j in range(24):
                a=2*pi*j/24
                box((.407*sin(a),.244*i-.112,.407*cos(a)),(.096,.236,.077),NAVY,.012,(0,a,.085))
        disk((0,-.232,0),.306,brass)
        disk((0,-.282,0),.255,NAVY)
        for j in range(8):
            a=pi*j*.25
            stripe((0,-.332,0),(.26*sin(a),-.332,.26*cos(a)),.039,steel)
        disk((0,-.358,0),.103,color)
        disk((0,-.408,0),.054,BONE)
    # A luminous module in a brass shipping cage.
    with at((.142,-.684,1.084),(0,0,-.24),.79 if kind==2 else 1):
        for h in (0,.306):
            box((0,0,h),(.367,.323,.048),brass,.008)
            box((0,0,h+.023),(.285,.286,.082),iron,.016)
        for s in (-1,1):
            box((s*.12,-.131,.161),(.043,.054,.279),GOLD,.006)
        box((0,0,.162),(.252,.216,.219),[CYAN,CYAN,YELLOW,YELLOW][kind],.027)
        disk((0,-.125,.16),.071,iron)
        disk((0,-.167,.16),.032,GOLD)


def stand(kind):
    rng=Random(455+kind)
    color=[paint,GOLD,'743264',trim][kind]
    shade(kind)
    box((0,-.36,.51),(5.35,.83,.98),iron,.017)
    for j in range(-4,5):
        x=j*.59
        box((x,-.801,.527),(.57,.06,.796),color if j%3 else trim,.014)
        box((x,-.841,.526),(.47,.02,.63),HIDE if kind<2 else NAVY)
        for i in range(3):
            d=.126 if (j*3+i*4)%7==1 else .024
            box((x,-.851-d*.5,.31+.2*i),(.39,d+.02,.144),steel,.006)
            box((x,-.877-d,.31+.2*i),(.15,.023,.052),brass,.008)
            if j%2:
                box((x-.129,-.874-d,.31+.2*i),(.072,.011,.047),BONE)
    for z in (.1,.96):
        box((0,-.37,z),(5.59,1.017,.138),steel,.02)
        box((0,-.884,z),(5.45,.035,.067),brass)
    box((0,-.34,1.025),(5.65,1.15,.091),HIDE,.012)
    box((-.08,-.94,.88),(1.37,.04,.33),iron,.015)
    for j in range(8):
        box((-.59+j*.144,-.977,.88),(.046,.035,.174),GOLD if j<7 else ORANGE,0,(0,.31,0))
    for side in (-1,1):
        for i in range(4):
            x=side*(2.48+.48*i)
            y=-.96+i*.3
            w=rng.uniform(.51,.92)
            for j in range(1+(i+side+kind)%3):
                crate((x,y,j*.78*w),w,rng.choice((paint,trim,steel,brass)),rng.uniform(-.28,.28))
        for i in range(5):
            x=side*rng.uniform(1.95,2.63)
            y=rng.uniform(-.63,-.07)
            bottle((x,y,1.074),rng.uniform(.45,1.1),rng.choice((BONE,trim,paint,brass)))
        crate((side*2.13,-.174,1.07),.63,color,side*.18)
    for i in range(16):
        x=rng.uniform(-1.5,1.5)
        y=rng.uniform(-.806,-.23)
        if abs(x-.142)<.269:
            continue
        with at((x,y,1.089),(0,0,y*2)):
            for h in range(rng.randrange(1,5)):
                rod((0,0,h*.036),(0,0,.036+h*.036),.089,GOLD,8)
    rack(kind)
    box((.04,.68,1.35),(2.05,.95,1.67),NAVY,.22)


def underbite():
    jade,skin,lip='206066','539991','90b5a3'
    pill((0,.54,1.92),(2.57,1.49,1.9),HIDE)
    for s in (-1,1):
        pill((1.24*s,.4,2.12),(.98,.98,1.12),RUST)
        box((1.28*s,.27,2.4),(.93,1.1,.49),paint,.102,(0,.23*s,0))
        stripe((1.41*s,.36,2.19),(1.76*s,.16,1.45),.54,RUST)
        stripe((1.76*s,.16,1.45),(1.29*s,-.78,1.33),.51,jade)
        pill((1.63*s,-.29,1.4),(.69,.55,.61),brass)
        finger((1.29*s,-.78,1.31),s,skin,1.3)
        for j in range(5):
            box((s*(.38+j*.208),-.243,1.531+.074*j),(.166,.159,.292),brass,.026,(0,-.29*s,0))
    with at((0,.15,2.51),(.06,.03,-.18)):
        pill((0,0,.22),(2.33,1.42,1.15),jade)
        pill((0,-.33,.19),(2.09,1.32,.96),skin)
        for s in (-1,1):
            for i in range(3):
                with at((s*(1.012-i*.079),-.16,.31-i*.195),(0,-s*(.44-.24*i),0)):
                    box((.31*s,0,0),(.71,.44,.198),jade,.051)
                    box((.62*s,0,0),(.13,.46,.197),GOLD,.026)
            with at((s*.709,-.62,.493),(0,-.18*s,0)):
                pill((0,0,0),(.719,.72,.749),jade)
                eye((0,-.325,-.015),.238,YELLOW,0,True)
                box((0,-.35,.155),(.684,.281,.185),skin,.054)
                for j in range(3):
                    box((s*(.29-j*.097),-.184,.257+j*.037),(.094,.226,.12),lip,.033)
        pill((0,-.79,.067),(1.95,.73,.466),skin)
        for s in (-1,1):
            for i in range(2):
                box((s*(.162+i*.139),-1.146,.16),(.087,.084,.126-i*.027),NAVY,.03,(0,.32*s,0))
        box((0,-.855,-.13),(1.954,.71,.241),soot,.07,(0,-.044,0))
        for i in range(11):
            box((-.738+i*.145,-1.2,-.062+.024*sin(i)),(.12,.063,.096+.04*sin(i)),brass if i==4 else BONE,.018)
        pill((0,-.756,-.321),(2.101,1.117,.414),lip)
        pill((0,-.538,-.497),(1.74,.971,.294),jade)
        for s in (-1,1):
            stripe((.761*s,-1.172,-.323),(.84*s,-1.311,.003),.213,BONE)
            stripe((.84*s,-1.311,-.025),(.92*s,-1.284,.187 if s==1 else .097),.133,GOLD if s==1 else BONE)
            for i in range(3):
                box((s*(.56-i*.14),-1.306,-.369),(.086,.032,.179-i*.025),jade,.015)
        ring((0,-1.213,.005),(0,1,0),.133,.028,GOLD,24)


def snip():
    yellow,amber='f08f13','9b4a1d'
    pill((0,.56,1.89),(1.18,.97,1.78),NAVY)
    for j in range(6):
        box((0,.032,1.32+j*.204),(.56+.129*j,.37,.212),amber if j<4 else yellow,.048)
        box((0,-.174,1.32+j*.204),(.33,.044,.156),iron,.018)
    for s in (-1,1):
        for i in range(2):
            a=(s*.44,.27,1.62+.661*i)
            b=(s*(1.46+i*.49),.205,1.19+i*.72)
            c=(s*(.56+i*.92),-.577,1.241+(1.39 if s>0 else .663)*i)
            stripe(a,b,.217,NAVY)
            stripe(b,c,.21,steel)
            for joint in (a,b,c):
                pill(joint,(.278,.27,.259),amber)
                disk((joint[0],joint[1]-.113,joint[2]),.099,brass)
            stripe(V(a).lerp(V(b),.11),V(a).lerp(V(b),.72),.36,yellow)
            stripe(V(b).lerp(V(c),.061),V(b).lerp(V(c),.758),.291,yellow)
            for j in range(3):
                q=V(b).lerp(V(c),.205+.159*j)
                stripe(q,q+V((-.149*s,-.08,.14)),.067,BONE)
                stripe(q,V(b).lerp(V(c),.25+.159*j),.307,brass if j!=1 else NAVY)
            if i:
                for side in (-1,1):
                    q=V(c)+V((s*side*.15,-.035,.251))
                    stripe(c,q,.119,amber)
                    stripe(q,q+V((-side*s*.11,-.049,.147)),.063,BONE)
                disk((c[0],c[1]-.05,c[2]+.218),.085,CYAN)
            else:
                finger(c,s,yellow,.81)
    with at((0,-.226,2.839),(.15,.19,-.13)):
        for i in range(5):
            z=-.33+i*.167
            box((0,0,z),(.41+.25*i,.77+.064*i,.308),amber if i<3 else yellow,.075)
        for s in (-1,1):
            for i in range(3):
                a=(s*(.254+.122*i),.118,.309)
                b=(s*(.54+.196*i),.165,.997-.216*i)
                stripe(a,b,.139,yellow if i!=1 else BONE)
                stripe(b,V(b)+V((.074*s,0,.203-.061*i)),.076,amber)
            pill((s*.499,-.415,.127),(.59,.566,.55),iron)
            eye((s*.488,-.68,.132),.211,CYAN)
            eye((s*.229,-.621,-.131),.118,CYAN)
            stripe((s*.38,-.361,-.158),(s*.286,-.627,-.542),.136,amber)
            stripe((s*.286,-.627,-.542),(s*.06,-.704,-.397),.087,BONE)
            stripe((s*.26,-.735,.26),(s*.827,-.697,.449),.124,GOLD)
        stripe((0,-.21,.44),(0,-.764,-.13),.153,BONE)
        box((0,-.575,-.29),(.208,.11,.11),RUST,.029)


def tassel():
    purple,lilac,ruby='592849','af456c','ca4565'
    for i in range(10):
        z=1.61+.22*i
        r=(1.39,1.34,1.27,1.35,1.32,1.23,1.09,.91,.65,.363)[i]
        box((.049*i,.427+i*.032,z),(r*2,1.46-(i*.038),.445),purple if i%3 else '7a3254',.095)
    for s in (-1,1):
        for i in range(3):
            outer=1.27+.216*i
            base=(.83*s,.07,2.029+.211*i)
            points=[base,(outer*s,-.146,1.62+.254*i),(s*(outer+.213),-.671,1.32+.162*i)]
            if i==0:
                points += [(s*1.23,-1.014,1.223),(s*.907,-1.117,.809),(s*.735,-1.149,.893),
                           (s*.723,-1.171,1.096)]
            elif i==1:
                points += [(s*.986,-.856,1.329),(s*.577,-.807,1.209),(s*.212,-.678,1.33)]
            else:
                rise=.137*s
                points += [(s*2.11,-.677,2.014),(s*2.137,-.73,2.484+rise),(s*1.889,-.75,2.649+rise),
                           (s*1.733,-.772,2.518+rise),(s*1.821,-.802,2.361+rise)]
                disk((s*1.965,-.801,2.417+rise),.11,GOLD)
            curve(points,[.455,.365,.295,.231,.191,.134,.09],(purple,lilac,ruby,lilac))
            for j,p in enumerate(points[1:-1]):
                disk((p[0],p[1]-.09-.11/(j+1),p[2]),.074/(1+j*.17),BONE)
        for j in range(5):
            box((s*(1.23-.06*j)+.14,-.169,2.51+.155*j),(.33,.42,.298),ruby if j%2 else GOLD,.052)
    with at((-.082,-.345,2.58),(0,-.125,-.117)):
        pill((0,0,.033),(2.12,.959,1.368),purple)
        for i in range(7):
            box((0,-.265,-.233+i*.086),(1.301+.076*i,.556,.305),NAVY,.092)
        for s in (-1,1):
            eye((s*.429,-.62,.086),.237,ORANGE,-s*.254,True)
            box((s*.52,-.62,.267),(.874,.209,.217),lilac,.045,(0,-.233*s,0))
            for i in range(3):
                x=s*(.13+.223*i)
                points=[(x,-.524,-.152),(x,-.756,-.34),(x*.811,-.718,-.711+.1*i),
                        (x*.773,-.864,-.91+.18*i)]
                curve(points,[.248,.204,.149],(lilac,purple,ruby))
                disk((x,-.88,-.34),.061,GOLD)
        for i in range(5):
            ring((-.721+i*.368,-.662,.451+.092*sin(i*.81)),(0,1,0),.122,.029,brass,16)
        box((0,-.625,.422),(.225,.211,.225),GOLD,.02,(0,.78,0))
        disk((0,-.748,.435),.082,CYAN)


def double():
    pill((0,.51,1.682),(2.609,1.462,1.437),NAVY)
    for s in (-1,1):
        with at((s*1.08,.217,1.873),(0,.28*s,0)):
            for i in range(6):
                box((s*i*.104,0,.22-i*.123),(.832,.848,.449),trim if i%2 else '215078',.092)
                box((s*i*.104,-.44,.131-i*.123),(.655,.05,.096),BONE,.022)
        finger((s*.822,-.724,1.28),s,'55636c',1.093)
        stripe((s*1.634,.127,1.529),(s*.827,-.65,1.294),.346,steel)
        points=[(s*.345,.31,2.116),(s*.678,.414,2.544),(s*.924,.314,2.859+s*.2),
                (s*.787,-.036,3.113+s*.243)]
        curve(points,[.538,.442,.4],('875452',RUST,'bf6150'))
        for j in range(4):
            q=V(points[0]).lerp(V(points[1]),.081+.195*j)
            box(q,(.668-j*.061,.655,.119),BONE if j%2 else brass,.032,(0,-.377*s,0))
        with at(points[-1],(.104,-s*.167,-s*.537-.21)):
            pill((0,0,0),(.83,.944,.782),BONE)
            for i in range(5):
                a=((i-2)*.112,.159,.27)
                b=((i-2)*.271,.575,.714-.147*abs(i-2))
                stripe(a,b,.159,BONE)
                stripe(b,V(b)+V((0,.123,.109)),.119,paint)
            for j in (-1,1):
                eye((j*.251,-.439,.043),.147,CYAN,-j*.22,True)
                box((j*.272,-.46,.162),(.451,.177,.135),BONE,.042,(0,-j*.338,0))
            pill((0,-.522,-.111),(.346,.407,.216),brass)
            box((0,-.793,-.164),(.261,.314,.198),GOLD,.046,(.274,0,0))
            stripe((0,-.902,-.154),(0,-1.001,-.402),.139,RUST)
            stripe((0,-.419,-.234),(0,-.818,-.293),.178,brass)
            for j in (-1,1):
                for i in range(3):
                    stripe((j*.275,-.133+i*.103,-.119),(j*.42,.174+i*.148,-.459),.168,BONE)
    for j in range(5):
        box((0,-.361,1.468+.123*j),(.396+.202*j,.194,.12),brass if j%2==0 else BONE,.026)
    disk((0,-.499,1.77),.208,iron)
    disk((0,-.554,1.77),.163,GOLD)
    disk((0,-.619,1.77),.083,beacon)


def build(variant=0):
    roadside()
    stand(variant)
    (underbite,snip,tassel,double)[variant]()
