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
            // Find the two nearest brine crystals in a warped lattice. Their shared edge
            // forms a raised, light rim as the last of the water evaporates.
            float efflorescence(float2 p)
            {
                float2 nearest=10.;
                float2 id=floor(p), uv=frac(p);
                [unroll] for (int z=-1;z<=1;++z)
                [unroll] for (int x=-1;x<=1;++x)
                {
                    float2 cell=float2(x,z);
                    float2 q=cell+.24+.52*float2(hash(float3(id+cell,1.3)),hash(float3(id+cell,4.7)))-uv;
                    float r=dot(q,q);
                    nearest=float2(min(nearest.x,r),min(nearest.y,max(nearest.x,r)));
                }
                return 1.-smoothstep(.008,.065,nearest.y-nearest.x);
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
                float wet=0.;
                if (kind == 5)
                {
                    // The triangle vertices carry hardness, salt and water weights. The same
                    // field at the tyre patch supplies the corresponding physical surface.
                    float hard=paint.r, salt=paint.g;
                    float wind = q.x*.9+q.z*.3 + 1.14*noise(q*.23) + .4*noise(q*.63);
                    float ripple = sin(wind*19.)*.029+sin(wind*9.)*.016;
                    float grit = noise(q*1.25)-.5;
                    float ridge = sin(q.z*.21+q.x*.8+noise(q*.37)*6.);
                    float drift = noise(q*.016);
                    wet = smoothstep(.12,.95,paint.b+.28*grit);
                    paint = lerp(float3(.92,.619,.316),float3(.736,.465,.272),hard*.75+drift*.22);
                    paint *= .83+.24*noise(q*.082)+.07*grit+.04*ridge+(ripple+.13*grain)*detail;
                    n = normalize(n+float3((ripple+grit*.12)*detail,0,ripple*detail));
                    if (salt>.001 || wet>.001)
                    {
                        float crust = 0.;
                        if (d<46.) crust=efflorescence(q.xz*1.26+.12*grit)*detail;
                        float3 chalk=lerp(float3(.79,.747,.665),float3(.98,.937,.853),drift);
                        chalk += grain*.107*detail+.065*grit+.1*crust;
                        paint=lerp(paint,chalk,saturate(salt+.15*grit));
                        paint=lerp(paint,lerp(float3(.22,.463,.498),float3(.57,.777,.809),drift),wet);
                        float capillary=sin(dot(q.xz,float2(11.,4.)) + grit*7.-_Time.y*2.);
                        n=normalize(lerp(n,float3(.018*capillary,1.,.018*grit),wet));
                    }
                    float3 ground = i.pos-_Underbody;
                    float3 big = i.pos-_Hauler;
                    paint *= 1.-.56*exp(-dot(ground,ground)*.26);
                    paint *= 1.-.50*exp(-dot(big,big)*.04);
                    float lane=abs(abs(q.x)-1.25);
                    float tyre=1.-smoothstep(.18,.32,lane);
                    float tread=.09+.07*step(0.,sin(q.z*29.+q.x*14.));
                    paint *= 1.-tyre*tread*smoothstep(15.,25.,q.z)*(1.-smoothstep(140.,205.,q.z));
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
                    float mineral=noise(float3(q.x*.07,lamina*.64,q.z*.07));
                    paint=lerp(paint,paint*float3(.77,.86,1.27),smoothstep(.38,.81,mineral));
                    float shelf=smoothstep(.35,.67,n.y);
                    paint=lerp(paint,float3(.939,.687,.414)*(.8+.25*grit),shelf*(.14+.26*band));
                    paint += vein*float3(.12,.091,.054);
                    paint *= .75+.25*smoothstep(.15,.51,grit+band*.3);
                    n = normalize(n+.14*(grit-.5)+.12*grain*detail);
                }
                else if (kind == 7 || kind == 8)
                {
                    // 1.5 m stamped plates. Stagger the short seams, inset fasteners and
                    // keep the material continuous across exposed quarter-metre voxels.
                    float2 uv=abs(n.y)>.5 ? q.xz : abs(n.x)>.5 ? q.zy : q.xy;
                    uv.x+=.75*fmod(abs(floor(uv.y/1.5)),2.);
                    float2 tileUv=frac(uv/1.5);
                    float2 edge=min(tileUv,1.-tileUv)*1.5;
                    float seam=min(edge.x,edge.y);
                    float rivet=length(edge-.075);
                    float f=max(.002,fwidth(seam));
                    float alloy=hash(float3(floor(uv/1.5),17));
                    float coat=noise(q*4.33)+grain*.16;
                    float corrosion=noise(q*.73);
                    if (kind==8)
                    {
                        float warning=step(.5,frac(uv.x*1.5+uv.y*1.06));
                        paint=lerp(paint,paint*.19,warning);
                    }
                    paint*=.87+alloy*.22+.17*(coat-.5)+.13*grain*detail;
                    paint=lerp(paint,float3(.418,.243,.156),smoothstep(.62,.83,corrosion+.23*(coat-.4))*.72);
                    float wear=smoothstep(.55,.82,coat+grain*.19)*detail;
                    paint=lerp(paint,float3(.78,.716,.617),wear*.29);
                    paint*=.52+.48*smoothstep(.004-f,.012+f,seam);
                    paint+=(.11*(1.-smoothstep(.008,.025+f,abs(seam-.023)))+
                        .32*(1.-smoothstep(.015,.03+f,rivet)))*detail;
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
                if (wet>.001)
                {
                    float glaze=pow(saturate(dot(n,normalize(v+sun.direction))),155.);
                    col=lerp(col,float3(.74,.822,.894),wet*(.04+.49*rim));
                    col+=glaze*wet*shade*2.;
                }
                if (kind < 5 || kind == 7 || kind == 8)
                {
                    float glint = pow(saturate(dot(n,normalize(v+sun.direction))),38.);
                    if (kind >= 7) glint*=.47;
                    col += rim*.066 + glint*shade*float3(1.,.85,.71)*.51;
                    if (kind == 3) col += float3(.12,.21,.28)*(rim+.18);
                    if (kind == 1) col += paint*paint*3.;
                }
                float haze = 1.-exp2(-.00026*max(0.,d-14.)*pow(d,.35));
                float cavern = smoothstep(207.,230.,i.pos.z)*(1.-smoothstep(280.,310.,i.pos.z))*(1.-smoothstep(11.,18.,abs(i.pos.x+4.)))*(1.-smoothstep(10.,20.,i.pos.y));
                float headlamps = saturate(1.-length(i.pos-_Underbody)/17.);
                col *= 1.-.71*cavern;
                col += paint*paint*headlamps*cavern*float3(.64,.76,.9);
                col = lerp(col,float3(.819,.606,.436),saturate(haze));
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
