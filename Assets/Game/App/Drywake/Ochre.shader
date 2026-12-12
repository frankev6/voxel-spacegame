Shader "Drywake/Ochre"
{
    Properties { _Swatch ("Coating", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Swatch;
            CBUFFER_END
            struct Varying {
                float4 clip : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 color : TEXCOORD2;
                float3 local : TEXCOORD3;
            };
            Varying Vert(float3 p:POSITION, float3 n:NORMAL, float4 c:COLOR)
            {
                Varying o;
                o.pos = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.pos);
                o.local = p;
                o.n = TransformObjectToWorldNormal(n);
                o.color = c;
                return o;
            }
            float hash(float3 p) {
                p = frac(p * float3(.1031, .11369, .13787));
                p += dot(p, p.yxz + 19.19);
                return frac((p.x + p.y) * p.z);
            }
            float noise(float3 p)
            {
                float3 i = floor(p), f = frac(p);
                f = f*f*(3.-2.*f);
                float3 x = float3(1,0,0), y = x.zxy, z = y.zxy;
                return lerp(lerp(lerp(hash(i),hash(i+x),f.x),lerp(hash(i+y),hash(i+x+y),f.x),f.y),
                    lerp(lerp(hash(i+z),hash(i+x+z),f.x),lerp(hash(i+y+z),hash(i+x+y+z),f.x),f.y),f.z);
            }
            float3 _Underbody;
            float3 _Hauler;
            half4 Frag(Varying i) : SV_Target
            {
                int kind = (int)round(i.color.a * 255);
                float3 n = normalize(i.n);
                float3 v = _WorldSpaceCameraPos - i.pos;
                float d = max(.01,length(v));
                v /= d;
                float3 paint = i.color.rgb;
                float3 q = i.local;
                float grain = hash(floor(q*115.))-.5;
                float detail = 1.-smoothstep(10.,60.,d);
                if (kind == 5)
                {
                    float wind = q.x*.9+q.z*.3 + 1.14*noise(q*.23) + .4*noise(q*.63);
                    float ripple = sin(wind*19.)*.029+sin(wind*9.)*.016;
                    float grit = noise(q*1.25)-.5;
                    float ridge = sin(q.z*.21+q.x*.8+noise(q*.37)*6.);
                    paint *= .83+.24*noise(q*.082)+.07*grit+.04*ridge+(ripple+.13*grain)*detail;
                    n = normalize(n+float3((ripple+grit*.12)*detail,0,ripple*detail));
                    float lane = abs(abs(q.x)-1.25);
                    float tyre = 1.-smoothstep(.18,.32,lane);
                    float3 ground = i.pos-_Underbody;
                    float3 big = i.pos-_Hauler;
                    paint *= 1.-.56*exp(-dot(ground,ground)*.26);
                    paint *= 1.-.50*exp(-dot(big,big)*.04);
                    paint *= 1.-tyre*(.09+.07*step(0.,sin(q.z*29.+q.x*14.)))*(1.-smoothstep(140.,205.,q.z));
                }
                else if (kind == 6)
                {
                    float lamina = q.y + .56*noise(q*.22) + .13*noise(q*1.5)+.055*noise(q*4.);
                    float grit = noise(q*6.5);
                    float band = noise(float3(lamina*6.,.3,.7));
                    float vein = 1.-smoothstep(.02,.15,abs(frac(lamina*.46)-.22));
                    paint *= (.69 + .26*band+.26*noise(q*.64)+.18*grit + .17*grain*detail);
                    float fissure = abs(noise(q*float3(.9,.34,.94)+grit*.044)-.43);
                    float striation = frac(lamina*9.);
                    paint *= (1.-.57*(1.-smoothstep(.0,.018,fissure))*detail);
                    paint *= 1.-.24*smoothstep(.74,.99,striation)*detail;
                    paint += vein*float3(.12,.091,.054);
                    paint *= .75+.25*smoothstep(.15,.51,grit+band*.3);
                    n = normalize(n+.14*(grit-.5)+.12*grain*detail);
                }
                else
                {
                    if (kind == 2)
                    {
                        paint = _Swatch < .5 ? float3(.78,.258,.115) :
                            _Swatch < 1.5 ? float3(.32,.305,.28) : float3(.96,.74,.35);
                        float bare = smoothstep(.74,.9,noise(q*17)+grain*.34);
                        paint = lerp(paint,float3(.57,.49,.36),bare);
                    }
                    paint *= .91+.13*noise(q*10)+grain*.13*detail;
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                float shade = sun.shadowAttenuation;
                float ndl = saturate(dot(n,sun.direction));
                float3 sky = lerp(float3(.087,.061,.056),float3(.38,.43,.56),n.y*.5+.5);
                float3 col = paint*paint*(sky + float3(1.22,1.,.79)*ndl*shade);
                float rim = pow(1.-saturate(dot(n,v)),4.);
                if (kind < 5)
                {
                    float glint = pow(saturate(dot(n,normalize(v+sun.direction))),38.);
                    col += rim*.066 + glint*shade*float3(1.,.85,.71)*.51;
                    if (kind == 3) col += float3(.12,.21,.28)*(rim+.18);
                    if (kind == 1) col += paint*paint*3.;
                }
                float haze = 1.-exp2(-.00047*max(0.,d-14.)*pow(d,.35));
                float cavern = smoothstep(207.,230.,i.pos.z)*(1.-smoothstep(280.,310.,i.pos.z))*(1.-smoothstep(11.,18.,abs(i.pos.x+4.)))*(1.-smoothstep(10.,20.,i.pos.y));
                float headlamps = saturate(1.-length(i.pos-_Underbody)/17.);
                col *= 1.-.71*cavern;
                col += paint*paint*headlamps*cavern*float3(.64,.76,.9);
                col = lerp(col,float3(.8,.45,.233),saturate(haze));
                return half4(col,1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float3 p:POSITION, float3 n:NORMAL):SV_POSITION
            {
                return TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection));
            }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
