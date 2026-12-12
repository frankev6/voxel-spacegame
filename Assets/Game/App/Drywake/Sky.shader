Shader "Drywake/Sirocco"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varying { float4 p:SV_POSITION; float3 ray:TEXCOORD0; };
            Varying Vert(float3 p:POSITION)
            {
                Varying o;
                o.p = TransformObjectToHClip(p);
                o.ray = p;
                return o;
            }
            float seed(float2 p)
            {
                float3 n=frac(p.xyx*float3(.1031,.11369,.13787));
                n+=dot(n,n.yxz+19.19);
                return frac((n.x+n.y)*n.z);
            }
            float weather(float2 p)
            {
                float2 id=floor(p), t=frac(p);
                t=t*t*(3.-2.*t);
                return lerp(lerp(seed(id),seed(id+float2(1,0)),t.x),
                    lerp(seed(id+float2(0,1)),seed(id+1.),t.x),t.y);
            }
            float4 _Almanac;
            float3 _Daystar;
            half4 Frag(Varying i):SV_Target
            {
                float3 dir=normalize(i.ray);
                float s=saturate(dot(dir,_Daystar));
                float night=_Almanac.x,dusk=_Almanac.y;
                float altitude=saturate(dir.y*1.23);
                float3 sand=lerp(float3(.302,.741,.811),float3(1.,.146,.019),dusk);
                float3 zenith=lerp(float3(.017,.199,.543),float3(.029,.018,.137),dusk);
                float3 color=lerp(sand,zenith,pow(saturate(altitude*2.7),.66));
                float3 dark=lerp(float3(.047,.049,.226),float3(.003,.004,.041),pow(saturate(altitude*3.7),.47));
                color=lerp(color,dark,night);
                // High feather clouds streak along the same E/NE wind as the dune plumes.
                float2 plane=dir.xz/max(.095,dir.y);
                float2 uv=float2(dot(plane,float2(.94,.34)),dot(plane,float2(-.34,.94)));
                uv=uv*float2(.9,1.12)-float2(_Time.y*.004,0.);
                float veil=weather(uv*.55);
                float filaments=weather(uv+veil*1.7)+weather(uv*3.4+veil)*.46+weather(uv*12.3)*.19;
                float cover=smoothstep(.89,1.02,filaments)*smoothstep(.22,.61,veil)*smoothstep(.035,.17,dir.y);
                cover*=1.-.91*night;
                float2 chart=float2(atan2(dir.x,dir.z),asin(clamp(dir.y,-1.,1.)))*366.;
                float sparkle=seed(floor(chart));
                float star=1.-smoothstep(.024,.24,length(frac(chart)-.5));
                color+=step(.971,sparkle)*star*night*smoothstep(.01,.28,dir.y)*float3(.703,.815,1.);
                color=lerp(color,lerp(float3(.913,.83,.686),float3(.11,.171,.362),night),cover*.88);
                float3 disc=lerp(float3(1.,.76,.448),float3(.405,.685,1.),night);
                float radius=lerp(.060+.02*dusk,.032,night);
                float edge=cos(radius);
                color+=disc*(.07*pow(s,6.)+.31*pow(s,114.)+1.6*smoothstep(edge-.00008,edge,s));
                color+=night*float3(.016,.76,.802)*pow(s,397.);
                float dots=sin(dot(i.p.xy,float2(.595,.245)))+cos(dot(i.p.xy,float2(.595,-.245)));
                color*=1.-(.065+.121*dusk)*smoothstep(1.14,1.7,dots);
                uint2 xy=(uint2)i.p.xy;
                uint rank=((xy.x^xy.y)&1u)*8u+(xy.y&1u)*4u+((xy.x^xy.y)&2u)+(xy.y&2u)/2u;
                float dither=(rank/15.-.5)*.020;
                color=lerp(color,pow(max(0.,sqrt(color)+dither),2.),night);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
