#ifndef DRYWAKE_WATER_LIGHT_INCLUDED
#define DRYWAKE_WATER_LIGHT_INCLUDED

// All three passes (terrain, water sheet and sky) must agree on the light
// seen down an extinguished ray. Never sample the hidden surface for this.
float3 WaterVeil(float3 cam,float3 ray,float4 lake,float night,float clock)
{
    float chamber=lake.y;
    float deep=smoothstep(2.,48.,-cam.y);
    float3 tint=lerp(float3(.017,.245,.259),float3(.003,.048,.105),deep);
    tint*=1.-.65*night;
    tint=lerp(tint,float3(.002,.006,.026),chamber);
    float3 samplePoint=cam+ray*24.;
    float2 p=samplePoint.xz+float2(.27,-.085)*samplePoint.y;
    float wave=sin(p.x*.32+p.y*.07+clock*.24)+.51*sin(p.y*.75+clock*.19);
    float streak=sin(.71*p.x+.33*p.y+wave+.37*clock);
    float beams=smoothstep(.41,1.43,wave+.5*streak+.14*sin(2.81*p.x+.23*clock));
    float up=saturate(ray.y*.82+.51);
    tint*=.64+.63*up+.055*wave;
    tint+=float3(.034,.143,.126)*beams*(.23+.77*up)*(1.-.71*deep)*(1.-chamber)*(1.-.9*night);
    float3 source=float3(110,-76,1370)-cam;
    float glow=saturate(dot(ray,source)/max(1.,length(source)));
    tint+=float3(.066,.007,.002)*lake.z*chamber*smoothstep(1268.,1345.,cam.z)*pow(glow,4.);
    return tint;
}
#endif
