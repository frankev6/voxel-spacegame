// Right-handed metres. +Y is up the valley, +Z is height, positive heading steers right.
// Artwork is in Blender's -Y forward frame. Reflect Y once, at each placement.
const {PI, cos, sin, atan2, sqrt, hypot, abs, min, max, floor, round, exp} = Math;
const clamp = (v, lo, hi) => min(hi, max(lo, v));
const mix = (a, b, t) => a + (b-a)*t;
function smooth(a,b,x) {
    const u = clamp((x-a)/(b-a), 0, 1);
    return u*u*(3-2*u);
}
const turn = a => atan2(sin(a),cos(a));
const norm = a => {
    const d = hypot(...a)||1;
    return a.map(n=>n/d);
};
const dot = (a,b) => a[0]*b[0]+a[1]*b[1]+a[2]*b[2];
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const sub = (a,b) => [a[0]-b[0],a[1]-b[1],a[2]-b[2]];
const add = (a,b,s=1) => [a[0]+b[0]*s,a[1]+b[1]*s,a[2]+b[2]*s];
const pos = a => [a.x,a.y,a.z];
const distance = (a,b) => hypot(a.x-b.x,a.y-b.y);
const randomStream = seed => () => ((seed = (Math.imul(1664525,seed)+1013904223) >>> 0)/4294967296);

function axes(yaw=0, pitch=0, roll=0) {
    const c=cos(yaw), s=sin(yaw), cp=cos(pitch), sp=sin(pitch), cr=cos(roll), sr=sin(roll);
    return [[c*cr+s*sp*sr, -s*cr+c*sp*sr,-cp*sr], [s*cp,c*cp,sp],
            [c*sr-s*sp*cr, -s*sr-c*sp*cr, cp*cr]];
}
function localToWorld(p,frame,x,y,z) {
    return add(add(add(p,frame[0],x),frame[1],y),frame[2],z);
}

const spawn = {x:0,y:-210};
const home = {x:0,y:-224,z:-.04};
const radius = 108;
const north = 350;
const south = -110;
const west = -17;
const east = west+2*radius;
const pathLength = 2*(north-south)+2*PI*radius;
function convoyPoint(u) {
    const span = north-south;
    u %= pathLength;
    if (u<span) return {x:west,y:south+u,yaw:0};
    u-=span;
    if (u<PI*radius) {
        const a=u/radius;
        return {x:west+radius*(1-cos(a)), y:north+radius*sin(a), yaw:a};
    }
    u-=PI*radius;
    if (u<span) return {x:east,y:north-u,yaw:PI};
    const a=(u-span)/radius;
    return {x:east-radius*(1-cos(a)),y:south-radius*sin(a),yaw:PI+a};
}
function convoyDistance(x,y) {
    const dy=max(0,y-north,south-y);
    return abs(hypot(x-(west+radius),dy)-radius);
}
function lane(x) { return 436+42*sin(x*.011)+24*sin(x*.023); }
function bed(x,y) {
    // Slip faces, crossing dune crests, broad wind-scoured hollows.
    const u=y*.038+x*.013+1.12*sin(x*.024)+.48*sin(y*.031-x*.02);
    const dune = (sin(u)+.28*sin(2*u-.4)+.11*cos(3*u)) * 12 +
        9.1*sin(.048*x+.013*y) + 18.1*cos(.014*y-.021*x) + 13.6*sin(.027*y+.005*x);
    const approach = (1-smooth(2,45,abs(x)))*(1-smooth(365,490,y))*smooth(-280,-243,y);
    const trace = max(approach, 1-smooth(6,37,convoyDistance(x,y)));
    const track = 1.7*sin((y+188)*.047)+2.8*sin(y*.015+x*.021)+.33*sin(y*.166+x*.12);
    let z=mix(dune,track,trace);
    // A convex takeoff with a breakover, short exposed rock drop and long run-out.
    const lip = max(0,y+83);
    const ramp = min(13,.0058*lip*lip)*(1-smooth(-36,-26,y))*(1-smooth(6,15,abs(x)));
    z += ramp + 8*smooth(205,296,y)*(1-smooth(296,313,y))*(1-smooth(6,28,abs(x)));
    z*=smooth(16,60,hypot(x,y+221));
    // East of the sand sea, two shelves drop into a cooler, winding gorge.
    const cut=abs(x-lane(y));
    z=mix(z, -37+2.5*cos(.024*y)+63*smooth(40,80,cut)+.21*dune, smooth(265,345,x));
    const edge = max(abs(x),abs(y));
    return z + 105*smooth(690,900,edge);
}

// Terrain vertices and wheel contact sample exactly the same triangulation.
const step=2, extent=896, count=2*extent/step+1;
const heights = new Float32Array(count*count);
function prepareGround() {
    for(let j=0;j<count;j++) for(let i=0;i<count;i++)
        heights[j*count+i]=bed(step*i-extent,step*j-extent);
}
function ground(x,y) {
    const u=clamp((x+extent)/step,0,count-1.001), v=clamp((y+extent)/step,0,count-1.001);
    const i=floor(u),j=floor(v),a=u-i,b=v-j,t=j*count+i;
    const h00=heights[t],h10=heights[t+1],h01=heights[t+count],h11=heights[t+count+1];
    return a+b<=1?h00+(h10-h00)*a+(h01-h00)*b:h11+(h01-h11)*(1-a)+(h10-h11)*(1-b);
}
const formations=[];
const spans=[];
function buildGeology() {
    const rand=randomStream(6042);
    function rock(x,y,rx,ry,h,z=ground(x,y)-min(28,max(rx,ry)*1.45),isRoof=false) {
        const vault=isRoof?min(14,h*.62):0;
        formations.push({x,y,rx,ry,z:z-vault,h:h+vault,vault,roof:isRoof,phase:rand()*33});
    }
    function passage(x,y,gap,length,high) {
        const z=ground(x,y);
        for(let t=-length/2;t<=length/2;t+=12) {
            const rise=z+high+4*cos(t*.061);
            for(const side of [-1,1]) {
                const w=14+rand()*13;
                const cx=x+side*(gap+w);
                rock(cx,y+t,w,18,rise+12+rand()*20-(z-29),z-29);
                rock(cx+side*(18+rand()*10),y+t,19,24,66+rand()*40,z-35);
            }
            rock(x,y+t,gap+19,16,19+rand()*13,rise,true);
        }
        spans.push({x,y,gap,length,z:z+high});
    }
    passage(0,-127,17,0,23);
    passage(0,174,19,80,21);
    passage(east,66,21,0,31);
    passage(-260,93,27,24,36);
    for(let i=0;i<275;i++) {
        const x=rand()*1600-800,y=rand()*1600-800;
        const w=5+37*rand();
        if (abs(x)<w+49 || convoyDistance(x,y)<w+27 || (x>275 && abs(x-lane(y))<w+49)) continue;
        const cliff=abs(x)>510||abs(y)>460;
        rock(x,y,w,w*.7+15*rand(),w*(cliff?4.1:2.7)+27*rand());
    }
    for(let y=-735;y<750;y+=27) for(const s of [-1,1]) {
        const w=29+rand()*18;
        rock(lane(y)+s*(w+43),y,w,30,120+rand()*74,-54);
    }
}
