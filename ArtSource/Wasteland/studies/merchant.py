"""Four roadside shops big enough for a solitary titan.

Run tools/pv merchant --variant 0 --views 1 2 for the counter and approach.
Variants 0–3 are Underbite, Snip, Tassel and Double Take respectively.
"""
from math import sin, cos, pi
from random import Random
from studio import at, beam, box, rod, ring, cable, V, wheel, hose, iron, brass, trim, steel, paint, light, beacon, soot
import crew, strata

# Camera, sun and horizon shift to suit each roadside silhouette.
SHOTS = [
    (((2.78,-9.93,1.71),(-.05,-.12,2.14),37),(-.835,-.571,.47),('ffc58d','2274c1','ffeec7')),
    (((-2.47,-10.71,1.61),(.11,0,2.17),37),(.9,-.471,.537),('bee6ec','3541ac','ffe6be')),
    (((2.04,-10.11,1.44),(0,-.18,2.06),36),(-.93,-.379,.425),('ffa178','564e9e','ffddb3')),
    (((-3.22,-10.48,1.54),(-.15,0,2.07),37),(.93,-.592,.38),('ffce92','2479aa','fff3bc'))]
CLOSE = [
    ((-.432,-4.236,.275),(-.05,-.218,1.627),17.5),
    ((1.248,-4.45,.274),(0,-.346,1.623),18),
    ((-.762,-4.234,.291),(0,-.472,1.613),17.5),
    ((-1.247,-4.252,.589),(.03,-.316,1.780),18)]
VIEWS = [CLOSE[0],SHOTS[0][0]]
DESIGN = {'walk': 0.0}
FOG = 49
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
    # The counter sits well below eye level. Keep the top lid anchored
    # while the gaze sweeps through the lower part of each socket.
    u=DESIGN['walk']
    dx=.445*u
    dz=-.305+.105*u*u
    with at(p,(.25,roll,0),r):
        disk((0,0,0),1.08,soot,.19)
        disk((0,-.19,0),.91,glow,.07)
        disk((dx,-.27,dz),.445,iron,.04)
        disk((dx-.165,-.32,dz+.146),.119,light,.03)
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
                    for u in (-.059,0,.059):
                        disk((u,-.347,-.061),.013,NAVY,.006)
                if j==-1:
                    box((.024,-.349,-.139),(.013,.006,.118),'b3876d',0,(0,.261,0))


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


def horn(points,thickness,colors):
    for i,(a,b) in enumerate(zip(points,points[1:])):
        width=thickness[i]
        stripe(a,b,width,colors[i%len(colors)])
        if i:
            pill(a,(width,width,width),colors[i%len(colors)])


def underbite():
    jade,skin,lip='206066','539991','90b5a3'
    pill((0,.54,1.92),(2.57,1.49,1.9),HIDE)
    for s in (-1,1):
        pill((1.24*s,.4,2.12),(.98,.98,1.12),RUST)
        box((1.28*s,.27,2.4),(.93,1.1,.49),paint,.102,(0,.23*s,0))
        stripe((1.41*s,.36,2.19),(1.76*s,.16,1.45),.54,RUST)
        stripe((1.76*s,.16,1.45),(1.29*s,-.78,1.33),.51,jade)
        pill((1.63*s,-.29,1.4),(.69,.55,.61),brass)
        if s>0:
            # A full wheel fits on his index finger.
            finger((1.317,-1.059,1.517),s,skin,1.27)
            stripe((1.254,-.639,1.384),(1.312,-1.077,1.522),.513,jade)
            with at((1.311,-1.458,1.081),(.111,0,-1.396),.481):
                wheel()
        else:
            finger((1.29*s,-.78,1.31),s,skin,1.3)
        for j in range(9):
            with at((s*(.127+j*.151),-.412,1.443+.043*j+.006*j*j),(0,-.37*s,0)):
                if j%2:
                    box((0,0,0),(.266,.101,.087),GOLD,.023)
                else:
                    ring((0,0,0),(0,1,0),.145,.044,brass,12)
        for j in range(3):
            box((s*1.53,-.289,2.521-j*.102),(.449,.057,.045),BONE,.006,(0,.168*s,0))
        box((s*1.589,-.684,1.559),(.317,.104,.135),iron,.014,(0,-.29*s,0))
        for i in range(4):
            disk((s*(1.472+.068*i),-.739,1.535+.021*i),.017,GOLD)
    disk((0,-.522,1.38),.212,brass)
    disk((0,-.582,1.38),.154,NAVY)
    for j in range(3):
        box((-.07+j*.07,-.65,1.38),(.039,.038,.171),GOLD,.009,(0,.34,0))
    with at((0,.15,2.51),(.245,.03,-.035)):
        pill((0,0,.22),(2.33,1.42,1.15),jade)
        pill((0,-.33,.19),(2.09,1.32,.96),skin)
        for s in (-1,1):
            # Mineral horns and a metal repair around the left horn.
            points=[(.613*s,-.341,.468),(1.069*s,-.529,.668),(1.231*s,-.634,1.005),
                    (1.267*s,-.637,1.324),(1.181*s,-.626,1.584)]
            horn(points,[.458,.337,.217,.123],[jade,skin,lip,BONE])
            for f in (.13,.37,.57):
                stripe(V(points[1]).lerp(V(points[2]),f),
                       V(points[1]).lerp(V(points[2]),f+.153),.373,brass if s<0 else jade)
            for i in range(4):
                with at((s*(1.012-i*.079),-.16,.31-i*.195),(0,-s*(.44-.24*i),0)):
                    box((.31*s,0,0),(.71,.44,.198),jade,.051)
                    box((.62*s,0,0),(.13,.46,.197),GOLD,.026)
            with at((s*.709,-.62,.493),(0,-.18*s,0)):
                pill((0,0,0),(.719,.72,.749),jade)
                eye((0,-.325,-.015),.238,YELLOW,0,True)
                box((0,-.35,.155),(.684,.281,.185),skin,.054)
                for j in range(3):
                    box((s*(.29-j*.097),-.184,.257+j*.037),(.094,.226,.12),lip,.033)
        for j in range(-3,4):
            with at((j*.169,-.31,.742-.025*abs(j)),(.294,0,.063*j)):
                box((0,0,0),(.163,.873,.213),jade if j%2 else skin,.054)
                box((0,-.431,-.022),(.139,.076,.115),lip,.026)
        pill((0,-.79,.067),(1.95,.73,.466),skin)
        for s in (-1,1):
            for j in range(7):
                x=.447+.063*j
                y=-1.156+max(0,x-.789)*.29
                disk((s*x,y,.182+.032*sin(j*1.7)),.014+.012*(j%3),jade,.009)
        for s in (-1,1):
            for i in range(2):
                box((s*(.162+i*.139),-1.146,.16),(.087,.084,.126-i*.027),NAVY,.03,(0,.32*s,0))
        box((0,-.855,-.13),(1.954,.71,.241),soot,.07,(0,-.044,0))
        for i in range(11):
            box((-.738+i*.145,-1.2,-.062+.024*sin(i)),(.12,.063,.096+.04*sin(i)),brass if i==4 else BONE,.018)
        pill((0,-.756,-.321),(2.101,1.117,.414),lip)
        pill((0,-.538,-.497),(1.74,.971,.294),jade)
        for s in (-1,1):
            horn([(.729*s,-1.172,-.323),(.896*s,-1.364,-.087),
                  (.982*s,-1.38,.077),(.978*s,-1.361,.273),(.933*s,-1.315,.365)],
                 [.225,.183,.128,.067],[lip,BONE,GOLD,BONE] if s==1 else [brass,GOLD,BONE,BONE])
            for i in range(3):
                box((s*(.56-i*.14),-1.306,-.369),(.086,.032,.179-i*.025),jade,.015)
        ring((0,-1.213,.005),(0,1,0),.133,.028,GOLD,24)
        for i in range(-4,5):
            box((i*.141,-.977,-.641),(.103,.34,.113),jade if i%2 else skin,.026,(.147,.02*i,0))
            if i%2:
                box((i*.141,-1.09,-.688),(.087,.147,.086),lip,.019)


def snip():
    yellow,amber='ffa327','ad5121'
    pill((0,.56,1.54),(1.219,1.15,1.873),NAVY)
    # Folded wing covers, riveted fly lenses and two forearms free to deal.
    for s in (-1,1):
        for i in range(5):
            a=(s*(.18+i*.08),.363,2.449-i*.089)
            b=(s*(.816+i*.163),.601,3.542-i*.169)
            stripe(a,b,.249 if i<3 else .177,'9c5329')
            stripe(V(b).lerp(V(a),.171),b,.201,BONE)
            stripe(b,V(b)+V((s*.047,.054,.139)),.094,amber)
            x=.487+.154*i
            box((s*x,.464,1.782-i*.112),(.384,.382,.913),'584033' if i%2 else amber,
                .076,(.127,.287*s,0))
    for j in range(6):
        box((0,.032,1.32+j*.204),(.56+.129*j,.37,.212),amber if j<4 else yellow,.048)
        box((0,-.174,1.32+j*.204),(.33,.044,.156),iron,.018)
        for s in (-1,1):
            box((s*(.237+.034*j),-.145,1.32+j*.204),(.051,.041,.115),brass,.009,(0,-s*.342,0))
            if j!=5:
                disk((s*.097,-.196,1.32+j*.204),.021,trim if j%2 else brass,.016)
        box((0,-.199,1.32+j*.204),(.049,.019,.066),CYAN if j<2 else trim,.006)
    for s in (-1,1):
        for i in range(2):
            a=(s*.44,.27,1.62+.661*i)
            b=(s*(1.46+i*.49),.205,1.19+i*.72)
            c=(s*(.56+i*.92),-.577,1.241+(1.39 if s>0 else .663)*i)
            if i and s<0:
                c=(-.987,-1.079,1.626)
            stripe(a,b,.217,NAVY)
            stripe(b,c,.21,steel)
            for joint in (a,b,c):
                pill(joint,(.278,.27,.259),amber)
                disk((joint[0],joint[1]-.113,joint[2]),.099,brass)
            stripe(V(a).lerp(V(b),.11),V(a).lerp(V(b),.72),.36,yellow)
            for t in (.212,.268,.624):
                stripe(V(a).lerp(V(b),t),V(a).lerp(V(b),t+.027),.371,brass if t<.25 else amber)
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
                disk((c[0],c[1]-.05,c[2]+.218),.096,CYAN)
                for j in range(3):
                    stripe(V(a).lerp(V(b),.145+.181*j),V(a).lerp(V(b),.175+.181*j),.371,amber)
                    p=V(a).lerp(V(b),.151+.117*j)
                    stripe(p,p+V((.134*s,.057,.269)),.118,amber)
            else:
                if s<0:
                    finger(c,s,yellow,.81)
                else:
                    # The lower pair of arms sort the small stock.
                    stripe(c,(.476,-1.146,1.121),.156,amber)
                    for d in (-1,1):
                        q=(.476+.126*d,-1.221,.919)
                        stripe((.476,-1.146,1.121),q,.094,yellow)
                        stripe(q,(.476+.059*d,-1.246,.826),.046,BONE)
                    bottle((.476,-1.226,.602),.33,trim)
                    for h in (.654,.739):
                        rod((.476,-1.226,h),(.476,-1.226,h+.031),.075,CYAN,12)
    with at((0,-.226,2.839),(.29,.115,.035)):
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
            ring((s*.488,-.718,.132),(0,1,0),.253,.023,steel,20)
            for j in range(7):
                disk((s*(.488+.252*cos(pi*j/6)),-.743,.132-.252*sin(pi*j/6)),.021,GOLD)
            for j in range(4):
                x=s*(.443+.079*j)
                stripe((x,-.471,-.063),(x+.156*s,-.671,-.363+j*.057),.063,amber)
            for j in range(3):
                a=(s*(.195+.084*j),-.364,.398)
                stripe(a,V(a)+V((s*.07,-.183,-.036)),.074,BONE)
            stripe((s*.38,-.361,-.158),(s*.286,-.627,-.542),.136,amber)
            stripe((s*.286,-.627,-.542),(s*.06,-.704,-.397),.087,BONE)
            stripe((s*.26,-.735,.26),(s*.827,-.697,.449),.124,GOLD)
        stripe((0,-.21,.44),(0,-.764,-.13),.153,BONE)
        box((0,-.575,-.29),(.208,.11,.11),RUST,.029)


def tassel():
    purple,lilac,ruby='592849','af456c','ca4565'
    pill((0,.213,1.071),(2.671,1.473,1.213),purple)
    pill((0,.482,.514),(2.695,1.641,.841),purple)
    for s in (-1,1):
        # Outer limbs grip the top rail and reach all the way into the till.
        points=[(1.214*s,.19,1.899),(2.087*s,.147,2.534),(2.538*s,.172,2.459),
                (2.771*s,-.177,1.978),(2.621*s,-.892,1.596),(2.08*s,-1.398,1.326),
                (1.731*s,-1.556,.923),(1.587*s,-1.843,.647),(1.286*s,-1.913,.579),
                (1.154*s,-1.877,.742),(1.314*s,-1.887,.881)]
        curve(points,[.528,.434,.376,.327,.297,.255,.187,.144,.107,.078],[purple,ruby,lilac])
        for j,(a,b) in enumerate(zip(points,points[1:])):
            for w in (.25,.68):
                r=.066-j*.005
                x,y,z=V(a).lerp(V(b),w)
                disk((x,y-r*3.11,z),r,'ffb980',.015)
                disk((x,y-r*3.11-.018,z),r*.51,purple,.011)
        for i in range(8):
            x=.431+i*.127
            y=.746+i*.013
            z=3.532-.135*i
            horn([(s*x,y,z-.499),(s*(x+.212),y+.271,z),(s*(x+.119),y+.296,z+.194)],
                 [.253,.103],[ruby,brass])
    for s in (-1,1):
        for i in range(6):
            x=.121+.172*i
            z=1.233+.023*i+.013*i*i
            box((x*s,-.402,z),(.149,.169,.284),lilac if i%2 else ruby,.038,(0,-s*.434,0))
            rod((x*s,-.491,z),(x*s,-.517,z),.053,GOLD,8)
            box(((1.01+.061*i)*s,-.279,2.49-.127*i),(.327,.179,.137),ruby,.036,(0,-s*.424,0))
        for i in range(4):
            a=(.684*s,.377,2.471+.143*i)
            b=((1.047+.146*i)*s,.462,3.196+.011*i)
            c=((1.162+.157*i)*s,.274,3.514-.009*i)
            horn([a,b,c],[.226,.085],[purple,ruby])
            disk((c[0],.216,c[2]),.058,GOLD,.02)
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
                points += [(s*1.264,-1.318,1.283),(s*1.13,-1.701,.933),
                           (s*1.062,-1.877,.711),(s*.997,-1.911,.567),(s*.862,-1.913,.66)]
                disk((s*.939,-2.009,.597),.075,GOLD)
                disk((s*.939,-2.05,.597),.047,brass,.01)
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
    with at((-.082,-.345,2.58),(.22,-.105,-.014)):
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
            pos=(-.721+i*.368,-.662,.451+.092*sin(i*.81))
            rod((pos[0],-.283,pos[2]-.077),pos,.123,purple,12)
            stripe((pos[0],-.626,.171),pos,.116,brass)
            ring(pos,(0,1,0),.122,.029,brass,16)
            disk(pos,.076,ORANGE)
        box((0,-.625,.422),(.225,.211,.225),GOLD,.02,(0,.78,0))
        disk((0,-.748,.435),.082,CYAN)


def double():
    pill((0,.51,1.682),(2.609,1.462,1.437),NAVY)
    for s in (-1,1):
        for j in range(9):
            a=(.859*s,.739,1.598+.044*j)
            b=((1.43+.157*j)*s,1.363,3.439-.103*j)
            end=V(b)+V((.316*s,.17,.438-.036*j))
            stripe(a,b,.299,'245578' if j%2 else trim)
            stripe(V(a).lerp(V(b),.731),b,.307,'3a6881')
            stripe(b,end,.231,BONE)
            stripe(end,end+V((.064*s,.053,.159)),.147,paint)
        with at((s*1.08,.217,1.873),(0,.28*s,0)):
            for i in range(6):
                box((s*i*.104,0,.22-i*.123),(.832,.848,.449),trim if i%2 else '215078',.092)
                box((s*i*.104,-.44,.131-i*.123),(.655,.05,.096),BONE,.022)
        finger((s*.822,-.724,1.28),s,'55636c',1.093)
        stripe((s*1.634,.127,1.529),(s*.827,-.65,1.294),.346,steel)
        points=[(s*.345,.31,2.116),(s*.678,.414,2.544),(s*.924,.314,2.859+s*.2),
                (s*.787,-.036,3.113+s*.243)]
        if s<0:
            points=[(-.375,.227,2.116),(-.918,.21,2.306),(-.993,-.174,2.504),
                    (-.727,-.711,2.429)]
        curve(points,[.538,.442,.4],('875452',RUST,'bf6150'))
        for j in range(4):
            q=V(points[0]).lerp(V(points[1]),.081+.195*j)
            box(q,(.668-j*.061,.655,.119),BONE if j%2 else brass,.032,(0,-.377*s,0))
        with at(points[-1],(.388 if s<0 else .317,-s*.167,-s*.399-.132)):
            pill((0,0,0),(.939,.944,.861),BONE)
            for j in range(5):
                box((.108*(j-2),-.036,.439-.047*abs(j-2)),(.096,.693,.118),
                    GOLD if j==2 else 'e3b686',.026,(.178,0,0))
            for i in range(5):
                a=((i-2)*.112,.159,.27)
                b=((i-2)*.271,.575,.714-.147*abs(i-2))
                stripe(a,b,.159,BONE)
                stripe(b,V(b)+V((0,.123,.109)),.119,paint)
            for j in (-1,1):
                for i in range(4):
                    x=(.337+.011*i)*j
                    z=-.118-.053*i
                    box((x,-.406,z),(.103,.061,.037),brass if i%2 else BONE,.008,(0,j*.261,0))
                eye((j*.251,-.439,.043),.147,CYAN,-j*.22,True)
                box((j*.272,-.46,.162),(.451,.177,.135),BONE,.042,(0,-j*.338,0))
            pill((0,-.522,-.111),(.346,.407,.216),brass)
            box((0,-.793,-.164),(.261,.314,.198),GOLD,.046,(.274,0,0))
            stripe((0,-.902,-.154),(0,-1.001,-.402),.139,RUST)
            stripe((0,-.419,-.234),(0,-.818,-.293),.178,brass)
            for j in (-1,1):
                for i in range(5):
                    a=(j*.275,-.133+i*.103,-.119)
                    b=(j*(.483+.028*i),.104+i*.131,-.529+.039*i)
                    stripe(a,b,.147,BONE)
                    stripe(b,V(b)+V((j*.021,.081,-.098)),.101,brass if i%2 else paint)
    for j in range(5):
        box((0,-.361,1.468+.123*j),(.396+.202*j,.194,.12),brass if j%2==0 else BONE,.026)
    disk((0,-.499,1.77),.208,iron)
    disk((0,-.554,1.77),.163,GOLD)
    disk((0,-.619,1.77),.083,beacon)


def roadside(k):
    rng=Random(992+k)
    box((0,0,-.24),(170,170,.47),'ad825d')
    # A route wide enough to pull in. Keep a band of sky behind each face.
    for i in range(420):
        x,y=rng.uniform(-7,7),rng.uniform(-5,5)
        a=rng.uniform(.01,.071)
        box((x,y,0),(a,a*.73,.46*a),rng.choice(('9b6745','e3b686','ad825d','574843')),0,(0,0,x))
    for side in (-1,1):
        for i in range(5):
            x,y=side*rng.uniform(9,22),rng.uniform(10,26)
            width,height=rng.uniform(4,9),rng.uniform(2.2,7.7)
            strata.butte(x+side*5,y,-.53,width,height)
        for i in range(11):
            x,y=side*rng.uniform(4.4,7),rng.uniform(3.1,7)
            for j in range(4):
                box((x+j*.052,y,j*.14),(.85-j*.2,.72,.169),'9b6745')
    for i in range(5):
        x=(-1 if i%2 else 1)*rng.uniform(1.57,3.62)
        y=rng.uniform(-2.4,-1.96)
        hose([(x+.5*sin(.43*j+i),y+.474*cos(.35*j+i),.009) for j in range(11)],.013,iron)


def customer(x,y,z=0,step=0):
    # Face the seller continuously when crossing the centreline.
    with at((x,y,z),(0,.025*sin(3*pi*step),pi+.52*x),.265):
        crew.suit(side_step=step)


def tasklamp(p,w,lightcolor=YELLOW,roll=0):
    # Banks of open work lights, aimed at the goods.
    with at(p,(.33,roll,0),w):
        box((0,0,0),(1.019,.273,.354),NAVY,.039)
        box((0,-.146,0),(.918,.079,.277),brass,.017)
        box((0,-.191,0),(.864,.022,.203),ORANGE if lightcolor!=CYAN else trim)
        for j in range(4):
            box((-.316+j*.211,-.203,0),(.179,.049,.158),lightcolor,.016)
            box((-.316+j*.211,-.23,0),(.158,.013,.076),light,.003)
        for sign in (-1,1):
            box((sign*.522,0,.018),(.065,.331,.493),steel,.019)


def wire(a,b,drop,lit,count=5):
    cable(a,b,drop,.017)
    for j in range(count):
        u=(j+.5)/count
        x,y,z=V(a).lerp(V(b),u)
        with at((x,y,z-drop*sin(pi*u)),(0,.1*cos(j),0)):
            box((0,0,-.022),(.079,.061,.085),iron,.012)
            box((0,0,-.083),(.052,.052,.061),lit,.007)


def fascia(p,w,c,lit=YELLOW):
    # Recessed ledge with alternating shutter ribs and strip lighting.
    with at(p):
        box((0,0,0),(w,.16,.131),iron,.014)
        for side in (-1,1):
            box((0,-.047,.074*side),(w+.051,.171,.038),c,.005)
        count=max(1,int(w/.32))
        for i in range(count):
            x=w*((i+.5)/count-.5)
            box((x,-.085,0),(w/count-.028,.023,.081),steel if i%3 else c,.01)
            if i%3:
                box((x,-.102,0),(w/count-.101,.019,.021),lit,.002)
            else:
                for d in range(4):
                    box((x-.073+d*.049,-.102,0),(.022,.013,.061),NAVY,0,(0,.42,0))


def packs(p,n,base,c):
    with at(p):
        for j in range(n):
            crate((j*.271,0,0),.258,c if j%2 else base,.047*sin(j*4))
            if j%3!=1:
                crate((j*.271,0,.199),.225,steel if j%3 else c,.174*cos(j*3))


def seller(p,w,c,kind):
    # Small till at human height, a palm scanner and covered bins.
    with at(p):
        box((0,.054,.132),(w,.35,.288),NAVY,.025)
        box((0,0,.266),(w+.05,.463,.048),brass,.009)
        for i in range(7):
            x=(i-3)*w/7
            box((x,-.139,.139),(w/7-.016,.051,.188),c if i%2 else steel,.007)
            for j in range(2):
                box((x,-.167,.097+j*.077),(.09,.023,.023),BONE)
        box((-.133,-.148,.313),(.282,.115,.074),iron,.018)
        box((-.137,-.211,.326),(.186,.023,.024),CYAN,.003)
        for j in range(7):
            x=w*(.134+.047*j)
            bottle((x,.064,.291),.136+.052*cos(j*5),BONE if j%2 else c)
        # The same expensive module at all four shops.
        box((.076,-.047,.387),(.176,.142,.193),iron,.019)
        for h in (.308,.479):
            box((.076,-.047,h),(.201,.163,.031),brass,.004)
        disk((.076,-.129,.391),.058,[CYAN,YELLOW,ORANGE,CYAN][kind],.008)


def radiator(p,c,w=.32):
    with at(p,scale=w):
        box((0,0,.52),(.95,.771,1.05),iron,.059)
        for i in (-1,1):
            box((i*.384,-.39,.52),(.116,.125,.88),c,.017)
        for j in range(6):
            box((0,-.413,.194+.13*j),(.641,.089,.059),steel,.011,(.25,0,0))
        for z in (.061,.979):
            box((0,0,z),(1,.871,.141),c,.019)
        box((.159,-.464,.977),(.188,.036,.056),YELLOW)


def canopy(p,w,depth,c1,c2,slope=.23):
    with at(p):
        steps=max(3,int(w/.239))
        sw=w/steps
        for i in range(steps):
            c=c2 if i%5==0 else c1
            x=(i+.5)*sw-w*.5
            z=.069*(x/(w*.5))**2
            box((x,-depth*.5,z+slope*depth*.5),(sw+.009,depth*1.04,.042),c,.009,(slope,0,0))
            box((x,-depth,z-.051),(sw-.011,.031,.143+.027*cos(i*3)),c,.009)
            box((x,-depth-.021,z-.061),(sw-.024,.009,.024),GOLD)
        for side in (-1,1):
            x=side*(w/2-.035)
            stripe((x,0,-.35),(x,-depth,.038),.053,brass)
            stripe((x,0,.093+depth*slope),(x,0,-.401),.068,iron)
            stripe((x,0,-.35),(x*.592,0,-.35),.071,iron)
            stripe((x,0,.068+depth*slope),(x,-depth,.064),.057,iron)


        beam((-w*.494,-depth,.048),(w*.494,-depth,.048),.048,steel)
        for s in (-1,1):
            tasklamp((w*.26*s,-depth*.74,-.041),w*.234)


def salvage():
    # Counter in the belly of a weathered salvage arcade.
    box((0,.061,.524),(5.627,1.998,1.071),NAVY,.067)
    fascia((0,-.994,.992),5.736,paint)
    for s in (-1,1):
        for j in range(4):
            x=s*(.354+.58*j)
            box((x,-.969,.442),(.542,.141,.773),RUST,.019)
            for k in range(4):
                z=.188+.164*k
                box((x,-1.057,z),(.459,.089,.142),steel,.011)
                box((x,-1.108,z),(.103,.031,.041),brass)
        # Engine bays with spare wheel stacks on their spine.
        with at((s*2.76,-.284,0),(0,0,-s*.39)):
            box((0,.15,1.353),(1.18,1.16,2.706),iron,.049)
            for u in (-.59,.59):
                box((u,-.441,1.32),(.117,.119,2.62),paint,.017)
                for z in (.162,2.43):
                    box((u,-.45,z),(.146,.143,.219),brass,.019)
            for j in range(4):
                z=.141+j*.639
                fascia((0,-.536,z),1.317,steel)
                if j%2:
                    for i in range(3):
                        radiator((-.36+i*.361,-.438,z+.097),trim if i!=1 else paint,.328)
                else:
                    packs((-.411,-.492,z+.107),4,paint,BONE)
            canopy((0,-.461,2.807),1.76,.903,paint,BONE,.31)
            for j in range(2):
                with at((-.348+j*.649,.118,3.048),(0,0,-1.49+.07*j),.458):
                    wheel(detail=False)
            for j in range(2):
                x=s*(.631+j*.312)
                y=.17+j*.16
                rod((x,y,.1),(x,y,3.774-j*.487),.136,steel,14)
                for z in (1.98,2.291,3.557-j*.487):
                    rod((x,y,z),(x,y,z+.119),.162,brass if j else paint,14)
            cable((s*.82,.17,3.417),(-s*.517,-.471,2.865),.344,.022)
            packs((-.482,-1.079,.011),4,trim,paint)
        if s<0:
            with at((s*1.46,-1.363,.325),(.084,0,-1.48-s*.32),.432):
                wheel()
        else:
            radiator((1.296,-1.331,.003),paint,.519)
        wire((s*1.912,-1.622,2.849),(s*2.873,-1.551,2.814),.299,YELLOW)
        box((s*2.143,-1.312,2.731),(.653,.713,.076),steel,.017)
        stripe((s*2.07,-1.337,1.862),(s*1.912,-1.622,2.849),.091,paint)
        stripe((s*2.07,-1.337,1.862),(s*2.41,-.72,1.839),.117,steel)
        tasklamp((s*2.091,-1.472,2.311),.461,YELLOW,-s*.21)
        packs((s*1.967-.347,-1.164,.012),3,brass,trim)
        cable((1.67*s,-1.099,.953),(s*.469,-1.139,.686),.384,.021)
    # Little shade over the customer. The dealer's paw is as wide as the roof.
    canopy((0,-1.11,.835),1.85,.592,paint,BONE,.22)
    seller((0,-1.698,.003),1.969,paint,0)
    customer(.94*DESIGN['walk'],-2.426,step=DESIGN['walk'])
    underbite()


def pod(p,h,r,c):
    with at(p):
        rod((0,0,0),(0,0,h),r,NAVY,14)
        for z in (.016,.125,h-.267,h-.137):
            rod((0,0,z),(0,0,z+.114),r*1.18,c if z<.11 or z>h-.14 else steel,14)
        for j in range(9):
            with at(rot=(0,0,j*2*pi/9)):
                box((0,-r,.5*h),(.465*r,.033,h-.59),'178495',.009)
                box((0,-r-.021,.5*h),(.176*r,.023,h-.677),CYAN,.005)
        for j in range(3):
            with at(rot=(0,0,(j-1)*.74)):
                for mid in (.322,.672):
                    box((0,-r-.049,mid*h),(.126,.058,.287),c,.009)
                    box((0,-r-.084,mid*h),(.068,.032,.171),iron,.007)
                    box((0,-r-.104,mid*h),(.024,.012,.068),YELLOW)
        for z in (.317,h-.519,h-.343,h*.479,h*.444):
            rod((0,0,z),(0,0,z+.053),r*1.171,c,12)
        rod((0,0,h),(0,0,h+.13),r*.581,steel,14)
        rod((0,0,h+.125),(0,0,h+.171),r*.716,brass,14)


def distillery():
    # The beetle runs a maze of sealed vats under a cantilever pump.
    box((0,.03,.491),(4.465,1.862,.987),iron,.076)
    fascia((0,-.952,.919),4.789,GOLD,CYAN)
    for s in (-1,1):
        with at((s*2.739,-.119,0),(0,0,-s*.229)):
            h=3.571+s*.44
            pod((0,0,0),h,.477,GOLD)
            pod((s*.767,.268,0),h-.814,.286,trim)
            pod((s*.651,-.61,0),h-.971,.261,GOLD)
            for i in range(3):
                x=.574*i
                pipe=[(x*s*.78,-.2,1.69-.25*i),(x*s*.78,-1.13,1.69-.25*i),
                      (x*s*.78,-1.36,1.49-.25*i),(x*s*.78,-1.36,.154),
                      ((x-.738)*s,-1.36,.154)]
                hose(pipe,.085,steel,12)
                for q in pipe[1:3]:
                    pill(q,(.21,.222,.21),brass)
            hose([(0,0,h+.141),(0,0,h+.321),(.79*s,.268,h+.321),(.79*s,.268,h-.707)],.1,steel,14)
            for j in range(2):
                cable((0,0,h+.147),(.651*s,-.61,h-.864),.322+j*.169,.026)
        for i in range(4):
            x=s*(.281+i*.488)
            radiator((x,-1.008,.077),GOLD,.425)
            for j in range(4):
                bottle((x-.131+j*.092,-1.06,.539),.183,trim if j%2 else BONE)
        fascia((1.563*s,-1.136,.469),1.177,GOLD,CYAN)
        with at((s*1.738,-1.537,0),(0,0,-s*.306)):
            pack_color=trim if s<0 else GOLD
            packs((-.382,0,.012),4,pack_color,steel)
            for i in range(4):
                bottle((-.4+.261*i,-.273,.016),.456,pack_color if i!=2 else BONE)
    # Open cantilever silhouette above the right pod.
    a,b=(3.705,.681,3.767),(1.507,.504,4.479)
    stripe(a,b,.127,GOLD)
    stripe((3.704,.681,4.114),(1.507,.504,4.826),.081,steel)
    stripe((3.644,.681,4.158),(3.644,.681,1.101),.181,GOLD)
    for j in range(12):
        p=V(a).lerp(V(b),j/12)
        q=V(a).lerp(V(b),(j+1)/12)
        offset=V((0,0,.347))
        stripe(p,q+offset,.029,brass)
        stripe(p+offset,q,.029,brass)
    cable(b,(1.836,-.268,3.286),.116,.035,iron)
    hose([(1.836,-.268,3.286),(1.836,-.268,3.069),(2.631,-.081,2.75)],.061,brass,10)
    for j in range(3):
        cable((-2.768,-.303,3.131-j*.16),(-.831,-.718,1.031),.573,.021,iron if j else trim)
    for s in (-1,1):
        radiator((1.561*s,-1.424,.554),trim,.353)
        wire((2.883*s,-.573,2.973),(.96*s,.35,1.347),.463,CYAN,7)
        tasklamp((1.69*s,-1.143,.841),.641,CYAN)
        # The hoods catch spray and protect each workbench.
        with at((s*2.742,-.631,2.642),(0,-s*.211,-s*.152)):
            box((0,-.546,.019),(1.379,1.431,.119),steel,.056)
            box((0,-1.247,.026),(1.414,.127,.169),GOLD,.027)
            for j in range(5):
                box((0,-.241-.153*j,-.064),(1.161,.061,.026),trim)
            for u in (-.564,.564):
                stripe((u,-1.15,0),(u,-.126,-.663),.078,brass)
                stripe((u,-.126,-.663),(u,.44,-.663),.084,iron)
            tasklamp((0,-1.122,-.143),.751,CYAN)
    seller((0,-1.431,.012),1.957,GOLD,1)
    customer(.99*DESIGN['walk'],-2.459,step=DESIGN['walk'])
    snip()


def shipwreck():
    # Sawn rib cage of a stranded barge. The hold has become a counter.
    rust,wood='74382c','ba7548'
    for j in range(8):
        width=4.313+.291*j
        y=-.546-.054*j
        box((0,y,.079+j*.137),(width,.586,.149),rust if j%3 else wood,.026)
        for i in range(12):
            x=width*(i-5.5)/12
            box((x,y-.303,.079+j*.137),(width/12-.018,.061,.106),wood if (i+j)%3 else HIDE,.011)
    fascia((0,-1.182,1.08),6.541,brass,ORANGE)
    for s in (-1,1):
        with at((s*2.562,-.374,.034),(0,0,-s*.228)):
            for i in range(5):
                top=2.262+.251*i+.337*s
                a=(s*(i*.221-.29),-.69,.28)
                b=(s*(i*.307-.29),-.17,top-.75)
                tip=(s*(i*.273-.57),0,top)
                stripe(a,b,.22,rust)
                stripe(b,tip,.169,wood)
                stripe(V(b).lerp(V(tip),.714),tip,.196,GOLD)
                for j in range(i):
                    stripe((s*(i*.284-.308),-.223,1.377+.212*j),
                           (s*(i*.284-.586),-.221,1.377+.212*j),.181,wood)
            for j in range(3):
                cable((s*.572,0,3.168+.337*s),(-s*.563,0,2.259+.337*s),.403+.264*j,.023,iron)
            packs((-.432,-.968,.036),4,brass,trim)
            for j in range(6):
                bottle((-.281+j*.159,-.842,1.127),.406+.156*sin(j*2),brass if j%2 else paint)
        for i in range(6):
            x=s*(.97+i*.289)
            beam((x,-1.257,.97),(x*.738,-.953,.076),.079,iron)
            disk((x,-1.283,.914),.051,brass)
            if i>2:
                for j in range(3):
                    crate((x,-1.395,.011+.193*j),.251,brass if j%2 else rust,.132*i)
        wire((s*2.002,-.36,2.11),(s*3.212,-.384,2.663),.256,ORANGE,8)
        tasklamp((s*2.844,-1.113,1.531),.441,YELLOW,.127*s)
        for j in range(3):
            cable((s*1.817,-1.342,1.057),(s*.452,-1.32,.91),.522+.069*j,.016,brass)
    canopy((-.1,-1.359,.811),1.738,.53,'9e3952',brass,.25)
    for s in (-1,1):
        with at((s*2.894,-.836,1.418),(0,-s*.356,-.31*s)):
            canopy((0,0,.038),1.172,.785,'a43c4c',brass,.379)
    # The trader has pulled a trail of coins over the lip into the sand.
    rng=Random(626)
    for i in range(175):
        x,y=rng.uniform(.586,2.164),rng.uniform(-2.226,-1.543)
        for j in range(rng.randrange(1,6)):
            rod((x,y,.015*j),(x,y,.015*j+.015),.036,GOLD if j%3 else brass,10)
    seller((-.127,-1.618,.009),1.738,brass,2)
    customer(.87*DESIGN['walk'],-2.393,step=DESIGN['walk'])
    tassel()


def roadtrain():
    # A plated rolling shop. Two open side bays surround a drop-down stair.
    box((0,.078,.631),(7.262,1.841,.756),NAVY,.162)
    for s in (-1,1):
        for i in range(2):
            x=(1.916+i*1.1)*s
            with at((x,-.893,.526),(0,0,-pi/2),.707):
                wheel()
            box((x,-.996,1.119),(1.075,.718,.124),trim,.023)
            fascia((x,-1.371,1.138),1.084,trim)
        with at((s*2.818,-.32,1.203),(0,0,-s*.071)):
            box((0,.23,.568),(1.924,1.32,1.168),iron,.046)
            for j in range(3):
                z=.013+j*.391
                box((0,-.474,z),(1.954,.367,.048),steel,.006)
                for i in range(7):
                    x=(i-3)*.261
                    if j==1:
                        radiator((x,-.48,z+.028),trim if i%3 else paint,.251)
                    elif j==2:
                        crate((x,-.457,z+.041),.233,brass if i%2 else trim)
                    else:
                        for offset in (-.052,.052):
                            bottle((x+offset,-.467,z+.043),.228,GOLD if i%2 else BONE)
            for k in (-1,1):
                box((k*.961,-.546,.573),(.091,.237,1.351),trim,.017)
            fascia((0,-.543,1.168),2.131,trim)
            with at((0,-.541,1.243),(-.39,0,0)):
                box((0,-.408,0),(2.136,.867,.118),trim,.027)
                for i in range(4):
                    box((-.741+i*.502,-.412,.057),(.121,.841,.061),BONE,.008)
                fascia((0,-.836,0),2.171,steel)
            for j in range(-2,3):
                box((j*.354,-.974,1.298),(.106,.749,.057),steel,.009,(-.39,0,0))
            wire((-.966,-1.279,1.51),(.966,-1.279,1.509),.212,YELLOW,9)
            for k in (-1,1):
                tasklamp((k*.55,-.98,1.255),.471,YELLOW)
                rod((k*.922,-.601,.597),(k*.922,-1.275,1.519),.028,brass,12)
        for j in range(3):
            x=s*(3.722-.224*j)
            h=3.463-.308*j
            rod((x,.558,.883),(x,.558,h),.098,steel,12)
            disk((x,.432,h-.197),.092,brass)
            rod((x,.558,h-.207),(x,.558,h-.118),.123,trim,12)
    for i in range(8):
        y=-1.03-i*.137
        z=.611-i*.081
        box((0,y,z),(2.708,.254,.086),NAVY,.011)
        box((0,y-.127,z+.023),(2.581,.026,.033),steel,.007)
        for s in (-1,1):
            box((s*1.225,y-.137,z),(.201,.017,.066),GOLD,.004)
            box((s*1.077,y-.149,z),(.089,.014,.019),CYAN if i%2 else trim,.003)
    fascia((0,-.899,.911),3.328,trim)
    for s in (-1,1):
        a=(1.308*s,-1.117,1.116)
        b=(1.308*s,-2.133,.476)
        stripe(a,b,.04,brass)
        for t in (0,.33,.67,1):
            p=V(a).lerp(V(b),t)
            stripe(p,p-V((0,0,.467)),.053,steel)
            box(p,(.083,.083,.07),trim,.011)
        cable((1.427*s,-.584,1.791),(1.109*s,-.963,1.051),.206,.018)
        packs((s*3.029-.312,-1.731,.011),3,trim,brass)
    seller((0,-1.015,.659),1.525,trim,3)
    # A short run of lit treads lets the customer reach the folded-down counter.
    customer(.92*DESIGN['walk'],-1.922,.127,step=DESIGN['walk'])
    for s in (-1,1):
        with at((1.371*s,-1.238,1.34),(0,-s*.15,-s*.18)):
            box((0,0,0),(.381,.057,.498),brass,.023)
            box((0,-.039,0),(.319,.019,.439),NAVY,.009)
            # The two heads put different prices on the same module.
            for j in range(3):
                for k in range(3+j-(2 if s<0 else 0)):
                    box((-.102+.05*k,-.059,.097-.107*j),(.021,.021,.071),BONE if j<2 else paint,.003,(0,.268,0))
            stripe((0,.027,-.138),(0,.093,-.391),.054,brass)
    with at((.807,-2.383,.013),(0,0,-.179)):
        packs((-.38,0,0),4,GOLD,trim)
    double()


def build(variant=0):
    global SUN, SKY
    VIEWS[1],SUN,SKY=SHOTS[variant]
    VIEWS[0]=CLOSE[variant]
    roadside(variant)
    (salvage,distillery,shipwreck,roadtrain)[variant]()
