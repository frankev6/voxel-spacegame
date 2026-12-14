// Drywake stills, adapted from cth9191/cpp-motion-guide (MIT, see LICENSE).
// Coordinates are x, z, -y from Blender. RGB values here are display-referred.
#include <metal_stdlib>
using namespace metal;

struct Camera {
    float4 origin, forward, horizontal, vertical, sun, horizon, zenith;
    float4 sunlight; // rgb and camera-to-subject distance
};
struct Triangle {
    packed_float3 a;
    uint paint;
    packed_float3 b;
    uint group;
    packed_float3 c;
};
static_assert(sizeof(Triangle) == 44, "Triangle must match the C++ layout");
static_assert(sizeof(Camera) == 128, "Camera must match the C++ layout");

struct Vertex {
    float4 position [[position]];
    float3 rgb [[flat]];
    float3 other [[flat]];
    uint group [[flat]];
    float3 p, rest;
    float3 n [[flat]];
    float glow [[flat]];
};

vertex float4 backgroundVertex(uint index [[vertex_id]]) {
    return float4(index == 2 ? 3.f : -1.f, index == 1 ? 3.f : -1.f, 0.f, 1.f);
}

static float hash(float2 x) {
    float3 p = fract(x.xyx*float3(.1031,.1030,.0973));
    p += dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}
static float noise(float2 x) {
    float2 i=floor(x), r=fract(x);
    r = r*r*(3.-2.*r);
    return mix(mix(hash(i),hash(i+float2(1,0)),r.x),
               mix(hash(i+float2(0,1)),hash(i+1.),r.x),r.y);
}

fragment float4 backgroundPixel(float4 p [[position]],constant Camera& c [[buffer(1)]]) {
    float2 xy=.5*(p.xy-float2(c.horizon.w,c.zenith.w))/c.horizontal.w;
    float3 dir=normalize(c.forward.xyz+c.horizontal.xyz*xy.x-c.vertical.xyz*xy.y);
    float3 sky=mix(c.horizon.rgb,c.zenith.rgb,smoothstep(.0,.24,dir.y));
    float2 uv=dir.xz/max(.03f,dir.y);
    float clouds=noise(uv*1.6)+noise(uv*5.)*.44+noise(uv*17.)*.24;
    sky=mix(sky,float3(1.,.935,.805),smoothstep(.94,1.10,clouds)*smoothstep(.015,.11,dir.y));
    float disc=distance(dir,c.sun.xyz);
    sky+=float3(.22,.17,.13)*exp(-6.*disc);
    sky=mix(sky,c.sunlight.rgb,1.-smoothstep(.057,.060,disc));
    return float4(sky,1);
}
static float4 projectPoint(float3 p, constant Camera& c) {
    float3 d = p - c.origin.xyz;
    float z = dot(d,c.forward.xyz);
    float2 xy = float2(dot(d,c.horizontal.xyz), dot(d,c.vertical.xyz))*c.horizontal.w;
    return float4(xy*2.f/float2(c.horizon.w,c.zenith.w), c.forward.w, z);
}

static float3 projectSun(float3 p,constant Camera& c){
    float3 n=normalize(c.sun.xyz);
    float3 up=abs(n.y)>.99 ? float3(1,0,0) : float3(0,1,0);
    float3 u=normalize(cross(n,up));
    p=(p-c.origin.xyz-c.forward.xyz*c.sunlight.w)/c.origin.w;
    return float3(dot(p,u),dot(p,cross(u,n)),.5+dot(n,p)/6.);
}
vertex float4 sunVertex(uint index [[vertex_id]],const device Triangle* ts [[buffer(0)]],constant Camera& c [[buffer(1)]],
                         const device float4x4* poses [[buffer(2)]]) {
    const device Triangle& t=ts[index/3];
    float3 p=index%3==0?float3(t.a):index%3==1?float3(t.b):float3(t.c);
    float4x4 m = poses[t.group >> 2];
    if (m[3].w == 0) return float4(0,0,2,1);
    return float4(projectSun((m*float4(p,1)).xyz,c),1);
}
vertex Vertex sceneVertex(uint index [[vertex_id]],const device Triangle* ts [[buffer(0)]],constant Camera& c [[buffer(1)]],
                         const device float4x4* poses [[buffer(2)]]) {
    const device Triangle& t=ts[index/3];
    float3 a=t.a,b=t.b,d=t.c;
    Vertex v = {};
    float4x4 m = poses[t.group >> 2];
    if (m[3].w == 0) {
        v.position = float4(0,0,2,1);
        return v;
    }
    // Wear rides with the rest surface while lighting follows both rigid and stretched spans.
    v.rest=index%3==0?a:index%3==1?b:d;
    v.p=(m*float4(v.rest,1)).xyz;
    v.position=projectPoint(v.p,c);
    v.n=normalize(cross((m*float4(b-a,0)).xyz,(m*float4(d-a,0)).xyz));
    if (dot(v.n,v.p-c.origin.xyz)>0) v.n=-v.n;
    uint k=t.paint;
    v.group=t.group & 3u;
    if (k&0x80000000u) {
        v.glow=2.f;
        v.rgb=float3((k>>25)&31u,(k>>20)&31u,(k>>15)&31u)/31.f;
        v.other=float3((k>>10)&31u,(k>>5)&31u,k&31u)/31.f;
    } else {
        v.other=0.f;
        v.glow=float(k>0xffffffu);
        v.rgb=float3((k>>16)&255u,(k>>8)&255u,k&255u)/255.;
    }
    return v;
}
fragment float4 scenePixel(Vertex v [[stage_in]],constant uint& iridescent [[buffer(0)]],constant Camera& c [[buffer(1)]],depth2d<float> atlas [[texture(0)]]) {
    float3 p=v.p,n=v.n;
    float3 q=projectSun(p+n*.001f*c.origin.w,c);
    float2 uv=q.xy*float2(.5,-.5)+.5;
    constexpr sampler linearShadow(coord::normalized, address::clamp_to_edge,filter::linear,compare_func::greater_equal);
    float lit=1;
    if(max(abs(q.x),abs(q.y))<.999 && q.z>0 && q.z<1){
       lit=0;
       for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
          lit+=atlas.sample_compare(linearShadow,uv+float2(i,j)/1540.f,q.z+.00024f)/9.f;
    }
    float3 view=normalize(c.origin.xyz-p);
    float a=saturate(dot(c.sun.xyz,n));
    bool sand=v.group==1;
    float sky=.5+.5*n.y;
    float rim=pow(saturate(1.-dot(view,n)),3.f);
    float3 light=mix(float3(.23,.21,.45),float3(.63,.60,.76),sky)
                 +float3(.68,.60,.53)*c.sunlight.rgb*lit*(a*.86+.16);
    if(sand) light*=mix(float3(.47,.51,.76),float3(1.04,1.01,1.),lit);
    float key=max(0.f,dot(n,normalize(float3(.52,.32,-.8))));
    float3 col=v.rgb*(light+key*float3(.20,.13,.05));
    if (sand && n.y>.85) col+=float3(.028,.037,.016)*lit;
    if(!sand && v.rgb.b<.33 && v.rgb.r<.34) col*=.84;
    col+=float3(.023,.012,.058)*(1.-a*lit);
    float spec=pow(saturate(dot(normalize(c.sun.xyz+view),n)),24.f);
    if(!sand)col+=rim*float3(.057,.15,.19)+spec*lit*float3(.33,.27,.22);
    // Dry mineral grit and localised primer showing through painted parts.
    float2 patch=v.rest.xy+v.rest.z*float2(.63,1.63);
    float grit=noise(patch*3.)*.30+noise(patch*18.)*.35+noise(patch*78.)*.35;
    col*=1.+(grit-.52)*(sand?.31:.48);
    if (v.group==2) {
        float streak=noise(float2(v.rest.x+v.rest.z*.69,v.rest.y*.16)*26.);
        float chip=smoothstep(.686,.754,grit*.67+streak*.33);
        col=mix(col,float3(.26,.13,.12)*light,chip*.79);
        col+=.13*smoothstep(.85,.92,noise(patch*float2(6.,221.)));
    }
    if(v.glow>1.5) {
        // A tilted stack of reflective layers over a living light source.
        // Project along the model's lateral axis. Grazing facets and curved
        // growth lines reach the colour boundary at slightly different angles.
        float shear=.124f*sin(dot(v.rest,float3(2.1,3.3,1.7)))+.07f*(grit-.5f);
        float axis=view.x+.13f*v.rest.x;
        float phase=axis+.15f*(1.f-saturate(dot(n,view)))+shear;
        float f=smoothstep(-.51f,.54f,phase);
        float3 tint=mix(v.rgb,v.other,f);
        float peak=1.f-smoothstep(.0f,.24f,abs(phase-.047f));
        float shell=.68f+.26f*abs(dot(n,view))+.22f*(grit-.5f);
        col=tint*(shell+.17f*peak)+.19f*peak*min(v.rgb,v.other);
    } else if(v.glow>.5)col=v.rgb*1.35;
    float fog=1.-exp2(-pow(length(p-c.origin.xyz)/c.vertical.w,1.55));
    col=mix(col,c.horizon.rgb,fog);
    // Reserve one alpha code alongside ordinary emission (255) for the
    // light that can bleed into nearby scutes. Unmarked scenes stay unchanged.
    if(iridescent) {
        if(v.glow>1.5) return float4(col,254.f/255.f);
        fog=min(fog,253.f/255.f);
    }
    return float4(col,max(fog,v.glow));
}
kernel void finish(constant uint& iridescent [[buffer(0)]],texture2d<float,access::read> col [[texture(0)]],depth2d<float,access::read> depth [[texture(1)]],texture2d<float,access::write> dst [[texture(2)]],uint2 pix [[thread_position_in_grid]]){
    int2 edge=int2(col.get_width()-1,col.get_height()-1);
    float3 sum=0;
    for(int i=0;i<4;i++){
        int2 px=int2(pix)*2+int2(i%2,i/2);
        float4 rgb=col.read(uint2(px));
        float z=depth.read(uint2(px));
        float ink=0,ao=0;
        if (z>0 && rgb.a<1.){
           for(int j=0;j<8;j++){
               float2 r=float2(cos(float(j)*.785398f),sin(float(j)*.785398f));
               float d=depth.read(uint2(clamp(px+int2(round(r*1.65)),int2(0),edge)));
               ink=max(ink,smoothstep(.009,.055,abs(d-z)/z));
               float d2=depth.read(uint2(clamp(px+int2(round(r*(j%2?8.f:18.f))),int2(0),edge)));
               ao+=smoothstep(.001,.028,(d2-z)/z)*(1.-smoothstep(.05,.20,(d2-z)/z))*.125;
           }
           float fade=1.-rgb.a;
           rgb.rgb=mix(rgb.rgb*max(.45f,1.-ao*.74*fade),float3(.047,.019,.096),ink*fade*.65);
           float dotmask=sin((px.x+px.y)*.83f)*sin((px.y-px.x)*.83f);
           rgb.rgb*=1.-.085*fade*smoothstep(.56,.91,dotmask);
        }
        sum+=rgb.rgb;
    }
    if (iridescent) {
        // Sample the marked filaments only. A sparse disk diffuses the bright
        // core across the plate without lifting the eyes or the sky.
        float3 spill=0;
        for (int i=0;i<48;i++) {
            float a=2.39996f*i;
            float t=(i+.5f)/48.f;
            int2 p=2*int2(pix)+int2(round(float2(cos(a),sin(a))*(1.f+22.f*t)));
            float4 tap=col.read(uint2(clamp(p,int2(0),edge)));
            float mask=abs(tap.a-254.f/255.f)<.001f?1.f:0.f;
            spill+=tap.rgb*tap.rgb*mask*(1.f-.55f*t);
        }
        sum+=spill*(1.78f/48.f);
    }
    dst.write(float4(sum*.25+(hash(float2(pix))-.5)*.031,1.),pix);
}
