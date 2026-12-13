Shader "Drywake/Spindrift"
{
    Properties
    {
        _Print ("Contour pass", Float) = 0
        [HideInInspector] _PlateDepth ("Driver depth", 2D) = "black" {}
        [HideInInspector] _PlateColor ("Driver colour", 2D) = "black" {}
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
            float4 _Sounding;
            #include "WaterLight.hlsl"
            float3 _Daystar, _FloodWind;
            struct Varying { float4 p:SV_POSITION; float4 c:COLOR; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; float2 plume:TEXCOORD2; };
            float saltNoise(float2 p);
            // Long wind patches shear shorter crests. Use the same domain
            // for the wake mesh, the lake and the reflection normal.
            float SwellHeight(float2 q,float t)
            {
                float2 fetch=q*float2(.043,.061)+float2(.054,-.073)*t;
                float2 bend=float2(saltNoise(fetch),saltNoise(fetch.yx*1.46+8.5))-.5;
                float2 field=q+9.5*bend;
                float2 crossFlow=float2(dot(field,float2(.093,.039)),dot(field,float2(-.054,.127)));
                return .43*(saltNoise(crossFlow-float2(.22,.076)*t)-.5)
                      +.19*(saltNoise(field.yx*float2(.19,.066)+float2(.13,-.08)*t)-.5);
            }
            float3 LakeSwell(float2 q,float t)
            {
                float2 delta=float2(.38,0.);
                float h=SwellHeight(q,t);
                return float3(h,(SwellHeight(q+delta,t)-h)/delta.x,(SwellHeight(q+delta.yx,t)-h)/delta.x);
            }
            float SwellAmount(float2 q)
            {
                float2 radial=(q-float2(110.,1580.))/float2(740.,730.);
                return (1.-smoothstep(.91,1.,dot(radial,radial)))*smoothstep(.3,5.,distance(q,_WorldSpaceCameraPos.xz));
            }

            Varying Vert(float3 p:POSITION, float4 c:COLOR, float4 uv:TEXCOORD0)
            {
                Varying o;
                o.world = TransformObjectToWorld(p);
                if(_Print>4.5 && _Print<6.5 && o.world.z>820.)
                    o.world.y+=SwellHeight(o.world.xz,_Almanac.z)*SwellAmount(o.world.xz);
                o.p = TransformWorldToHClip(o.world);
                o.c = c;
                o.uv = uv.xy;
                o.plume = uv.zw;
                return o;
            }
            float eyeDistance(uint2 pixel)
            {
                // The full-size opaque copy is bound before transparent particles.
                // Use Ochre's eye distance here too, so the road fades through a
                // dust plume even when the camera depth copy omits that road.
                float encoded=LOAD_TEXTURE2D_X(_CameraOpaqueTexture,pixel).a;
                if (encoded>0. && encoded<.9999) return PlateRange*encoded;
                return LinearEyeDepth(LoadSceneDepth(pixel),_ZBufferParams);
            }
            float saltHash(float2 p)
            {
                float3 f=frac(p.xyx*float3(.1031,.11369,.13787));
                f+=dot(f,f.yxz+19.19);
                return frac((f.x+f.y)*f.z);
            }
            float saltNoise(float2 p)
            {
                float2 cell=floor(p),f=frac(p);
                f=f*f*(3.-2.*f);
                return lerp(lerp(saltHash(cell),saltHash(cell+float2(1,0)),f.x),
                    lerp(saltHash(cell+float2(0,1)),saltHash(cell+1.),f.x),f.y);
            }
            // Trace into the opaque plate for nearby reeds, vehicles and pier
            // walls. Reject foreground occluders. Fall back to sky off screen.
            float3 reflection(float3 p,float3 ray,float3 sky,float range)
            {
                if (range>86. || ray.y<.025) return sky;
                float4 start=TransformWorldToHClip(p+float3(0.,.034,0.));
                float4 stepCS=mul(UNITY_MATRIX_VP,float4(ray,0.));
                float travel=0., span=.38;
                [loop] for (int k=0;k<9;k++)
                {
                    travel+=span;
                    float4 probe=start+stepCS*travel;
                    float2 uv=probe.xy*(.5/probe.w)+.5;
                    #if UNITY_UV_STARTS_AT_TOP
                        uv.y=1.-uv.y;
                    #endif
                    float2 borders=min(uv,1.-uv);
                    float margin=min(borders.x,borders.y);
                    if (margin<0. || probe.w<=0.) break;
                    float4 hit=LOAD_TEXTURE2D_X(_CameraOpaqueTexture,(uint2)(uv*_ScaledScreenParams.xy));
                    float delta=probe.w-hit.a*PlateRange;
                    if (delta>=0. && hit.a>0. && hit.a<.999)
                    {
                        float fit=1.-smoothstep(.84,1.53,delta/span);
                        float fade=smoothstep(.0,.08,margin)*(1.-smoothstep(42.,86.,range));
                        float3 tint=min(hit.rgb,1.45)*float3(.74,.9,1.);
                        return lerp(sky,tint,.81*fit*fade*smoothstep(.025,.12,ray.y));
                    }
                    span*=1.66;
                }
                return sky;
            }
            // Flow coordinates are attached to each nozzle. Large eddies roll
            // out into smaller curls as the gas expands and cools.
            half4 Flame(Varying i)
            {
                float t=i.uv.y, side=i.plume.x, phase=i.plume.y;
                bool inner=i.uv.x>2.5;
                float clock=_Almanac.z;
                float2 q=float2(side*1.92+phase,t*6.4-clock*(inner?8.7:6.2));
                float2 curl=float2(saltNoise(q*.86+float2(0,clock*1.8)),
                    saltNoise(q*.94+float2(13.,-clock*.93)))-.5;
                q+=curl*1.37;
                float billow=saltNoise(q);
                float flake=saltNoise(q*2.55+curl*.85+float2(clock*.78,0));
                float fine=saltNoise(q*5.95+flake*1.4);
                float grain=(billow-.5)*.61+(flake-.5)*.28+(fine-.5)*.11;
                float swirl=smoothstep(0.,.36,t);
                float r=abs(side+curl.x*swirl*.31);
                float reach=.61-.16*t+grain*(.29+swirl*.68);
                float tail=t-grain*.53*swirl;
                float edge=reach-r-.53*smoothstep(.62,1.03,tail);
                float fuel=smoothstep(-.17,.165,edge);
                float fade=(1.-smoothstep(.76,1.,t))*(1.-smoothstep(.67,.985,tail));
                float halo=(1.-smoothstep(.22,1.,r))*.28;
                float density=saturate(fuel*(inner?.94:.82)+halo)*fade;
                // Keep blue at the exit. White sheets split into gold,
                // orange and finally red tongues with cooler outer edges.
                float cooling=t+(inner?-.055:.035)+r*.13-grain*.29*swirl;
                float3 gas=lerp(float3(.015,.19,1.61),float3(.11,.76,1.95),smoothstep(.01,.19,cooling));
                gas=lerp(gas,float3(1.86,1.48,.85),smoothstep(.175,.345,cooling));
                gas=lerp(gas,float3(1.98,.56,.028),smoothstep(.31,.495,cooling));
                gas=lerp(gas,float3(1.83,.143,.005),smoothstep(.46,.69,cooling));
                gas=lerp(gas,float3(1.18,.018,.002),smoothstep(.64,.87,cooling));
                return half4(gas*(.84+.55*grain+.21*fuel),density*i.c.a);
            }
            // Only the lake can be seen from below. Fade its ceiling into
            // the same medium as the rock instead of exposing a bright lid.
            half4 UnderLake(float3 view,float range,float3 n,float crest,float3 white)
            {
                float night=_Almanac.x;
                float window=smoothstep(.58,.8,-dot(view,n));
                float3 ceiling=lerp(float3(.004,.106,.163),float3(.27,.88,.79),window);
                float light=pow(saturate(dot(-view,normalize(_MainLightPosition.xyz+float3(0.,.46,0.)))),18.);
                ceiling+=white*(crest+.57*light);
                ceiling*=1.-.82*night;
                float cover=smoothstep(10.,lerp(81.,43.,_Sounding.y),range);
                float3 veil=WaterVeil(_WorldSpaceCameraPos,-view,_Sounding,night,_Almanac.z);
                return half4(lerp(max(0.,ceiling),veil,cover),lerp(.96-.18*window,1.,cover));
            }
            // Keep Saltbed's ink and reflections. Displace a fraction of the
            // transmitted light, never pulling a foreground hull into the water.
            half4 RefractLake(Varying i,float3 view,float3 n,float eye,float path,float3 color,float opacity)
            {
                float2 normalVS=mul((float3x3)UNITY_MATRIX_V,float3(n.x,0.,n.z)).xy;
                float2 deflect=normalVS+float2(0.,.58*dot(n.xz,view.xz));
                #if UNITY_UV_STARTS_AT_TOP
                    deflect.y=-deflect.y;
                #endif
                float2 sampleUV=i.p.xy/_ScaledScreenParams.xy-deflect*min(.113,.52*path/eye);
                float2 margins=min(sampleUV,1.-sampleUV);
                float4 under=SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture,sampler_LinearClamp,sampleUV,0.);
                float safe=smoothstep(.002,.016,min(margins.x,margins.y));
                safe*=smoothstep(.04,.61,under.a*PlateRange-eye)*(1.-step(.995,under.a));
                float transmit=(1.-opacity)*exp(-.075*max(0.,path-2.));
                float bend=.76*safe*smoothstep(.05,.56,path);
                float alpha=1.-transmit*(1.-bend);
                return half4((color*(1.-transmit)+under.rgb*transmit*bend)/max(.01,alpha),alpha);
            }
            half4 Frag(Varying i):SV_Target
            {
                if (_Print>7.5)
                {
                    float r2=dot(i.uv,i.uv);
                    if(i.plume.x>1.5)
                        return half4(i.c.rgb,i.c.a*exp(-4.6*r2)*saturate(1.-r2));
                    float disk=1.-smoothstep(.38,1.,r2);
                    float rim=smoothstep(.21,.66,r2);
                    float cap=saturate(.52+i.uv.y*.46-i.uv.x*.33);
                    float alpha=i.plume.x>.5 ? disk*(.12+rim*.88+pow(cap,6.)) : disk;
                    return half4(i.c.rgb*(.94+cap*.64),i.c.a*alpha);
                }
                if (_Print>6.5) return half4(i.c.rgb*1.5,i.c.a);
                if (_Print>4.5)
                {
                    float3 view=_WorldSpaceCameraPos-i.world;
                    float distanceToEye=max(.01,length(view));
                    view/=distanceToEye;
                    float2 q=i.world.xz;
                    float t=_Almanac.z;
                    float night=_Almanac.x, dusk=_Almanac.y;
                    float2 fetch=float2(dot(q,float2(.944,.33)),dot(q,float2(-.33,.944)));
                    bool lake=q.y>820.;
                    float footprint=max(length(ddx(fetch)),length(ddy(fetch)));
                    float reach,shear,swell,resolved,curl,chop,foamSeed;
                    if(lake)
                    {
                        // Long bank-to-bank swells carry shorter broken ridges.
                        // The crest, shoulder and cap drift at separate rates.
                        float2 drift=fetch*float2(.101,.151)+float2(-.095,.064)*t;
                        float2 gust=float2(saltNoise(drift),saltNoise(drift.yx*1.71+8.45))-.5;
                        float2 patchUV=fetch+gust*float2(3.15,1.76);
                        reach=.5+gust.x;
                        float2 crest=patchUV*float2(.89,.44)-float2(.59,.14)*t;
                        shear=saltNoise(crest);
                        float2 shoulder=patchUV*float2(1.48,.82)+float2(-.82,.19)*t+shear*.68;
                        float ridge=saltNoise(shoulder);
                        float side=saltNoise(shoulder.yx*float2(.86,1.62)-.43*t);
                        float spray=saltNoise(shoulder*float2(2.61,1.85)+float2(.27,-.56)*t);
                        float cap=1.-smoothstep(.054,.26,footprint);
                        resolved=1.-smoothstep(.16,.93,footprint);
                        swell=(shear-.5)*2.97*(1.-smoothstep(.35,1.78,footprint));
                        curl=(ridge-.5)*2.55*resolved+(spray-.5)*.89*cap;
                        chop=(side-.5)*2.48*resolved;
                        foamSeed=lerp(.50,spray,cap);
                    }
                    else
                    {
                        reach=saltNoise(fetch*float2(.24,.18)-float2(.16*t,0));
                        shear=saltNoise(fetch*float2(1.13,.74)-float2(.43*t,0)+reach*1.6);
                        // Break each long crest into independently lit stretches.
                        // Filter the small folds before they collapse to one pixel.
                        swell=sin(fetch.x*2.16-t*2.74+5.*reach+2.3*shear);
                        float2 foldUV=fetch*float2(2.56,1.09)-float2(.95*t,.08*t)+float2(shear,reach);
                        float fold=(saltNoise(foldUV)-.5)*(1.-smoothstep(.084,.29,footprint));
                        float phase=fetch.x*11.8+1.45*swell+5.2*shear+6.2*reach-t*5.+4.4*fold;
                        resolved=1.-smoothstep(.45,2.5,fwidth(phase));
                        curl=sin(phase)*resolved*(.33+.86*reach);
                        float crossWave=fetch.y*8.7+fetch.x*4.3-t*3.1+1.2*swell+8.*shear;
                        chop=(.43*cos(crossWave)+1.52*fold)*(1.-smoothstep(.45,2.5,fwidth(crossWave)));
                        float grainsUV=saltNoise(fetch*float2(5.8,1.86)+shear*2.4-float2(t*1.6,0.));
                        foamSeed=lerp(grainsUV,.5,smoothstep(.046,.19,footprint));
                    }
                    float3 white=lerp(float3(.89,1.,.985),float3(.12,.66,.98),night);
                    if (_Print>5.5)
                    {
                        float across=i.c.r>.5 ? (length(i.uv*2.-1.)-.77)*3.4 : i.uv.x*2.-1.;
                        across+=.17*curl+.08*chop;
                        float beads=saltNoise(fetch*float2(10.,8.)+2.*shear-float2(t*.45,0.));
                        float grains=lerp(beads,.5,smoothstep(.025,.091,footprint));
                        float lather=smoothstep(.30,.75,.64*foamSeed+.36*grains+.12*curl);
                        float rim=1.-smoothstep(.07,.33,abs(across-.29));
                        float foam=(1.-smoothstep(.23,.92,abs(across)))*(.25+.47*foamSeed+.14*chop);
                        return half4(white*(.48+rim*.53),i.c.a*saturate((rim*.69+foam)*(.32+.9*lather)));
                    }
                    // Saltbed and Sounding share the same wind, sky, glints,
                    // foam and pigment. Only open water carries a long swell.
                    float wind=.54+.069*length(_FloodWind.xz);
                    float2 slope=float2(.052*swell+.068*curl,.035*swell+.059*chop)*wind;
                    if(lake)
                        slope-=.94*LakeSwell(q,t).yz*SwellAmount(q)*(1.-smoothstep(.92,8.,footprint));
                    float3 n=normalize(float3(slope.x,1.,slope.y));
                    if(lake && _WorldSpaceCameraPos.y<0.)
                        return UnderLake(view,distanceToEye,n,.17*reach+.053*curl+.071*chop,white);
                    float3 bounced=reflect(-view,n);
                    float gleam=pow(saturate(dot(bounced,_Daystar)),74.);
                    float fresnel=pow(1.-saturate(dot(view,n)),3.);
                    float eye=max(.01,LinearEyeDepth(i.p.z,_ZBufferParams));
                    float path=max(0.,eyeDistance((uint2)i.p.xy)-eye)*distanceToEye/eye;
                    float depth=path*abs(view.y);
                    float bank=1.-smoothstep(.003,.039,depth+.011*curl);
                    float lace=smoothstep(.39,.83,foamSeed+.12*chop);
                    float3 sky=lerp(float3(.245,.601,.867),float3(.98,.274,.095),dusk);
                    sky=lerp(sky,float3(.093,.232,.49),night);
                    float3 reflected=reflection(i.world,reflect(-view,normalize(lerp(float3(0,1,0),n,.41))),sky,distanceToEye);
                    float3 blue=lerp(float3(.012,.116,.145),float3(.069,.047,.132),dusk);
                    blue=lerp(blue,float3(.003,.022,.102),night);
                    if(lake)
                    {
                        // Tint the drop-off gently. Anchor it to the shelf so
                        // passing schools cannot paint new shallows above them.
                        float radius=length((q-float2(110.,1580.))/float2(740.,730.));
                        float shelf=max(0.,(1.-radius)*156.);
                        blue*=lerp(float3(1.,1.06,1.),float3(.84,.78,1.09),smoothstep(1.,14.,shelf));
                    }
                    blue*=.68+.68*reach;
                    float facet=smoothstep(.34,.81,curl)*smoothstep(.41,.88,foamSeed+.23*chop)*resolved;
                    float3 color=lerp(blue,reflected,saturate(.11+.59*fresnel+.08*swell+.22*curl+.21*(shear-.45)));
                    color+=white*(.29*facet+gleam*1.58);
                    color=lerp(color,white,.57*bank*lace);
                    color=lerp(color,sky,.48*smoothstep(50.,220.,distanceToEye));
                    float blend=.18+.45*smoothstep(.005,.34,depth)+.24*fresnel+.31*gleam;
                    float opacity=saturate(blend*(1.-.53*bank)+.36*bank*lace);
                    if(lake) return RefractLake(i,view,n,eye,path,color,opacity);
                    return half4(color,opacity);
                }
                if (_Print>3.5)
                {
                    // A hard mineral face and inked lip remain readable between
                    // the tyre and its soft plume. Fade chips against the road.
                    float2 chip=i.uv*2.-1.;
                    float edge=max(abs(chip.y)*1.26,abs(chip.x+.31*chip.y)+.22*abs(chip.y));
                    float aa=clamp(fwidth(edge),.05,.42);
                    float opacity=1.-smoothstep(.83-aa,.83+aa,edge);
                    float rim=smoothstep(.49-aa,.64+aa,edge);
                    float3 stone=i.c.rgb*i.c.rgb*lerp(.79,1.46,step(.12,chip.y));
                    float mineral=smoothstep(.08,.35,i.c.r-i.c.b);
                    stone+=mineral*float3(.24,.124,.013)*step(.12,chip.y);
                    stone=lerp(stone,float3(.031,.008,.028),rim*.95);
                    stone*=lerp(float3(1.,1.,1.),float3(.31,.51,1.1),_Almanac.x);
                    float contact=saturate((eyeDistance((uint2)i.p.xy)-LinearEyeDepth(i.p.z,_ZBufferParams))*16.);
                    return half4(stone,saturate(i.c.a*(1.+.45*mineral))*opacity*contact);
                }
                if (_Print>2.5)
                {
                    if(i.world.z>799. && i.world.y<0.)
                    {
                        float2 basin=(i.world.xz-float2(110,1580))/float2(740,730);
                        clip(dot(basin,basin)-1.);
                    }
                    if (i.uv.x>1.5) return Flame(i);
                    // The outlet and sparks share the particle material.
                    float3 glow=i.c.rgb*i.c.rgb*2.46;
                    if (i.uv.x>.5)
                    {
                        float2 uv=i.p.xy/_ScaledScreenParams.xy;
                        // Hot air only distorts the plate. A tint here painted
                        // the outline of the entire cone over dark ground.
                        float2 wave=i.p.yx*.165+float2(11.,24.)*_Almanac.z;
                        float2 warp=sin(wave+sin(wave.yx*.57))*3.;
                        glow=SampleSceneColor(uv+warp/_ScaledScreenParams.xy);
                        i.c.a*=.31*(1.-smoothstep(.26,1.,abs(i.plume.x)))*(1.-smoothstep(.34,1.,i.uv.y));
                    }
                    return half4(glow,i.c.a);
                }
                float2 v=i.uv*2.-1.;
                float a=saturate(1.-dot(v,v));
                float3 tint=lerp(i.c.rgb,i.c.rgb*float3(.27,.48,.97),_Almanac.x*.82);
                if (_Print>1.5)
                {
                    // Filter the tread as it recedes. Derivatives must be
                    // measured before wrapping across the edge of each lug.
                    float run=i.uv.y*6.+abs(v.x)*.29;
                    float phase=frac(run)-.5;
                    float blur=clamp(fwidth(run)*.53,.03,.32);
                    float fade=1.-smoothstep(.21,.76,fwidth(run));
                    float tooth=1.-smoothstep(.29-blur,.29+blur,abs(phase));
                    float lip=1.-smoothstep(.02,.052+blur,abs(phase+.29));
                    float tread=lerp(.76,.31+.84*tooth,fade);
                    float3 bed=pow(max(0.,tint),2.2)*.42;
                    bed+=float3(.16,.094,.047)*lip*fade;
                    return half4(bed,i.c.a*tread*(1.-smoothstep(.76,1.,abs(v.x))));
                }
                float feather=sin(v.x*9.+sin(v.y*11.))*sin(v.y*16.-v.x*5.);
                float eye=LinearEyeDepth(i.p.z,_ZBufferParams);
                float fade=smoothstep(0.,.62,eyeDistance((uint2)i.p.xy)-eye);
                // Fade warm airborne grit as the chase camera passes through.
                // Jet exhaust and spray share this billboard and keep their blue.
                if (i.c.r>i.c.b) fade*=smoothstep(2.,4.,eye);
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

            float4 _Sounding;
            #include "WaterLight.hlsl"
            TEXTURE2D_X_FLOAT(_PlateDepth);
            TEXTURE2D_X(_PlateColor);

            float4 FullScreen(uint vertexID : SV_VertexID) : SV_POSITION
            {
                return GetFullScreenTriangleVertexPosition(vertexID);
            }

            float distanceAt(int2 p)
            {
                uint2 q=(uint2)clamp(p, int2(0,0), (int2)_ScaledScreenParams.xy-1);
                // The 64-bit HDR target carries view distance in alpha. A resolved
                // MSAA pixel on the boundary has the coverage-weighted distance.
                // 32-bit colour targets return one here and use the depth copy.
                float encoded=LOAD_TEXTURE2D_X(_PlateColor,q).a;
                if (encoded>0. && encoded<.9999) return PlateRange*encoded;
                float z=LOAD_TEXTURE2D_X(_PlateDepth,q).r;
                // Preserve distant geometry on depth-only targets too.
                return min(_ProjectionParams.z,LinearEyeDepth(z>0. ? z : LoadSceneDepth(q),_ZBufferParams));
            }

            float3 paperAt(float2 uv)
            {
                float3 pigment=SAMPLE_TEXTURE2D_X_LOD(_PlateColor,sampler_LinearClamp,uv,0).rgb;
                return any(pigment>0.) ? pigment : SampleSceneColor(uv);
            }

            // All vectors are in eye metres, with screen Y and a positive depth
            // axis. Use resolved opaque samples so glass, moving suspension and
            // newly exposed stone occlude their neighbours in the same frame.
            float occluder(int2 p,int2 offset,float3 eyeRay,float3 normal,float d,float pixel)
            {
                float z=distanceAt(p+offset);
                float3 v=(z-d)*eyeRay;
                v.xy+=float2(offset)*(z*pixel);
                float d2=dot(v,v);
                // Bias against the half-precision depth step. Reject samples
                // behind the tangent and far across a silhouette.
                float rise=(dot(v,normal)-max(.003,d*.00074))*rsqrt(.00003+d2);
                float falloff=1.-smoothstep(.045,.81,d2);
                return saturate((rise-.095)*1.13)*falloff;
            }

            // Fit the plane in reciprocal depth. Half precision quantizes a
            // bonnet into narrow stairs at a one-pixel baseline. Across a
            // smooth run the symmetric derivative cancels the centre error.
            float tangentSlope(float z,float minusZ,float plusZ)
            {
                float a=z/max(.001,minusZ)-1.;
                float b=1.-z/max(.001,plusZ);
                float closeSlope=abs(a)<abs(b) ? a : b;
                return abs(a-b)<.0024 ? .5*(a+b) : closeSlope;
            }

            float cavity(int2 p,float d,float l,float r,float b,float t,float span)
            {
                if (d>=108.) return 0.;
                float pixel=2./(_ScaledScreenParams.y*abs(UNITY_MATRIX_P._m11));
                float3 ray=float3((p+.5-_ScaledScreenParams.xy*.5)*pixel,1.);
                float2 slope=float2(tangentSlope(d,l,r),tangentSlope(d,b,t))/span;
                float3 normal=normalize(float3(slope,-pixel-dot(slope,ray.xy)));
                float sum=0.;
                // Two fixed rings, rotated relative to one another. No random
                // per-frame rotation or history trails on a flying wheel.
                float2 radius=clamp(float2(.086,.31)/max(.0001,d*pixel),float2(1.5,3.),float2(14.,44.));
                [unroll] for (int i=0;i<4;i++)
                {
                    float2 dir=i==0 ? float2(1,0) : i==1 ? float2(.707,.707) :
                        i==2 ? float2(0,1) : float2(-.707,.707);
                    int2 a=(int2)round(dir*radius.x);
                    int2 c=(int2)round((dir*.924+float2(-dir.y,dir.x)*.383)*radius.y);
                    sum+=occluder(p, a,ray,normal,d,pixel)+occluder(p,-a,ray,normal,d,pixel);
                    sum+=occluder(p, c,ray,normal,d,pixel)+occluder(p,-c,ray,normal,d,pixel);
                }
                float range=smoothstep(.24,.88,d)*(1.-smoothstep(32.,108.,d));
                return range*min(.57,sum*.113);
            }

            half4 Outline(float4 position : SV_POSITION) : SV_Target
            {
                int2 p=int2(position.xy);
                int2 ex=int2(1,0), ey=int2(0,1);
                float d=distanceAt(p);
                float l=distanceAt(p-ex),r=distanceAt(p+ex);
                float b=distanceAt(p-ey),t=distanceAt(p+ey);
                // Half-float depth has a one-in-1024 mantissa. Resolve folds
                // above that floor to suppress stippling on continuous slopes.
                float px=max(.00148*d,2.*d/(_ScaledScreenParams.y*abs(UNITY_MATRIX_P._m11)));

                // One-pixel joints. Subtract the shallower continuous gradient so a
                // receding road, even nearly edge-on, never becomes a black plane.
                float3 left=normalize(float3(d-l,d-b,px));
                float3 right=normalize(float3(r-d,t-d,px));
                float turn=smoothstep(.055,.54,1.-dot(left,right));
                float jump=max(abs(l+r-2.*d),abs(b+t-2.*d));
                float2 slope=min(abs(float2(l,b)-d),abs(float2(r,t)-d));
                float continuous=max(slope.x,slope.y);
                float crease=max(0.,jump-.22*continuous-.00162*d);
                float fold=max(.54*turn*smoothstep(.00089,.0028,jump/max(d,.01)),
                    .73*smoothstep(.021,.39,crease));
                float nearSide=min(d,min(min(l,r),min(b,t)));

                // Ink goes OUTSIDE a nearby solid form. Reject single specks by
                // requiring the neighbour behind the stroke to be foreground too.
                int radius=clamp((int)round(_ScaledScreenParams.y/575.),1,5);
                int inner=radius+2;
                int corner=max(1,(int)round(.71*radius));
                float lWide=distanceAt(p-ex*inner),rWide=distanceAt(p+ex*inner);
                float bWide=distanceAt(p-ey*inner),tWide=distanceAt(p+ey*inner);
                float foreground=min(
                    min(max(distanceAt(p-ex*radius),lWide),
                        max(distanceAt(p+ex*radius),rWide)),
                    min(max(distanceAt(p-ey*radius),bWide),
                        max(distanceAt(p+ey*radius),tWide)));
                float oblique=min(min(distanceAt(p+(ex+ey)*corner),distanceAt(p-(ex+ey)*corner)),
                    min(distanceAt(p+(ex-ey)*corner),distanceAt(p-(ex-ey)*corner)));
                foreground=min(foreground,max(oblique,nearSide));
                // A point on the background has greater eye depth than either
                // foreground tap. Never paint over the foreground silhouette.
                float delta=d-foreground-min(.034*d,radius*continuous);
                float profile=smoothstep(.49,1.77,delta);
                // Attenuate each signal at the distance of the surface that
                // generated it, including ink on a backdrop behind a near object.
                // Keep a fine stroke well beyond the heavy outside stroke.
                // The shoulders of the lake can be several hundred metres out.
                float solid=1.-.76*smoothstep(18.,70.,foreground)-.24*smoothstep(70.,238.,foreground);
                float thread=(1.-.50*smoothstep(45.,188.,nearSide))*
                    (1.-.65*smoothstep(185.,615.,nearSide))*(1.-smoothstep(710.,1350.,nearSide));
                // Trace each source's submerged path. A low camera on the
                // slipway sees dry islands and submerged feet in the same view.
                float3 visible=1.;
                if(_Sounding.x>0. || _WorldSpaceCameraPos.z>750.)
                {
                    float2 ndc=position.xy/_ScaledScreenParams.xy*2.-1.;
                    #if UNITY_UV_STARTS_AT_TOP
                        ndc.y=-ndc.y;
                    #endif
                    float3 ray=mul((float3x3)UNITY_MATRIX_I_V,
                        float3(ndc.x/UNITY_MATRIX_P._m00,ndc.y/UNITY_MATRIX_P._m11,-1.));
                    float3 depths=float3(foreground,nearSide,d);
                    float3 below=max(0.,-_WorldSpaceCameraPos.y-ray.y*depths);
                    float3 fraction=saturate((max(0.,-_WorldSpaceCameraPos.y)+below)/max(.001,abs(ray.y)*depths));
                    // A low, dry basin behind the lake must keep its dry ink.
                    if(_Sounding.x<=0.)
                    {
                        float3 x=(_WorldSpaceCameraPos.x-110.+ray.x*depths)/740.;
                        float3 z=(_WorldSpaceCameraPos.z-1580.+ray.z*depths)/730.;
                        fraction*=1.-smoothstep(1.,1.02,x*x+z*z);
                    }
                    float3 water=depths*length(ray)*fraction*WaterDensity(_Sounding.y,_WorldSpaceCameraPos.z);
                    visible=WaterTail(water)*exp2(-.028*max(0.,water-15.));
                    solid*=visible.x;
                    thread*=visible.y;
                }
                // Trim the dense outer strokes while preserving single-pixel
                // joints. Light level changes strength, never the pixel radius.
                float ink=max(profile*solid*lerp(.84,.90,_Almanac.x),fold*thread);
                float2 uv=position.xy/_ScaledScreenParams.xy;
                float3 paper=paperAt(uv);
                // A narrower printed line between two neighbouring pigments also
                // picks up coplanar hinges, seals and rubbing strips on the body.
                float2 stepUV=1.25/_ScaledScreenParams.xy;
                float3 tint=sqrt(max(0.,paper));
                float3 cx=sqrt(max(0.,paperAt(uv+float2(stepUV.x,0.))))-
                          sqrt(max(0.,paperAt(uv-float2(stepUV.x,0.))));
                float3 cy=sqrt(max(0.,paperAt(uv+float2(0.,stepUV.y))))-
                          sqrt(max(0.,paperAt(uv-float2(0.,stepUV.y))));
                float contrast=smoothstep(.034,.33,max(dot(cx,cx),dot(cy,cy)));
                float reflective=saturate(dot(tint,float3(.28,.55,.17)));
                float creaseInk=contrast*(.82-.48*reflective);
                float pigmentReach=.58*thread;
                ink=max(ink,creaseInk*pigmentReach);
                float glow=smoothstep(.92,1.65,dot(paper,float3(.38,.49,.13)));
                float3 navy=lerp(float3(.009,.004,.024),float3(.001,.0007,.009),_Almanac.x);
                float ao=cavity(p,d,lWide,rWide,bWide,tWide,inner);
                ao*=visible.z;
                float coverage=1.-(1.-ink)*(1.-ao);
                return half4(navy,coverage*(1.-glow*.97));
            }
            ENDHLSL
        }
    }
}
