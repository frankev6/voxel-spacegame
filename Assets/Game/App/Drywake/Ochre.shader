Shader "Drywake/Ochre"
{
    Properties
    {
        _Swatch ("Coating", Float) = 0
        _Recovered ("Recovered enamel", Float) = 0
        _Placement ("Workshop validity", Float) = 0
        [HideInInspector] _ShellOrigin ("Shell origin", Vector) = (0,0,0,0)
        [HideInInspector] _CaveVisitor ("Visitor in the shell passage", Vector) = (0,0,0,0)
        [HideInInspector] _OpenSeed ("Seed bloom", Vector) = (0,0,0,0)
        [HideInInspector] _ShellWave ("Crest wave", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        float4 _Almanac, _FloodWind, _RushFocus, _Sounding, _LakeAim, _ForgeState;
        float3 WindAndWake(float3 p,float4 c,float4 uv)
        {
            if (abs(c.a*255.-9.)<.3)
            {
                // Every vertex of a tuft carries the same soil anchor. Grow it
                // continuously out of the ground well before the driver arrives.
                // Use the driver's focus for both the light and the eye passes.
                float t=saturate((distance(uv.zw,_RushFocus.xy)-_RushFocus.z)*_RushFocus.w);
                p.xz+=_FloodWind.xz*(.026+.014*sin(dot(p.xz,float2(.94,.33))-_Almanac.z*3.6))*uv.x;
                p=lerp(p,uv.zyw,t*t*(3.-2.*t));
            }
            // Only the two animals carry this UV flag. Bend in object space
            // so the lit, depth and shadow passes follow the same stroke.
            else if (uv.w == -22.)
            {
                float phase = _Almanac.z*2.9 - .104*p.x;
                p.y += uv.x*sin(phase) - uv.y*cos(phase*.71);
                p.z += uv.z*cos(phase*.54);
            }
            else if (uv.w == -32.)
            {
                p.y+=uv.x*sin(_Almanac.z*uv.z-uv.y);
            }
            else if (uv.w == -33.)
            {
                p.x+=uv.x*sin(_Almanac.z*uv.z+uv.y);
            }
            else if (uv.w == -34.)
            {
                // A slow contraction travels down the lining. All strips share
                // the same rest coordinates so adjacent patches cannot tear.
                float phase = (p.z-1342.)*.31-_Almanac.z*1.164;
                float heave = smoothstep(1343.,1357.,p.z)*(.55+.45*sin(phase));
                p.xy += (float2(110.,-131.)-p.xy)*(.013*heave);
            }
            else if (uv.w == -31.)
            {
                float motion=_Almanac.z*uv.z+uv.y;
                p.x+=uv.x*sin(motion);
                p.y+=uv.x*.28*cos(motion*1.31);
                p.z+=uv.x*.49*cos(motion);
            }
            return p;
        }
        ENDHLSL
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
            float _Swatch, _Recovered, _Placement;
            float4 _ShellOrigin, _OpenSeed, _CaveVisitor;
            float _ShellWave;
            CBUFFER_END
            #include "WaterLight.hlsl"
            float4 _SortingPulse, _LockerLight;
            float4 _ReefLamps[64];
            float MarkerLight(float4 light,float3 world,float3 normal)
            {
                float3 delta=light.xyz-world;
                float r2=dot(delta,delta);
                float incidence=saturate(dot(normal,delta)*rsqrt(.01+r2));
                return light.w*(.18+.82*incidence)*(1.-smoothstep(9.,56.,r2))/(1.+.28*r2);
            }
            struct Varying {
                float4 clip : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 n : TEXCOORD1;
                float4 color : TEXCOORD2;
                float3 local : TEXCOORD3;
            };
            Varying Vert(float3 p:POSITION, float3 n:NORMAL, float4 c:COLOR,float4 uv:TEXCOORD0)
            {
                Varying o;
                o.local=p;
                p=WindAndWake(p,c,uv);
                o.pos = TransformObjectToWorld(p);
                o.clip = TransformWorldToHClip(o.pos);
                if (uv.w > -22.) o.local = p;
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
                    float2 q=cell+.105+.79*float2(hash(float3(id+cell,1.3)),hash(float3(id+cell,4.7)))-uv;
                    float r=dot(q,q);
                    nearest=float2(min(nearest.x,r),min(nearest.y,max(nearest.x,r)));
                }
                return 1.-smoothstep(.008,.065,nearest.y-nearest.x);
            }
            int _RoadLamps;
            float4 _RoadBeam, _RoadAim;
            float headlights(float3 p)
            {
                float3 a=_RoadAim.xyz;
                float3 u=cross(float3(0,1,0),a);
                float3 q=p-_RoadBeam.xyz;
                float forward=dot(q,a);
                float width=max(.12,.23*forward+.35);
                float lateral=abs(dot(q,u))-_RoadAim.w;
                float vertical=dot(q,cross(a,u))+.105*forward;
                float cone=exp2(-(lateral*lateral+2.*vertical*vertical)/(width*width));
                return cone*_RoadBeam.w*smoothstep(0.,1.25,forward)*(1.-smoothstep(10.,46.,forward));
            }
            // Packed sand is continuous over tile boundaries. The visible
            // strata run downwind, with finer crosswind ripples on loose sand.
            float duneNoise(float2 uv)
            {
                float2 id=floor(uv),f=frac(uv);
                f=f*f*(3.-2.*f);
                return lerp(lerp(hash(float3(id,5)),hash(float3(id+float2(1,0),5)),f.x),
                    lerp(hash(float3(id+float2(0,1),5)),hash(float3(id+1.,5)),f.x),f.y);
            }

            // Only the fixed museum has this property. Near the Diver the
            // response rises from the path into the vault. The chamber catches
            // up as a whole when the last arch has been passed.
            float ShellPassage(float3 p)
            {
                float3 v=_CaveVisitor.xyz;
                float thread=sin(.81*p.x+.44*p.y+.51*p.z);
                float ahead=v.z-p.z+.27*abs(v.y-p.y)+.14*abs(v.x-p.x)+.68*thread;
                float run=smoothstep(-16.,-3.,ahead)*(1.-smoothstep(10.,24.,ahead));
                float crest=1.-smoothstep(.35,4.9,abs(ahead-10.3));
                float chamber=(1.-smoothstep(16.,36.,v.z))*(1.-smoothstep(17.,29.,p.z));
                float tide=.93+.07*sin(_Almanac.z*2.12+.34*p.y+thread);
                return (_CaveVisitor.w-1.)*(max(run,chamber)*tide+.53*crest);
            }

            // Same RGB555 pair and angle response as draft.metal. All four
            // bytes of Color32 carry payload, including six bits of the kind.
            float3 Tideglass(float4 packedColor, float3 world, float3 local, float3 n, float3 view)
            {
                uint4 bytes = (uint4)round(packedColor * 255.);
                uint k = (bytes.a << 24) | (bytes.r << 16) | (bytes.g << 8) | bytes.b;
                float3 mint = float3((k>>25)&31u,(k>>20)&31u,(k>>15)&31u)/31.;
                float3 violet = float3((k>>10)&31u,(k>>5)&31u,k&31u)/31.;

                // All moving joints share a common space for the sweep.
                float3 shell = (world-_ShellOrigin.xyz)*_ShellOrigin.w;
                float2 uv = local.xy + local.z*float2(.63,1.63);
                float grit = .30*duneNoise(uv*3.)+.35*duneNoise(uv*18.)+.35*duneNoise(uv*78.);
                float facing = saturate(dot(n,view));
                float shear = .124*sin(dot(shell,float3(2.1,3.3,1.7)))+.07*(grit-.5);
                float phase = view.x+.13*shell.x+.15*(1.-facing)+shear;
                float peak = 1.-smoothstep(0.,.24,abs(phase-.047));
                float3 tint = lerp(mint,violet,smoothstep(-.51,.54,phase));
                float film = .68+.26*facing+.22*(grit-.5);
                // The greeting runs from the brow out along the growth lines.
                // The hue still comes only from the angle of the viewer.
                float r = length(shell-float3(-.26,2.6,1.31));
                float wave = (1.-smoothstep(.03,.47,abs(r-_ShellWave)))*smoothstep(.0,.26,_ShellWave);
                return tint*(film+.17*peak+.74*wave)+.19*peak*min(mint,violet);
            }

            // Components are the mineral tint, ripple slope, dark chips and glints.
            float4 duneRelief(float2 xz,float compact,float3 view,float3 light,float d)
            {
                float2 wind=float2(dot(xz,float2(.944,.33)),dot(xz,float2(-.33,.944)));
                float footprint=max(.0002,max(length(ddx(xz)),length(ddy(xz))));
                float sway=duneNoise(wind*float2(.18,.37));
                float broken=duneNoise(wind*float2(.53,.89)+sway);
                float run=wind.x+.71*sway+.23*broken;
                run+=.9*(duneNoise(xz*.146)-.5);
                float2 bed=float2(wind.x*.68,wind.y*3.4+1.5*sway);
                float dust=duneNoise(bed)*.68+duneNoise(bed*2.17)*.32;
                float iron=smoothstep(.33,.73,dust);
                float circulation=duneNoise(wind*float2(.072,.136));
                float patch=smoothstep(.18,.79,sway*.72+circulation*.28);
                // Asymmetric crests. Fade the tight harmonics before the base wave.
                float phase=run*13.7+2.82*circulation;
                float waveWidth=fwidth(phase);
                float loose=(.18+.69*patch)*(.39+.61*smoothstep(.21,.58,broken))*(1.-.74*compact);
                float coarse=(1.-smoothstep(.41,2.25,waveWidth))*loose;
                float fine=1.-smoothstep(.27,1.03,waveWidth);
                float face=cos(phase)+.48*cos(2.*phase+.85)*fine;
                float ripple=(sin(phase)+.24*sin(2.*phase+.85)*fine)*coarse;
                float mineral=(.5-iron)*.30*(1.-smoothstep(.065,.35,footprint));
                mineral+=(circulation-.5)*.24+ripple*.13;
                // Resolve the slip face beneath the boots. Average the smaller
                // bands progressively before the camera sees a moving moiré.
                float relief=1.-.56*smoothstep(5.,15.,d);
                float4 field=float4(mineral*relief,face*coarse*relief,0,0);
                if (d>47. || footprint>.11) return field;
                float speckle=.7*duneNoise(wind*23.8)+.3*duneNoise(wind*float2(9.,34.));
                field.x+=(speckle-.5)*.35*(1.-smoothstep(.012,.052,footprint));
                // Small embedded stones occur in pockets in the darker deposits.
                // Only the reflection changes with angle. No animated white noise.
                float2 cell=wind*6.8+float2(2.6*broken,3.2*sway);
                float2 id=floor(cell);
                float seed=hash(float3(id,19.));
                float2 jitter=float2(hash(float3(id,72.)),hash(float3(id,87.)))-.5;
                float2 delta=frac(cell)-.5-jitter*.54;
                float2 chip=float2(delta.x+delta.y*jitter.x,delta.y*1.31);
                float edge=max(abs(chip.x),abs(chip.y))+.21*min(abs(chip.x),abs(chip.y));
                float size=.043+.117*seed*seed;
                float aa=clamp(footprint*3.4,.014,.29);
                float visible=(1.-smoothstep(.026,.094,footprint))*(1.-smoothstep(24.,47.,d));
                float inclusion=visible*(1.-smoothstep(size-aa,size+aa,edge))*saturate(size/aa);
                float deposit=smoothstep(.73,.88,seed+.29*iron);
                float resolved=1.-smoothstep(.011,.057,footprint);
                field.z=inclusion*deposit*(.6+.21*step(0.,delta.x))*resolved;
                float3 halfDir=normalize(view+light);
                float angle=dot(jitter,halfDir.xz)+.43*halfDir.y;
                float flash=1.-smoothstep(.015,.083,abs(angle-.32));
                field.w=flash*inclusion*smoothstep(.72,.91,seed)*(.3+.7*resolved);
                return field;
            }
            float3 _Underbody, _Bonnet;
            float3 _Hauler;
            int _TyresDown;
            float4 _TyrePatch[8];
            half4 Frag(Varying i) : SV_Target
            {
                int kind = (int)round(i.color.a * 255);
                float3 n = normalize(i.n);
                float3 v = _WorldSpaceCameraPos - i.pos;
                float d = max(.01,length(v));
                v /= d;
                float3 paint = i.color.rgb;
                float3 q = i.local;
                float grain = (hash(floor(q*115.))-.5)*(1.-smoothstep(.008,.038,length(fwidth(q))));
                float detail = 1.-smoothstep(10.,60.,d);
                float wet=0.,dry=0.,imprint=0.,printLip=0.;
                float4 dunes=0.;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                float sedimentInk=0., ledge=0., beddingLight=0., duneFace=0.;
                if (kind == 5)
                {
                    // The triangle vertices carry hardness, salt and water weights. The same
                    // field at the tyre patch supplies the corresponding physical surface.
                    float hard=paint.r, salt=paint.g;
                    dunes=duneRelief(i.pos.xz,hard,v,sun.direction,d);
                    float grit = noise(q*1.25)-.5;
                    float ridge = sin(q.z*.21+q.x*.8+noise(q*.37)*6.);
                    float drift = noise(q*.016);
                    wet = smoothstep(.12,.95,paint.b+.28*grit);
                    dry=(1.-wet)*(1.-salt);
                    paint = lerp(float3(.995,.812,.545),float3(.849,.53,.312),hard*.75+drift*.22);
                    float scuff=noise(q*float3(3.9,1.,9.1))-.5;
                    paint *= .84+.24*noise(q*.082)+.08*grit+.025*ridge+(.112*scuff+.06*grain)*detail;
                    float lee=dot(n.xz,float2(.944,.33));
                    paint*=1.-smoothstep(.02,.55,lee)*float3(.09,.18,.235)*dry;
                    // The distant rim needs a windward face and a lee even
                    // when the ripple pattern has fallen below one pixel.
                    float slope=smoothstep(.025,.42,length(n.xz));
                    duneFace=dry*slope*(.72*lee+.42*n.z+.55*(drift-.5));
                    float relief=dry*(.122*dunes.y+.071*grit*detail);
                    n = normalize(n+float3(.944*relief,0,.33*relief));
                    if (salt>.001 || wet>.001)
                    {
                        float crust = 0.;
                        if (d<46.)
                        {
                            float2 warp=float2(noise(q*.47),noise(q*.59+2.3));
                            float2 flake=q.xz*float2(1.21,1.46)+.65*warp+.28*grit;
                            crust=efflorescence(flake)*detail*smoothstep(.14,.63,warp.y+.19*grit);
                        }
                        float3 chalk=lerp(float3(.79,.747,.665),float3(.98,.937,.853),drift);
                        float moss=smoothstep(.015,.31,i.color.b+.14*grit);
                        chalk += grain*.107*detail+.094*grit+.073*crust;
                        chalk=lerp(chalk,float3(.49,.451,.271)+grit*.22,moss*.65);
                        paint=lerp(paint,chalk,saturate(salt+.15*grit));
                        // Damp clay and an irregular rind of evaporated salts.
                        float tidemark=1.-smoothstep(.03,.13,abs(wet-.31));
                        float3 clay=lerp(float3(.46,.29,.18),float3(.23,.44,.41),drift);
                        paint=lerp(paint,clay+.14*grit+.11*crust,smoothstep(.02,.57,wet));
                        paint+=float3(.38,.36,.28)*tidemark*(.095+.58*crust);
                    }
                    // Impressions of the broad grader across the eastern haul-road shoulder.
                    // The driven tyres lay their own temporary tracks over this older pass.
                    float centre=154.66-.16*(q.z-72.)-.20*sin(.20*(q.z-70.))+.87*(1.-smoothstep(46.,67.,q.z));
                    float axle=abs(q.x-centre);
                    float lateral=axle-1.44;
                    float wash=(1.-smoothstep(81.,98.,q.z))*smoothstep(4.,29.,q.z);
                    // A depressed bed with angled bites. The sunny edge catches
                    // light above each cut. Sand falls back into the shoulders.
                    float tooth=q.z*8.62+abs(lateral)*.57+.044*scuff;
                    float phase=frac(tooth)-.5;
                    float blur=clamp(fwidth(tooth)*.53,.025,.32);
                    float fade=1.-smoothstep(.21,.76,fwidth(tooth));
                    float width=.193+.023*scuff+.022*grit;
                    float tyre=1.-smoothstep(width-.016,width+.012,abs(lateral));
                    float bite=1.-smoothstep(.259-blur,.259+blur,abs(phase));
                    float ridgeLip=1.-smoothstep(.024,.056+blur,abs(phase+.284));
                    float pressure=saturate(.89+grit*.42+scuff*.59)*tyre*wash*detail;
                    float groove=pressure*lerp(.55,.19+.72*bite,fade);
                    printLip=pressure*ridgeLip*fade;
                    paint*=1.-groove*float3(.52,.73,.79);
                    imprint=groove;
                    dunes.yzw*=1.-tyre*wash*.85;
                    float3 ground = i.pos-_Underbody;
                    float3 big = i.pos-_Hauler;
                    paint *= 1.-.56*exp(-dot(ground,ground)*.26);
                    paint *= 1.-.50*exp(-dot(big,big)*.04);

                }
                else if (kind == 6)
                {
                    // The terrain and loose stone use the same half-metre grain.
                    // Break horizontal courses into unequal runs, offsetting the
                    // vertical fractures so a long shelf never reads as a grid.
                    float2 plane=abs(n.y)>.5 ? q.xz : abs(n.x)>.5 ? q.zy : q.xy;
                    float2 span=max(float2(.0001,.0001),fwidth(plane));
                    float2 cell=floor(plane*2.);
                    float2 seam=.5*abs(frac(plane*2.+.5)-.5);
                    float2 pen=1.-smoothstep(0.,.007+.88*span,seam);
                    float2 visible=1.-smoothstep(.067,.22,span);
                    float bedding=noise(float3(plane.x*.47,floor(plane.y*2.+.5),33.));
                    float crack=hash(float3(floor(plane.x*2.+.5),cell.y,41.));
                    sedimentInk=max(pen.y*visible.y*smoothstep(.24,.69,bedding),
                        pen.x*visible.x*smoothstep(.62,.915,crack));
                    ledge=visible.y*max(0.,1.-abs(seam.y-.022)/(.014+span.y))*smoothstep(.29,.87,bedding);
                    float lamina = q.y + .56*noise(q*.22) + .13*noise(q*1.5)+.055*noise(q*4.);
                    float grit = noise(q*6.5);
                    float band = noise(float3(lamina*6.,.3,.7));
                    float vein = 1.-smoothstep(.02,.15,abs(frac(lamina*.46)-.22));
                    paint *= (.69 + .26*band+.26*noise(q*.64)+.18*grit + .17*grain*detail);
                    float fissure = abs(noise(q*float3(1.12,.63,.94)+grit*.11)-.43);
                    float striation = frac(lamina*9.);
                    paint *= (1.-.39*(1.-smoothstep(.0,.022,fissure))*(.55+.45*detail));
                    paint *= 1.-.24*smoothstep(.74,.99,striation)*detail*(1.-smoothstep(.014,.047,fwidth(lamina)));
                    float mineral=noise(float3(q.x*.07,lamina*.64,q.z*.07));
                    paint=lerp(paint,paint*float3(.77,.86,1.27),smoothstep(.38,.81,mineral));
                    float shelf=smoothstep(.35,.67,n.y);
                    paint=lerp(paint,float3(.939,.687,.414)*(.8+.25*grit),shelf*(.14+.26*band));
                    paint += vein*float3(.12,.091,.054);
                    paint *= .75+.25*smoothstep(.15,.51,grit+band*.3);
                    // Mineral deposits follow the bed around corners. Keep
                    // their broad steps legible in the blue of a tunnel.
                    float oxide=smoothstep(.13,.74,band+.33*(grit-.5));
                    float split=1.-smoothstep(.014,.057+min(.18,fwidth(fissure)),fissure);
                    beddingLight=detail*(.21*(oxide-.52)+.13*vein-.24*split+.26*ledge);
                    n = normalize(n+.14*(grit-.5)+.12*grain*detail);
                }
                else if(kind==10 || kind==11)
                {
                    float mottling=noise(q*1.2)+.47*noise(q*5.33);
                    float growth=sin(10.*q.y+1.54*q.x+4.*mottling);
                    paint*=.82+.2*mottling+.05*growth;
                    paint=lerp(paint,float3(.84,.67,.42),.34*smoothstep(.98,1.19,mottling)*step(.85,growth));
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
                        paint = _Swatch < .5 ? float3(1.,.251,.098) :
                            _Swatch < 1.5 ? float3(.298,.576,.643) : float3(1.,.941,.737);
                        if (_Recovered>.5 && _Swatch<.5)
                            paint = _Recovered<1.5 ? float3(.054,.842,.749) :
                                _Recovered<2.5 ? float3(1.,.742,.067) : _Recovered<3.5 ? float3(.80,.138,.45) :
                                _Recovered<4.5 ? float3(.85,.95,.99) : _Recovered<5.5 ? float3(.47,.82,.26) :
                                _Recovered<6.5 ? float3(.53,.38,1.) : float3(1.,.29,.045);
                        float bare = smoothstep(.74,.9,noise(q*17)+grain*.34);
                        paint = lerp(paint,float3(.57,.49,.36),bare);
                    }
                    paint *= .91+.13*noise(q*10)+grain*.13*detail;
                }
                float shade = sun.shadowAttenuation;
                float ndl = saturate(dot(n,sun.direction));
                float night=_Almanac.x, dusk=_Almanac.y;
                float3 sky=lerp(float3(.062,.036,.106),float3(.302,.389,.569),n.y*.5+.5);
                float3 key=lerp(float3(1.22,1.04,.82),float3(1.74,.562,.245),dusk);
                sky=lerp(sky,sky*float3(1.3,.73,1.12),dusk);
                float3 pigment=pow(max(0.,paint),2.2);
                float reflective=smoothstep(.092,.51,max(paint.r,max(paint.g,paint.b)));
                // Fine directional wear, with the same hard breaks under moonlight.
                if (kind<5 && kind!=1)
                {
                    float chips=noise(q*31.)+.16*grain;
                    float seam=noise(q*float3(54.,173.,42.));
                    pigment*=.71+.35*seam+.17*chips;
                    pigment*=1.-.61*smoothstep(.77,.89,chips);
                }
                float3 day=pigment*(sky+key*ndl*shade);
                if (kind==6)
                {
                    float clay=smoothstep(-.22,.7,n.y+.32*shade);
                    day+=pigment*float3(.714,.393,.241)*(.34+.66*clay)*(1.-.71*dusk);
                    day*=float3(1.19,1.07,1.04);
                    day=lerp(day,day*float3(1.23,.57,.67)+float3(.041,.006,.019),dusk);
                    day+=float3(.104,.042,.013)*ledge*(1.-.48*dusk);
                }
                if (kind<5)
                {
                    float enamel=kind==2 ? .9 : .45;
                    day+=pigment*(float3(.18,.138,.128)+float3(.164,.275,.496)*saturate(dot(n,v)))*enamel;
                    day*=.62+.38*smoothstep(.04,.67,shade*ndl+.43*saturate(n.y));
                    day+=float3(.014,.008,.047)*(1.-ndl*shade);
                    float bounce=saturate(dot(n,normalize(float3(.37,.43,.71))));
                    day+=pigment*float3(.37,.236,.13)*(.19+.81*bounce)*(1.-dusk);
                    float sunset=saturate(dot(n,normalize(float3(.44,.39,.81))));
                    day+=pigment*float3(.99,.72,.46)*dusk*(.24+.76*sunset);
                }
                float3 moon=lerp(float3(.084,.114,.257),float3(.274,.487,.883),ndl*shade);
                float3 nightColor=pigment*moon+float3(.003,.004,.025);
                if (kind<5)
                {
                    float red=smoothstep(.04,.37,pigment.r-pigment.b);
                    float top=smoothstep(-.47,.82,n.y);
                    float warm=smoothstep(.15,.86,dot(n,normalize(float3(-.8,.32,.5))));
                    float skyFill=saturate(.19+.54*top+.21*warm);
                    nightColor*=.36+.5*skyFill;
                    nightColor+=pigment*(float3(.76,.294,.181)*(.095+.92*warm+.48*red)+
                        float3(.096,.247,.39)*skyFill);
                    nightColor+=float3(.003,.002,.017)*(1.-top);
                    float amber=saturate(dot(n,normalize(float3(.82,.17,.52))));
                    nightColor+=pigment*float3(.72,.21,.087)*amber;
                    float falloff=smoothstep(5.,22.,d);
                    nightColor*=lerp(float3(.91,.96,1.),float3(.28,.40,.59),falloff);
                    nightColor+=pigment*float3(.03,.25,.32)*top;
                    nightColor+=float3(.002,.047,.076)*pow(saturate(dot(n,normalize(float3(-.7,.52,-.48)))),5.);
                    float side=saturate(dot(n,normalize(float3(-.83,.132,-.43))));
                    nightColor+=float3(.006,.189,.265)*smoothstep(.74,.97,side)*(.07+.93*top)*reflective;
                    nightColor*=1.-.36*(1.-top)*(1.-red);
                    nightColor+=float3(.063,.012,.017)*pow(amber,6.)*(.29+.71*reflective);
                }
                if (kind==5 || kind==6)
                {
                    float albedo=dot(paint,float3(.43,.47,.1));
                    nightColor=albedo*albedo*lerp(float3(.042,.043,.194),
                        float3(.113,.282,.684),ndl*shade)+float3(.021,.019,.085);
                    uint2 xy=(uint2)i.clip.xy;
                    uint rank=((xy.x^xy.y)&1u)*8u+(xy.y&1u)*4u+((xy.x^xy.y)&2u)+(xy.y&2u)/2u;
                    float dither=(rank/15.-.5)*.020;
                    nightColor=round(max(0.,sqrt(nightColor)+dither)*23.)/23.;
                    nightColor*=nightColor;
                }
                float3 col=lerp(day,nightColor,night);
                float rim = pow(1.-saturate(dot(n,v)),4.);
                if (wet>.001)
                {
                    float glaze=pow(saturate(dot(n,normalize(v+sun.direction))),155.);
                    col=lerp(col,lerp(float3(.74,.822,.894),float3(.114,.264,.61),night),wet*(.04+.49*rim));
                    col+=glaze*wet*shade*2.;
                }
                if (kind < 5 || kind == 7 || kind == 8)
                {
                    float glint = pow(saturate(dot(n,normalize(v+sun.direction))),38.);
                    if (kind >= 7) glint*=.47;
                    col+=rim*lerp(float3(.035,.043,.068),float3(.044,.386,.704),night)*
                        smoothstep(-.42,.93,n.y+dot(n,sun.direction)*.5);
                    col+=glint*shade*lerp(float3(1.,.85,.71),float3(.17,.57,1.),night)*.54;
                    if (kind == 3) col += float3(.093,.17,.267)*(rim+.13);
                    if (kind == 1) col += pigment*3.;
                    else
                    {
                        // Broad amber bounce from the canyon walls, then a narrow
                        // sky reflection where enamel rolls around a worn edge.
                        float3 reflectedDir=reflect(-v,n);
                        float copper=smoothstep(.73,.984,dot(reflectedDir,normalize(float3(.71,.19,.68))));
                        float blue=smoothstep(.762,.988,dot(reflectedDir,normalize(float3(-.87,.34,-.27))));
                        float alloy=saturate(.167+1.11*paint.b)*(.093+.907*reflective);
                        col+=alloy*float3(.177,.072,.023)*copper*(.81+.28*dusk);
                        col+=alloy*lerp(float3(.017,.073,.119),float3(.014,.193,.274),night)*blue;
                    }
                }
                float passage=0.;
                if (_CaveVisitor.w>0.)
                {
                    float3 localMetres=i.pos-_ShellOrigin.xyz;
                    passage=ShellPassage(localMetres);
                    // Cool skylight and a bounce across the bedding under each lit arch.
                    float seam=.5+.5*sin(localMetres.z*.7+localMetres.y*.29+localMetres.x*.19);
                    float3 scatter=lerp(float3(.066,.026,.185),float3(.012,.225,.279),seam);
                    float exposure=.39+.61*saturate(.45+.48*n.y+.25*n.z);
                    col+=passage*exposure*scatter*(.17+1.9*pigment);
                }
                if ((kind & 192) == 128)
                {
                    // The study mixes display colours. Decode once before the
                    // atmospheric passes and keep the normal emission protection.
                    pigment=pow(max(0.,Tideglass(i.color,i.pos,q,n,v)),2.2);
                    col=pigment*(_CaveVisitor.w>0. ? .077+2.1*passage : 1.72);
                    kind=1;
                }
                if (_OpenSeed.w>0.)
                    col+=float3(1.,.269,.052)*MarkerLight(_OpenSeed,i.pos,n)*1.65;
                float haze=1.-exp2(-.00018*max(0.,d-14.)*pow(d,.35)-.33*smoothstep(15.,150.,d));
                float cavern=smoothstep(206.,231.,i.pos.z)*(1.-smoothstep(282.,311.,i.pos.z))*
                    (1.-smoothstep(12.,20.,abs(i.pos.x)))*(1.-smoothstep(10.,20.,i.pos.y));
                float workshop=(1.-smoothstep(19.,27.,abs(i.pos.x)))*
                    (1.-smoothstep(21.,28.,abs(i.pos.z+7.)))*(1.-smoothstep(8.,12.,i.pos.y));
                col*=1.-(.65-.36*night)*cavern;
                float warmth=night*.85+.28;
                // Keep shade close to the chassis when crossing bridges.
                // Let the directional shadow carry a jump.
                float3 hull=i.pos-_Underbody;
                float clearance=max(0.,abs(hull.y)-1.35);
                float pool=dot(hull.xz,hull.xz)+clearance*clearance;
                col+=pigment*(float3(1.2,.78,.39)*headlights(i.pos)*(.14+1.5*max(cavern,night))+
                    float3(.37,.159,.064)*warmth*workshop+
                    float3(.097,.048,.033)*night*exp(-.051*pool));
                if (kind==5)
                {
                    // Local bounced light remains tied to the live body. Retain contact
                    // shadow beneath it, particularly across the transition at sunset.
                    float nearby=exp(-.056*pool);
                    float wash=smoothstep(.11,.53,ndl*shade);
                    float reflected=nearby*(.17+.83*wash);
                    float3 apricot=float3(1.08,.84,.406)*pigment;
                    float3 frost=float3(.012,.164,.327);
                    col+=reflected*(apricot*dusk+frost*night);
                    float3 spill=i.pos-_Underbody-3.34*_Bonnet;
                    float deck=exp(-.061*dot(spill,spill));
                    float flank=exp(-.082*pool);
                    float sunny=smoothstep(.08,.58,shade);
                    float throwLight=(.24+.76*sunny)*max(deck,flank);
                    col+=float3(.389,.244,.073)*dusk*throwLight*saturate(.25+pigment.r);
                    // Ground-level reflection of the low sun on the approach
                    // side of the wheels. Fade with the actual daylight.
                    float3 run=i.pos-_Underbody+1.4*_Bonnet;
                    col+=float3(.68,.35,.125)*dusk*exp(-.083*dot(run,run))*dry;
                    col+=float3(.003,.105,.123)*night*throwLight;
                    col*=lerp(float3(1.,1.,1.),float3(.71,.86,.94),flank*(1.-sunny)*.64);
                    col+=dusk*float3(.274,.129,.026)*flank*(.36+.64*saturate(pigment.r));
                    float scatter=exp(-.24*dot(spill,spill));
                    col*=1.-float3(.052,.187,.235)*scatter;
                    col+=dusk*float3(.136,.062,.003)*flank;
                    col+=night*float3(.448,.012,.009)*scatter;
                    float3 tail=i.pos-_Underbody+3.3*_Bonnet;
                    col+=night*float3(.43,.012,.026)*exp(-.31*dot(tail,tail));
                    col+=night*float3(.006,.117,.239)*exp(-.06*pool);
                    // Preserve cool shadows beneath the vehicle through dusk.
                    float shadePool=exp(-.154*pool-.94*clearance*clearance);
                    col*=1.-.84*shadePool;
                    col+=shadePool*float3(.013,.002,.022);
                    col+=dusk*float3(.055,.052,.073)*(.19+.81*nearby);
                    // The opaque image cannot see through a far sill. Reduce
                    // ambient spill under the chassis while it sits on sand,
                    // releasing it as soon as the body lifts away.
                    float ahead=dot(hull,_Bonnet);
                    float across=dot(hull,hull)-ahead*ahead;
                    float cover=exp(-.39*ahead*ahead-.98*across);
                    col*=1.-cover*(.49*dusk+.44*night)*(.4+.6*wash);
                    // Warm spill along the freight road fades at the foot of each lamp.
                    float row=round((i.pos.z-12.)*.25);
                    float2 lampPos=float2(154.+22.*fmod(row,2.),12.+4.*row);
                    float2 delta=i.pos.xz-lampPos;
                    float footprint=exp(-.41*dot(delta,delta))*step(0.,row)*step(row,11.)*
                        ((_RoadLamps>>(int)clamp(row,0.,11.))&1);
                    col+=night*float3(.094,.082,.114)*footprint;
                    // Sky bounce beneath the sill, with a tighter contact
                    // shadow from the loaded tyres applied below.
                    float3 bounce=lerp(float3(.135,.175,.097),float3(.125,.047,.014),dusk);
                    bounce=lerp(bounce,float3(.036,.069,.192),night);
                    col+=bounce*cover*dry;
                    // Grazing sunset catches the dry grains beyond the back axle.
                    float apron=dry*saturate(.68-.32*ahead)*max(0.,exp(-.047*pool)-exp(-.155*pool));
                    col+=apron*dusk*float3(.34,.193,.047);
                    // Retain grain in warm and blue light pools as well as
                    // in sunlit albedo. The dark side of a ripple stays cool.
                    col*=1.-dry*dusk*float3(.18,.28,.31)*(1.-.6*cover);
                    col*=1.+dry*(dunes.x*float3(.86,1.12,1.23)+.055*dunes.y);
                    float3 mineral=lerp(float3(.153,.035,.016),float3(.015,.021,.077),night);
                    col=lerp(col,mineral,dry*dunes.z);
                    // Keep a cool core in the contact shadow, even inside the warm spill.
                    col*=1.-night*cover*float3(.47,.64,.42);
                    col*=1.-imprint*(.76*night+.36*dusk);
                    col+=printLip*lerp(float3(.19,.086,.034),float3(.033,.062,.113),night);
                    float3 mica=lerp(float3(1.54,1.26,.77),float3(.48,.97,1.48),night);
                    col+=dry*mica*dunes.w*(.23+.77*shade)*(.32+.68*ndl);
                }
                if ((kind>=5 && kind<=8) && pool<220.)
                {
                    float contact=0.;
                    for(int j=0;j<_TyresDown;++j)
                    {
                        float3 delta=i.pos-_TyrePatch[j].xyz;
                        float r2=dot(delta,delta)*_TyrePatch[j].w;
                        contact=max(contact,saturate(1.-r2*1.65));
                    }
                    col*=1.-.82*contact*contact;
                }
                if (kind!=1 && kind<5)
                {
                    // A narrow navy lip at grazing angles complements the screen contours.
                    float lip=1.-smoothstep(.035,.19,saturate(dot(n,v)));
                    float shadeWeight=1.-smoothstep(.026,.228,dot(col,float3(.27,.62,.11)));
                    col*=1.-float3(.14,.32,.21)*shadeWeight*night;
                    if (kind==3)
                    {
                        // Laminated glass remains navy under the cool sky reflection.
                        col=col*float3(.066,.044,.12)+float3(.001,.001,.012);
                    }
                    float rubber=1.-smoothstep(.139,.281,max(paint.r,max(paint.g,paint.b)));
                    float facing=saturate(dot(n,normalize(float3(.73,.24,.52))));
                    float warmRim=smoothstep(.44,.98,facing);
                    col+=float3(.045,.016,.021)*rubber*(.15+warmRim)*(.3+.77*dusk+.54*night);
                    if (kind==4)
                    {
                        float metallic=smoothstep(.1,.48,max(paint.r,paint.b));
                        col+=float3(.155,.055,.029)*metallic*facing*night;
                        col+=float3(.003,.082,.092)*metallic*night*(1.-facing)*saturate(n.y+.35);
                    }
                    col+=float3(.018,.018,.026)*rubber*(.25+.75*saturate(n.y))*(1.-.65*night);
                    col=lerp(col,float3(.004,.002,.016),lip*.92*detail);
                }
                if (kind<5 && kind!=1)
                {
                    // Diffuse fill on the shadow side of distant rubber and steel.
                    float shield=(1.-smoothstep(.04,.30,dot(col,float3(.28,.59,.13))));
                    float farSide=smoothstep(6.,19.,d);
                    col+=float3(.007,.012,.048)*shield*night*(.19+.81*farSide);
                    col+=float3(.013,.009,.015)*shield*farSide;
                    col+=pigment*night*float3(.014,.106,.176)*saturate(n.y+.34);
                    if (kind!=3)
                    {
                        // Recesses lose warm bounce first. Exposed upper edges
                        // still catch cool skylight above a dark cabin.
                        float shelter=(1.-smoothstep(.04,.34,ndl*shade))*(1.-smoothstep(.45,.93,n.y));
                        col*=1.-shelter*float3(.34,.44,.13)*(.65+.35*max(dusk,night));
                        float coolTop=reflective*smoothstep(.58,.9,n.y)*(1.-smoothstep(.36,.76,paint.r-paint.b));
                        col+=float3(.003,.115,.178)*night*coolTop;
                    }
                }
                if (kind==7 || kind==8)
                    col+=float3(.072,.083,.139)*(.12+.88*paint)*(.46+.54*night);
                // A small pool of reflected light below the cyan latch. The
                // light follows the locker in the world and dies with its cell.
                if (_LockerLight.w>.5)
                {
                    float3 offset=i.pos-_LockerLight.xyz;
                    col+=float3(.018,.27,.38)*(.34+.66*night)*exp(-.43*dot(offset,offset));
                }
                float3 horizon=lerp(float3(.99,.523,.249),float3(.833,.201,.096),dusk);
                horizon=lerp(horizon,float3(.064,.128,.381),night);
                // A warm, low veil in the afternoon separates the far side of
                // the valley from the nearer rock beds. Keep moonlit stone blue.
                float basin=smoothstep(18.,127.,d)*(1.-smoothstep(5.,65.,i.pos.y));
                float3 mist=lerp(float3(.79,.411,.198),float3(.67,.139,.094),dusk);
                mist=lerp(mist,float3(.114,.243,.555),night);
                // Cool, sheltered air behind the lip. Restore the normal
                // horizon through the entrance and from outside the valley.
                if (_ShellOrigin.w>0.)
                {
                    float3 eye=_WorldSpaceCameraPos-_ShellOrigin.xyz;
                    float interior=(1.-smoothstep(71.,94.,eye.z))*(1.-smoothstep(21.,37.,abs(eye.x)))*
                        (1.-smoothstep(20.,37.,eye.y))*smoothstep(-25.,-14.,eye.z);
                    float3 vapour=float3(.028,.056,.149);
                    mist=lerp(mist,vapour,interior);
                    horizon=lerp(horizon,vapour,interior);
                    haze*=1.-.61*interior;
                    basin*=1.-.64*interior;
                }
                col=lerp(col,mist,.26*basin);
                // Blue reflected light under the distant dry cliffs keeps
                // successive shelves distinct across the kilometre-wide lake.
                float coast=smoothstep(804.,911.,i.pos.z)*smoothstep(94.,275.,d);
                if (kind==5 && i.pos.z>820. && i.pos.y>0.)
                {
                    // Exposed mineral terraces along the high water mark.
                    float elevation=i.pos.y+.034*i.pos.x+.018*i.pos.z+3.2*noise(i.pos*.034);
                    float banding=.5+.5*sin(elevation*.71+1.77*sin(.18*elevation));
                    float stepEdge=smoothstep(.81,.98,banding)*(1.-smoothstep(1.1,4.7,fwidth(elevation)));
                    float stain=saturate(.57+.25*sin(elevation*.24)+.25*noise(i.pos*.094));
                    float cliff=smoothstep(.06,.52,1.-n.y)*smoothstep(0.,3.,i.pos.y);
                    col*=1.-cliff*(float3(.26,.44,.55)*stain+.22*stepEdge);
                }
                float3 shelf=lerp(float3(.156,.209,.356),float3(.057,.088,.231),night);
                float lee=saturate(.55-.42*dot(n,sun.direction)-.24*n.y);
                col=lerp(col,shelf,coast*(.21+.63*lee));
                col=lerp(col,horizon,saturate(haze*(1.-.34*coast)));
                if (kind==5)
                {
                    float face=duneFace*smoothstep(17.,110.,d)*(1.-.52*haze);
                    col*=1.-face*float3(.27,.37,.43);
                }
                // Sky glimpsed at grazing angles above the hot, dry pan. The
                // broad patches move downwind and vanish when the sun drops.
                if (kind==5 && i.color.g>.52 && d>64. && v.y<.075)
                {
                    float pan=smoothstep(.52,.93,i.color.g)*(1.-wet)*smoothstep(.95,.999,n.y);
                    float heat=pan*(1.-night)*(1.-.82*dusk)*smoothstep(64.,153.,d);
                    float2 thermal=i.pos.xz-float2(.944,.33)*_Almanac.z*1.14;
                    float shimmer=duneNoise(thermal*.025)+.21*duneNoise(thermal*.073);
                    float grazing=smoothstep(-.004,.004,v.y)*(1.-smoothstep(.014,.067,v.y));
                    col=lerp(col,float3(.477,.753,.948),.33*grazing*heat*smoothstep(.38,.89,shimmer));
                }
                if (kind==6)
                {
                    float3 lineColor=lerp(float3(.061,.016,.031),float3(.005,.004,.047),night);
                    float low=1.-smoothstep(6.,33.,i.pos.y);
                    float air=smoothstep(17.,58.,d)*(.11+.21*low)*(1.-.86*night);
                    float3 clay=lerp(float3(.54,.251,.101),float3(.365,.059,.05),dusk);
                    col=lerp(col,clay,air);
                    col*=1.+beddingLight*(.63+.51*night);
                    float lineFade=1.-smoothstep(34.,122.,d);
                    col=lerp(col,lineColor,sedimentInk*lineFade*(.48+.25*night));
                }
                // Suspended brine collects below the lip of the shaft. The
                // local air thins towards the dry plateau and above the rim.
                float2 quay=i.pos.xz-float2(-525.,475.);
                if (quay.x > -114. && quay.x < 72. && abs(quay.y)<72. && i.pos.y<78.)
                {
                    float vapor=(1.-smoothstep(60.,70.,length(quay)))*
                        (1.-smoothstep(59.,78.,i.pos.y));
                    float2 bed=abs(quay+float2(90.,-6.));
                    float grotto=(1.-smoothstep(15.,21.,max(bed.y,bed.x*.85)))*
                        (1.-smoothstep(12.,18.,i.pos.y));
                    float3 saltAir=lerp(float3(.024,.243,.265),float3(.005,.077,.144),night);
                    float scatter=max(vapor,grotto)*smoothstep(3.,109.,d);
                    if (kind==6)
                    {
                        float lightness=dot(col,float3(.26,.64,.10));
                        col=lerp(col,lightness*float3(.35,.87,.98),max(vapor,grotto)*.76);
                    }
                    // The staff is enamel with retroreflective ivory marks.
                    // Use its actual pigment, so cuts and repairs stay visible.
                    if (kind==7 && abs(quay.x)<4.01 && abs(quay.y)<2.01)
                    {
                        float red=smoothstep(.16,.37,i.color.r-i.color.g);
                        float ivory=smoothstep(.10,.19,i.color.r-i.color.b)*step(.44,i.color.g);
                        col+=float3(.48,.014,.003)*red*(1.-.45*night);
                        col+=float3(.96,.75,.34)*ivory;
                        scatter*=.35;
                    }
                    if (kind==7 && grotto>.05)
                    {
                        // Foliage transmits warm light. Vein patches interrupt
                        // the steel finish used for the surrounding skiffs.
                        float leaves=smoothstep(.035,.08,i.color.g-i.color.r)*step(i.color.b*1.6,i.color.g);
                        float fruit=step(1.45*i.color.g,i.color.r)*step(2.35*i.color.b,i.color.g);
                        float mottling=hash(floor(q*9.))*.12+noise(q*3.6)*.47;
                        float3 chlorophyll=pow(max(0.,i.color.rgb),2.2)*float3(1.18,1.42,.76);
                        col=lerp(col,chlorophyll*(.55+mottling+.25*n.y+.14*shade)+.01,grotto*leaves);
                        col+=grotto*fruit*float3(.76,.29,.008)*smoothstep(2.4,3.2,i.pos.y);
                    }
                    if (kind!=1)
                    {
                        col+=float3(.004,.037,.044)*vapor*(1.-.57*night);
                        col+=float3(.111,.057,.012)*grotto*saturate(1.-i.pos.y/14.);
                        col=lerp(col,saltAir,scatter*.75);
                    }
                }
                // Subtle screen-space printed stipple, locked to physical pixels.
                float2 pixel=i.clip.xy;
                float dots=sin(dot(pixel,float2(.69,.27)))+cos(dot(pixel,float2(-.27,.69)));
                float shadow=1.-smoothstep(.035,.34,dot(col,float3(.28,.59,.13)));
                col*=1.-.231*shadow*smoothstep(1.16,1.62,dots);
                col+=(hash(float3(pixel,.334))-.5)*.019*min(1.,4.*col);
                if (kind!=1)
                {
                    col=pow(max(0.,col),1.124);
                    if (kind<5) col*=lerp(float3(.86,.84,.881),float3(.98,1.,1.),saturate(n.y));
                    col=lerp(col,col*float3(1.,.93,.88),dusk*.38);
                }
                if (_SortingPulse.z>0 && i.pos.y<1.12 && i.pos.y>-.6)
                {
                    float radius=length(i.pos.xz-_SortingPulse.xy);
                    float edge=abs(radius-_SortingPulse.z);
                    float wave=(1.-smoothstep(14.8,15.5,radius))*smoothstep(1.,1.5,radius);
                    col+=float3(1.8,.148,.028)*wave*(1.-smoothstep(.10,.36,edge)+.23*saturate(1.-edge));
                }
                if (abs(_Placement)>.5)
                {
                    // Keep paint, tread and the socket face readable under the validity tint.
                    float3 tool=_Placement>0 ? float3(.026,.917,.57) : float3(1.,.034,.13);
                    float lightness=saturate(dot(col,float3(.24,.65,.11)));
                    col=lerp(col,tool*(.40+.76*lightness+.22*rim),.51+.23*rim);
                }
                // Integrate only the submerged part of the view ray. Paint, local wear,
                // illumination and the depth handed to the ink pass survive immersion.
                float3 cam=_WorldSpaceCameraPos;
                float2 lakeBounds=(i.pos.xz-float2(110,1580))/float2(740,730);
                if ((i.pos.y<0 && dot(lakeBounds,lakeBounds)<1.02) || _Sounding.x>0.)
                {
                    float t=_Almanac.z;
                    float sub=max(0.,-i.pos.y);
                    float path=d*saturate((max(0.,-cam.y)+sub)/max(.01,abs(cam.y-i.pos.y)));
                    float deep=smoothstep(6.,75.,sub);
                    float cave=(1.-smoothstep(102.,139.,abs(i.pos.x-110.)))*smoothstep(1060.,1100.,i.pos.z)
                        *(1.-smoothstep(1450.,1490.,i.pos.z))*smoothstep(37.,60.,sub);
                    float chamber=_Sounding.y;
                    float2 slope=WaterSlope();
                    float2 projection=i.pos.xz-slope*i.pos.y;
                    float lightPool=WaterBands(projection,t);
                    float rays=Caustic(projection,t)*(1.-smoothstep(28.,64.,d));
                    float3 lightDir=normalize(float3(slope.x,1.,slope.y));
                    float facing=saturate(dot(n,lightDir));
                    float roof=(1.-cave)*(1.-.89*chamber);
                    float daylight=(1.-night*.84)*(.28+.72*shade)*roof*exp(-.021*sub);
                    float3 fresh=lerp(float3(.18,.79,.81),float3(.079,.36,.66),deep);
                    float3 ambient=lerp(fresh,float3(.081,.162,.266),cave);
                    float3 dye=(col*.69+pigment*(.15+.29*saturate(n.y)))*ambient;
                    float3 causticLight=lerp(float3(.74,1.,.79),float3(.14,.84,1.),deep);
                    float radiance=.28+.81*lightPool+rays*(.65+.87*lightPool);
                    dye+=(.052+pigment)*causticLight*radiance*daylight*(.18+.96*facing);
                    float edgeLight=pow(1.-saturate(dot(v,n)),3.);
                    dye+=float3(.047,.43,.56)*edgeLight*daylight*(.21+.64*facing);
                    float aim=dot(-v,_LakeAim.xyz);
                    float cone=(.33*smoothstep(.73,.97,aim)+.67*smoothstep(.90,.995,aim))*(1.-smoothstep(10.,51.,d));
                    float lamp=cone*(.21+.79*saturate(dot(v,n)))+.34*(1.-smoothstep(0.,7.,d));
                    dye+=lamp*(pigment+.12*col)*float3(1.15,1.1,.91);
                    // A row every 15 metres, with disjoint light radii.
                    // The lamp positions come from surviving marker voxels.
                    if(i.pos.z>879. && i.pos.z<1360. && d<64.)
                    {
                        int pair=2*(int)clamp(round((i.pos.z-887.)/15.),0.,31.);
                        float local=MarkerLight(_ReefLamps[pair],i.pos,n)+MarkerLight(_ReefLamps[pair+1],i.pos,n);
                        dye+=float3(.19,1.38,1.73)*local*(pigment+.054)*(1.-smoothstep(44.,64.,d));
                    }
                    if(kind==7)
                    {
                        float backlit=saturate(dot(-n,lightDir));
                        dye+=pigment*(.23+.71*daylight)*(.41+backlit+.73*edgeLight);
                    }
                    // Rust and cyan separate the tusks from the ridge. Warm
                    // reflected light spreads across nearby rock as the body rises.
                    float blood=chamber*_Sounding.z;
                    float vent=1.-smoothstep(24.,128.,distance(i.pos,_Forge.xyz));
                    float pulse=.71+.36*_Forge.w*_Forge.w;
                    float3 toward=normalize(_Forge.xyz-i.pos+float3(0,.001,0));
                    if(kind==10 || kind==11)
                    {
                        float top=saturate(dot(n,normalize(float3(-.51,.76,-.41))));
                        float cold=saturate(dot(n,normalize(float3(.69,.42,.52))));
                        float low=saturate(dot(n,normalize(float3(-.13,-.74,-.67))));
                        float3 enamel=float3(.14,.124,.18)+float3(1.52,1.22,1.12)*top+
                            float3(.13,.76,1.69)*cold+float3(.75,.092,.028)*low*pulse;
                        float grainCoat=noise(q*2.8)+.47*noise(q*14.);
                        float nick=smoothstep(1.04,1.27,grainCoat)*lerp(.65,.12,smoothstep(1333.,1341.,i.pos.z));
                        float crossRim=saturate(dot(n,normalize(float3(.8,.3,-.41))));
                        dye=lerp(pigment,float3(.69,.57,.46),nick*.35)*enamel
                            +float3(.057,.15,.273)*edgeLight+lamp*pigment*.32;
                        dye+=float3(.017,.089,.18)*pow(crossRim,3.)*(.43+nick);
                        dye*=.67+.42*grainCoat;
                        float throat=smoothstep(1341.,1351.,i.pos.z);
                        float ripple=.5+.5*sin(i.pos.z*.46+t*2.1+noise(i.pos*.2));
                        float back=throat*(.3+.7*ripple*ripple);
                        dye*=lerp(.86+.14*_ForgeState.x,.43,throat);
                        // A cool edge picks out the sleeping horns against the roof.
                        dye+=float3(.062,.226,.29)*smoothstep(-126.,-83.,i.pos.y)*
                            (cold+.41*top+edgeLight)*(1.-throat);
                        dye+=(pigment+.05)*float3(.57,.042,.011)*back*pulse;
                        dye+=float3(.039,.13,.18)*throat*edgeLight*(1.-ripple);
                        // Thin wet highlights catch the rolled shell and the crests
                        // of the soft folds. The grain stays attached to each moving jaw.
                        float gleam=saturate(dot(n,normalize(v+float3(-.44,.65,-.62))));
                        float film=pow(gleam,32.)*(.29+.61*grainCoat);
                        dye+=float3(.32,.22,.19)*film*(.43+.57*detail);
                        float fibre=noise(q*float3(.71,1.43,.29)+grainCoat*.15);
                        dye*=1.+throat*(fibre-.5)*.39;
                        dye+=float3(.09,.021,.014)*throat*pow(saturate(fibre),4.)*ripple;
                        if(kind==11) dye+=pigment*float3(3.8,2.62,2.18)*pulse*lerp(.22+.78*_ForgeState.x,1.,throat);
                    }
                    else
                    {
                        float baseShadow=smoothstep(10.,49.,length((i.pos.xz-_Forge.xz)*float2(.96,1.25)));
                        if(kind==5) dye*=lerp(1.,.13+.87*baseShadow,blood);
                        float bed=(kind==5?.31*baseShadow:1.);
                        dye+=bed*blood*vent*(pigment+.069)*float3(1.43,.14,.056)*pulse*
                            (.27+.73*saturate(dot(toward,n)));
                    }
                    if(kind==1) dye+=pigment*1.78;
                    float3 haze=WaterVeil(cam,-v,_Sounding,night,t);
                    float metres=path*WaterDensity(chamber,cam.z);
                    float3 absorption=lerp(float3(.066,.041,.034),float3(.026,.032,.033),blood);
                    float3 transmission=exp(-metres*absorption*(kind==1 || kind==11?.67:1.))*WaterTail(metres.xxx);
                    if(kind==6)
                    {
                        float lamina=sin(i.pos.y*3.12+.34*i.pos.x+noise(i.pos*.21)*5.);
                        dye*=.71+.21*lamina+.16*noise(i.pos*3.);
                        dye+=float3(.04,.16,.13)*smoothstep(.88,.99,lamina)*daylight*(1.-cave);
                    }
                    if(kind==5)
                    {
                        float ripple=sin(i.pos.x*8.3+i.pos.z*4.2+3.*sin(.62*i.pos.z)+4.*noise(i.pos*.93));
                        dye*=.82+.12*ripple+.19*noise(i.pos*12.);
                    }
                    float3 water=dye*transmission+haze*(1.-transmission);
                    col=lerp(col,water,max(smoothstep(.01,.74,sub),_Sounding.x));
                }
                // Opaque alpha is private until the contour pass. Pack positive
                // linear eye depth, reserving one for sky and distant silhouettes.
                float eyeDepth=-TransformWorldToView(i.pos).z;
                return half4(col,saturate(eyeDepth/PlateRange));
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 p:POSITION,float4 c:COLOR,float4 uv:TEXCOORD0):SV_POSITION
            { return TransformObjectToHClip(WindAndWake(p,c,uv)); }
            half Frag(float4 p:SV_POSITION):SV_Target { return p.z; }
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
            float4 Vert(float3 p:POSITION, float3 n:NORMAL,float4 c:COLOR,float4 uv:TEXCOORD0):SV_POSITION
            {
                p=WindAndWake(p,c,uv);
                return TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection));
            }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
