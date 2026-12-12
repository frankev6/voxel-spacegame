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
                o.p = _Print > .5 && _Print < 1.5 ? float4(p.xy,.5,1) : TransformObjectToHClip(p);
                o.c = c;
                o.uv = uv;
                return o;
            }
            float eyeDistance(float2 uv)
            {
                return LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
            }
            // The second difference rejects a steady gradient on receding roads.
            // Depth breaks receive the wider line, folds only the central stroke.
            half4 contour(float2 xy)
            {
                float2 pixel=rcp(_ScaledScreenParams.xy);
                float2 uv=xy*pixel;
                float d=eyeDistance(uv);
                float2 dx=float2(pixel.x,0.), dy=float2(0.,pixel.y);
                float l=eyeDistance(uv-dx), r=eyeDistance(uv+dx), b=eyeDistance(uv-dy), t=eyeDistance(uv+dy);
                float crease=max(abs(l+r-2.*d),abs(b+t-2.*d))/max(.12,d);
                float weight=smoothstep(.005,.024,crease);
                // Compare screen-space normals inferred independently on each side of
                // the surface. No duplicated normal target or extra geometry submission.
                float spacing=2.*d*pixel.y/UNITY_MATRIX_P._m11;
                float3 n1=normalize(float3(d-l,d-b,spacing));
                float3 n2=normalize(float3(r-d,t-d,spacing));
                float joint=smoothstep(.115,.61,1.-dot(n1,n2));
                float scale=clamp(_ScaledScreenParams.y/435.,1.5,3.6);
                float across=max(max(eyeDistance(uv+dx*scale),eyeDistance(uv-dx*scale)),
                    max(eyeDistance(uv+dy*scale),eyeDistance(uv-dy*scale)));
                float outer=smoothstep(.031,.13,(across-d)/max(.12,d));
                float ink=max(max(.72*weight,.69*joint),.99*outer)*(1.-smoothstep(19.,174.,d));
                float3 color=SampleSceneColor(uv);
                // Only use the opaque copy for emissive rejection. All edges come
                // from native-resolution depth, even with opaque downsampling.
                ink*=1.-smoothstep(.89,1.3,dot(color,float3(.28,.62,.1)));
                return half4(lerp(float3(.005,.002,.019),float3(.001,.0006,.011),_Almanac.x),ink);
            }
            half4 Frag(Varying i):SV_Target
            {
                if (_Print>.5 && _Print<1.5) return contour(i.p.xy);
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
    }
}
