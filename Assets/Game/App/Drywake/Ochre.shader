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
            int _RoadLamps;
            float4 _Almanac;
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
                    paint = lerp(float3(1.,.731,.438),float3(.83,.426,.225),hard*.75+drift*.22);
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
                    // Impressions of the broad grader across the eastern haul-road shoulder.
                    // The driven tyres lay their own temporary tracks over this older pass.
                    float centre=154.57-.11*(q.z-72.)-.31*sin(.21*(q.z-70.));
                    float axle=abs(q.x-centre);
                    float tyre=1.-smoothstep(.145,.185,abs(axle-1.44));
                    float wash=(1.-smoothstep(81.,98.,q.z))*smoothstep(4.,29.,q.z);
                    float tread=1.-smoothstep(.29,.39,abs(frac(q.z*9.+.41*axle)-.5));
                    float pressure=saturate(.83+grit*.68);
                    float groove=tyre*wash*detail*pressure*(.16+.52*tread);
                    paint*=1.-groove*float3(.85,1.,1.14);
                    float3 ground = i.pos-_Underbody;
                    float3 big = i.pos-_Hauler;
                    paint *= 1.-.56*exp(-dot(ground,ground)*.26);
                    paint *= 1.-.50*exp(-dot(big,big)*.04);

                }
                else if (kind == 6)
                {
                    float lamina = q.y + .56*noise(q*.22) + .13*noise(q*1.5)+.055*noise(q*4.);
                    float grit = noise(q*6.5);
                    float band = noise(float3(lamina*6.,.3,.7));
                    float vein = 1.-smoothstep(.02,.15,abs(frac(lamina*.46)-.22));
                    paint *= (.69 + .26*band+.26*noise(q*.64)+.18*grit + .17*grain*detail);
                    float fissure = abs(noise(q*float3(1.12,.63,.94)+grit*.11)-.43);
                    float striation = frac(lamina*9.);
                    paint *= (1.-.39*(1.-smoothstep(.0,.022,fissure))*(.55+.45*detail));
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
                        paint = _Swatch < .5 ? float3(1.,.251,.098) :
                            _Swatch < 1.5 ? float3(.298,.576,.643) : float3(1.,.941,.737);
                        float bare = smoothstep(.74,.9,noise(q*17)+grain*.34);
                        paint = lerp(paint,float3(.57,.49,.36),bare);
                    }
                    paint *= .91+.13*noise(q*10)+grain*.13*detail;
                }
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.pos));
                float shade = sun.shadowAttenuation;
                float ndl = saturate(dot(n,sun.direction));
                float night=_Almanac.x, dusk=_Almanac.y;
                float3 sky=lerp(float3(.062,.036,.106),float3(.302,.389,.569),n.y*.5+.5);
                float3 key=lerp(float3(1.22,1.04,.82),float3(1.74,.562,.245),dusk);
                sky=lerp(sky,sky*float3(1.3,.73,1.12),dusk);
                float3 pigment=pow(max(0.,paint),2.2);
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
                    day+=pigment*float3(.52,.323,.22)*clay*(1.-.61*dusk);
                    day=lerp(day,day*float3(1.35,.69,.656)+float3(.022,.004,.014),dusk);
                }
                if (kind<5)
                {
                    float enamel=kind==2 ? .9 : .45;
                    day+=pigment*(float3(.18,.138,.128)+float3(.164,.275,.496)*saturate(dot(n,v)))*enamel;
                    day*=.62+.38*smoothstep(.04,.67,shade*ndl+.43*saturate(n.y));
                    day+=float3(.009,.005,.025)*(1.-ndl*shade);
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
                }
                if (kind==5 || kind==6)
                {
                    float albedo=dot(paint,float3(.43,.47,.1));
                    nightColor=albedo*albedo*lerp(float3(.042,.043,.194),
                        float3(.113,.282,.684),ndl*shade)+float3(.016,.014,.064);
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
                    if (kind == 3) col += float3(.12,.21,.28)*(rim+.18);
                    if (kind == 1) col += pigment*3.;
                }
                float haze=1.-exp2(-.00018*max(0.,d-14.)*pow(d,.35)-.33*smoothstep(15.,150.,d));
                float cavern=smoothstep(206.,231.,i.pos.z)*(1.-smoothstep(282.,311.,i.pos.z))*
                    (1.-smoothstep(12.,20.,abs(i.pos.x)))*(1.-smoothstep(10.,20.,i.pos.y));
                float workshop=(1.-smoothstep(19.,27.,abs(i.pos.x)))*
                    (1.-smoothstep(21.,28.,abs(i.pos.z+7.)))*(1.-smoothstep(8.,12.,i.pos.y));
                col*=1.-(.65-.36*night)*cavern;
                float warmth=night*.85+.28;
                float pool=dot(i.pos.xz-_Underbody.xz,i.pos.xz-_Underbody.xz);
                col+=pigment*(float3(1.2,.78,.39)*headlights(i.pos)*(.14+1.5*max(cavern,night))+
                    float3(.37,.159,.064)*warmth*workshop+
                    float3(.097,.048,.033)*night*exp(-.051*pool));
                if (kind==5)
                {
                    // Local bounced light remains tied to the live body. Retain contact
                    // shadow beneath it, particularly across the transition at sunset.
                    float nearby=exp(-.036*pool);
                    float wash=smoothstep(.11,.53,ndl*shade);
                    float reflected=nearby*(.17+.83*wash);
                    float3 apricot=float3(.76,.52,.22)*pigment;
                    float3 frost=float3(.022,.177,.326);
                    col+=reflected*(apricot*dusk+frost*night);
                    float3 spill=i.pos-_Underbody-3.34*_Bonnet;
                    float scatter=exp(-.46*dot(spill,spill));
                    col+=night*float3(.272,.019,.028)*scatter;
                    float3 tail=i.pos-_Underbody+3.3*_Bonnet;
                    col+=night*float3(.38,.016,.036)*exp(-.41*dot(tail,tail));
                    col+=night*float3(.013,.121,.249)*exp(-.065*pool);
                    col*=1.-.55*exp(-.29*pool);
                    col+=dusk*float3(.055,.052,.073)*(.38+.62*nearby);
                    // Warm spill along the freight road fades at the foot of each lamp.
                    float row=round((i.pos.z-12.)*.25);
                    float2 lampPos=float2(154.+20.*fmod(row,2.),12.+4.*row);
                    float2 delta=i.pos.xz-lampPos;
                    float footprint=exp(-.41*dot(delta,delta))*step(0.,row)*step(row,11.)*
                        ((_RoadLamps>>(int)clamp(row,0.,11.))&1);
                    col+=night*float3(.094,.082,.114)*footprint;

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
                    float lip=1.-smoothstep(.035,.215,saturate(dot(n,v)));
                    col=lerp(col,float3(.004,.002,.016),lip*.92*detail);
                }
                float3 horizon=lerp(float3(.99,.523,.249),float3(.833,.201,.096),dusk);
                horizon=lerp(horizon,float3(.064,.128,.381),night);
                col=lerp(col,horizon,saturate(haze));
                // Subtle screen-space printed stipple, locked to physical pixels.
                float2 pixel=i.clip.xy;
                float dots=sin(dot(pixel,float2(.69,.27)))+cos(dot(pixel,float2(-.27,.69)));
                float shadow=1.-smoothstep(.035,.34,dot(col,float3(.28,.59,.13)));
                col*=1.-.145*shadow*smoothstep(1.14,1.7,dots);
                col+=(hash(float3(pixel,.334))-.5)*.019*min(1.,4.*col);
                if (kind!=1)
                {
                    col=pow(max(0.,col),1.124);
                    if (kind<5) col*=lerp(float3(.86,.84,.881),float3(.98,1.,1.),saturate(n.y));
                    col=lerp(col,col*float3(1.,.93,.88),dusk*.38);
                }
                if (_Swatch>=4.5)
                {
                    float3 tool=_Swatch<5.5 ? float3(.026,.917,.57) : float3(1.,.034,.13);
                    col=lerp(col,tool,.61+.19*rim);
                }
                return half4(col,1);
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
            float4 Vert(float3 p:POSITION):SV_POSITION { return TransformObjectToHClip(p); }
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
            float4 Vert(float3 p:POSITION, float3 n:NORMAL):SV_POSITION
            {
                return TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection));
            }
            half4 Frag():SV_Target { return 0; }
            ENDHLSL
        }
    }
}
