#ifndef DRYWAKE_WATER_LIGHT_INCLUDED
#define DRYWAKE_WATER_LIGHT_INCLUDED

// Both the opaque plate and its readers need the full valley. With a
// half-float target a power-of-two scale keeps relative depth precision.
static const float PlateRange=2048.;
float4 _Forge; // lung centre and shared pressure cycle

// One optical distance for colour, contact shade and linework. Only
// the water-filled segment of a ray contributes to extinction.
float WaterDensity(float chamber,float north)
{
    float hall=smoothstep(1222.,1270.,north)*chamber;
    return lerp(.60,.89,chamber)*(1.-.53*hall);
}

float3 WaterTail(float3 metres)
{
    return 1.-smoothstep(37.,78.,metres);
}

// Refract the directional light through the surface. The horizontal
// drift per metre is also the basis for the moving patterns on the bed.
float2 WaterSlope()
{
    float3 lightDir=_MainLightPosition.xyz;
    return lightDir.xz*rsqrt(max(.79, .79+lightDir.y*lightDir.y));
}

float WaterBands(float2 p,float t)
{
    // Warp parallel wave fronts with a second swell. The narrowest
    // filaments live inside a much wider pool of transmitted sunlight.
    float2 drift=float2(.41,-.23)*t;
    float2 uv=float2(dot(p,float2(.89,.46)),dot(p,float2(-.46,.89)))+drift;
    float bend=.43*sin(.41*uv.y+.11*uv.x+t*.22)+.23*sin(.71*uv.y-.29*uv.x);
    float front=uv.x+.82*bend;
    float pool=.5+.5*cos(.64*front+.43*sin(.27*uv.y));
    float streak=.5+.5*cos(2.35*front+.43*sin(uv.y+t*.34));
    float cloud=.5+.5*cos(.31*uv.y+.21*uv.x+.91*sin(uv.y*.38-uv.x*.24));
    return pool*pool*(.17+.42*streak+.63*pow(streak,6.))*(.41+.82*cloud);
}

// Interference of curved fronts gives branching caustics. Project onto
// vertical walls too and suppress small features below a pixel.
float Caustic(float2 coord,float t)
{
    float2 uv=coord*.98;
    float2 p=uv+.49*sin(uv.yx*1.7+float2(.63,-.51)*t)+.21*cos(uv*2.14-.37*t);
    float a=sin(2.1*p.x+.71*p.y+t*.46)+cos(2.42*p.y-.51*p.x-t*.61);
    float b=sin(2.73*p.y+1.28*p.x-t*.57)+cos(1.71*p.x-1.58*p.y+.3*t);
    float edge=min(abs(a),abs(b)*1.41);
    float aa=min(.56,.5*fwidth(edge));
    return (1.-smoothstep(.025,.12+aa,edge))*(.1/(.1+aa))+.26*(1.-smoothstep(0.,.43,edge));
}

// All three passes (terrain, water sheet and sky) agree at extinction.
// Integrate along the viewing ray, independent of the hidden endpoint.
float3 WaterVeil(float3 cam,float3 ray,float4 lake,float night,float clock)
{
    float chamber=lake.y;
    float deep=smoothstep(1.,71.,-cam.y);
    float up=saturate(.48+.79*ray.y);
    float3 tint=lerp(float3(.003,.132,.207),float3(.0015,.018,.079),deep);
    tint*=.48+1.1*up;
    tint+=lerp(float3(.033,.32,.28),float3(.004,.09,.145),deep)*up*up;
    float2 slope=WaterSlope();
    float2 start=cam.xz-slope*cam.y;
    float2 stepDir=ray.xz-slope*ray.y;
    float sheets=.14*WaterBands(start+stepDir*6.,clock)+.27*WaterBands(start+stepDir*12.,clock)
                +.39*WaterBands(start+stepDir*19.,clock)+.20*WaterBands(start+stepDir*27.,clock);
    float sunward=saturate(dot(ray,normalize(float3(slope.x,1.,slope.y))));
    float3 light=lerp(float3(.22,.85,.68),float3(.025,.23,.39),deep);
    tint+=light*((.15+.29*up+.52*sunward)*sheets+.71*pow(sunward,8.));
    tint*=lerp(float3(1.,1.,1.),float3(.41,.235,.52),night);
    tint=lerp(tint,float3(.002,.006,.026)*(.79+.48*up),chamber);
    float3 source=_Forge.xyz-cam;
    float glow=saturate(dot(ray,source)/max(1.,length(source)));
    float blood=chamber*lake.z;
    float heat=.69+.42*_Forge.w*_Forge.w;
    tint=lerp(tint,float3(.033,.0015,.009)*(.47+.55*up),blood);
    tint+=float3(.065,.003,.005)*blood*heat*pow(glow,6.);
    return tint;
}
#endif
