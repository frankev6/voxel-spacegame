Shader "Drywake/Spindrift"
{
    Properties
    {
        _Print ("Contour pass", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZMode ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off ZTest [_ZMode]
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Print;
            CBUFFER_END
            float4 _Almanac;
            struct Varying { float4 p:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; };
            Varying Vert(float3 p:POSITION, float4 c:COLOR, float2 uv:TEXCOORD0)
            {
                Varying o;
                o.p = TransformObjectToHClip(p);
                o.c = c;
                o.uv = uv;
                return o;
            }
            float eyeDistance(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
            }
            half4 Frag(Varying i):SV_Target
            {
                if (_Print>2.5)
                {
                    // A bright enamel-independent core and a refracting outer jet.
                    float3 glow=i.c.rgb*i.c.rgb*2.46;
                    if (i.uv.x>.5)
                    {
                        float2 uv=i.p.xy/_ScaledScreenParams.xy;
                        float2 warp=sin(i.p.yx*.165+float2(11.,24.)*_Almanac.z)*3.;
                        glow=lerp(SampleSceneColor(uv+warp/_ScaledScreenParams.xy),glow,.25);
                    }
                    return half4(glow,i.c.a);
                }
                float2 v=i.uv*2.-1.;
                float a=saturate(1.-dot(v,v));
                float3 tint=lerp(i.c.rgb,i.c.rgb*float3(.27,.48,.97),_Almanac.x*.82);
                if (_Print>1.5)
                {
                    float chevron=frac(i.uv.y*6.+abs(v.x)*.29);
                    float tread=lerp(.39,1.,smoothstep(.19,.31,chevron));
                    return half4(pow(max(0.,tint),2.2)*.42,i.c.a*tread*(1.-smoothstep(.69,1.,abs(v.x))));
                }
                float feather=sin(v.x*9.+sin(v.y*11.))*sin(v.y*16.-v.x*5.);
                float fade=saturate((eyeDistance(i.p.xy/_ScaledScreenParams.xy)-rcp(i.p.w))/.43);
                return half4(tint,a*a*fade*i.c.a*(.92+.17*feather));
            }
            ENDHLSL
        }
        // Invoked explicitly by the driver camera after opaque colour and depth.
        // Screen coordinates and depth are in the same render target orientation.
        // Use integer loads, including on Metal, to avoid UV flips and filtered gaps.
        Pass
        {
            Name "Contours"
            Tags { "LightMode"="DrywakeContours" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always Cull Off ZWrite Off
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex FullScreen
            #pragma fragment Outline
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Print;
            CBUFFER_END
            float4 _Almanac;

            float4 FullScreen(uint vertexID : SV_VertexID) : SV_POSITION
            {
                return GetFullScreenTriangleVertexPosition(vertexID);
            }

            float distanceAt(int2 p)
            {
                uint2 q=(uint2)clamp(p, int2(0,0), (int2)_ScaledScreenParams.xy-1);
                return LinearEyeDepth(LoadSceneDepth(q),_ZBufferParams);
            }

            half4 Outline(float4 position : SV_POSITION) : SV_Target
            {
                int2 p=int2(position.xy);
                int2 ex=int2(1,0), ey=int2(0,1);
                float d=distanceAt(p);
                float l=distanceAt(p-ex),r=distanceAt(p+ex);
                float b=distanceAt(p-ey),t=distanceAt(p+ey);
                float px=max(.00005,2.*d/(_ScaledScreenParams.y*abs(UNITY_MATRIX_P._m11)));

                // One-pixel joints. Subtract the shallower continuous gradient so a
                // receding road, even nearly edge-on, never becomes a black plane.
                float3 left=normalize(float3(d-l,d-b,px));
                float3 right=normalize(float3(r-d,t-d,px));
                float turn=smoothstep(.055,.54,1.-dot(left,right));
                float jump=max(abs(l+r-2.*d),abs(b+t-2.*d));
                float2 slope=min(abs(float2(l,b)-d),abs(float2(r,t)-d));
                float continuous=max(slope.x,slope.y);
                float crease=max(0.,jump-.25*continuous);
                float fold=max(.61*turn,.72*smoothstep(.026,.42,crease));
                float nearSide=min(d,min(min(l,r),min(b,t)));

                // Ink goes OUTSIDE a nearby solid form. Reject single specks by
                // requiring the neighbour behind the stroke to be foreground too.
                int radius=clamp((int)round(_ScaledScreenParams.y/315.),2,6);
                int inner=max(1,radius-2);
                int corner=max(1,(int)round(.71*radius));
                float foreground=min(
                    min(max(distanceAt(p-ex*radius),distanceAt(p-ex*inner)),
                        max(distanceAt(p+ex*radius),distanceAt(p+ex*inner))),
                    min(max(distanceAt(p-ey*radius),distanceAt(p-ey*inner)),
                        max(distanceAt(p+ey*radius),distanceAt(p+ey*inner))));
                float oblique=min(min(distanceAt(p+(ex+ey)*corner),distanceAt(p-(ex+ey)*corner)),
                    min(distanceAt(p+(ex-ey)*corner),distanceAt(p-(ex-ey)*corner)));
                foreground=min(foreground,max(oblique,nearSide));
                float profile=smoothstep(.46,1.72,d-foreground-radius*continuous);
                float solid=1.-smoothstep(13.,54.,foreground);
                float thread=1.-smoothstep(41.,167.,nearSide);
                float ink=max(profile*solid,fold*thread);
                float2 uv=position.xy/_ScaledScreenParams.xy;
                float3 paper=SampleSceneColor(uv);
                float glow=smoothstep(.92,1.65,dot(paper,float3(.38,.49,.13)));
                float3 navy=lerp(float3(.006,.002,.021),float3(.001,.0007,.009),_Almanac.x);
                return half4(navy,ink*(1.-glow*.97));
            }
            ENDHLSL
        }
    }
}
