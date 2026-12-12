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
            half4 Frag(Varying i):SV_Target
            {
                float3 dir=normalize(i.ray);
                float s=saturate(dot(dir,normalize(float3(.81,.72,-.32))));
                float altitude=saturate(dir.y*1.23);
                float3 sand=float3(.819,.606,.436);
                float3 color=lerp(sand,float3(.055,.137,.254),pow(altitude,.67));
                // High feather clouds streak along the same E/NE wind as the dune plumes.
                float2 plane=dir.xz/max(.052,dir.y);
                float2 uv=float2(dot(plane,float2(.94,.34)),dot(plane,float2(-.34,.94)));
                uv=uv*float2(.93,3.6)-float2(_Time.y*.004,0.);
                float veil=weather(uv*.31);
                float filaments=weather(uv+veil*1.7)+weather(uv*3.4+veil)*.46+weather(uv*12.3)*.19;
                float cover=smoothstep(.83,1.39,filaments)*smoothstep(.26,.83,veil)*smoothstep(.07,.32,dir.y);
                color=lerp(color,float3(.86,.792,.685),cover*.4);
                color+=float3(1.,.75,.42)*(.24*pow(s,6.)+.56*pow(s,100.)+3.*smoothstep(.99945,.99956,s));
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
