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
            // Sample a continuous volume on the sky dome. At low elevations
            // thin illuminated clouds must not converge on the road ahead.
            float wisp(float3 p)
            {
                float2 offset=float2(13.,31.);
                float2 layer=p.xy+floor(p.z)*offset;
                float t=frac(p.z);
                return lerp(weather(layer),weather(layer+offset),t*t*(3.-2.*t));
            }
            #include "WaterLight.hlsl"
            float4 _Almanac, _Sounding;
            float3 _Daystar;
            half4 Frag(Varying i):SV_Target
            {
                float3 dir=normalize(i.ray);
                float s=saturate(dot(dir,_Daystar));
                float night=_Almanac.x,dusk=_Almanac.y;
                float altitude=saturate(dir.y*1.23);
                float3 sand=lerp(float3(.302,.741,.811),float3(.988,.158,.043),dusk);
                float3 zenith=lerp(float3(.017,.199,.543),float3(.062,.002,.091),dusk);
                float3 color=lerp(sand,zenith,pow(saturate(altitude*(3.37+1.43*dusk)),.66));
                float3 dark=lerp(float3(.038,.053,.249),float3(.003,.004,.046),pow(saturate(altitude*4.18),.49));
                color=lerp(color,dark,night);
                // High feather clouds streak along the same E/NE wind as the dune plumes.
                float2 wind=float2(dot(dir.xz,float2(.94,.34)),dot(dir.xz,float2(-.34,.94)));
                float2 uv=wind/max(.095,dir.y);
                uv=uv*float2(.9,1.12)-float2(_Time.y*.004,0.);
                float veil=weather(uv*.55);
                float filaments=weather(uv+veil*1.7)+weather(uv*3.4+veil)*.46;
                float cirrus=weather(uv*float2(1.2,7.1)+3.3*veil);
                // Retire detail below a pixel without thinning the cloud bank as it recedes.
                float span=max(length(ddx(uv)),length(ddy(uv)));
                filaments+=.19*lerp(weather(uv*12.3),.5,smoothstep(.34,.93,12.3*span));
                filaments+=.12*lerp(weather(uv*31.+veil),.5,smoothstep(.34,.93,31.*span))+.078*cirrus;
                // Wind shears the upper layer into long curls with torn, sunlit edges.
                float3 cloud=float3(4.7*wind.x-_Time.y*.016,20.8*dir.y,6.8*wind.y);
                float swell=wisp(cloud*.83);
                float curl=wisp(cloud*2.43+1.29*swell);
                float rake=wisp(cloud*float3(4.7,8.1,4.3)+1.75*curl);
                float3 tip=cloud*float3(12.4,16.6,9.)+1.63*rake;
                float fray=lerp(wisp(tip),.5,smoothstep(.35,.97,max(length(ddx(tip)),length(ddy(tip)))));
                float layer=.43*swell+.29*curl+.18*rake+.10*fray;
                filaments+=.28*(rake-.5)+.18*(fray-.5)+.14*(curl-.5);
                float aa=clamp(.5*fwidth(filaments),.014,.15);
                float cover=smoothstep(1.-aa,1.+aa,filaments)*smoothstep(.23,.55,veil)*smoothstep(.035,.17,dir.y);
                cover*=(1.-.95*night)*(1.-dusk);
                // The lower bank falls into shade first. Thin strands still pick up
                // apricot light against the violet sky.
                float fade=smoothstep(.025,.144,dir.y);
                float strand=smoothstep(.48,.707,layer+.089*(filaments-.9))*fade;
                float3 coral=lerp(float3(.22,.014,.006),float3(.57,.092,.036),rake);
                color+=dusk*coral*strand*(1.-night);
                color+=night*float3(.009,.008,.029)*smoothstep(.45,.81,.68*swell+.32*curl)*fade;
                float2 chart=float2(atan2(dir.x,dir.z),asin(clamp(dir.y,-1.,1.)))*443.;
                float sparkle=seed(floor(chart));
                float footprint=clamp(length(fwidth(chart))*.28,.014,.22);
                float star=1.-smoothstep(.092-footprint,.295+footprint,length(frac(chart)-.5));
                color+=step(.966,sparkle)*star*night*smoothstep(.01,.12,dir.y)*float3(1.63,1.91,2.96);
                float3 cream=lerp(float3(.811,.733,.659),float3(.974,.89,.71),smoothstep(.32,.66,layer));
                color=lerp(color,lerp(lerp(cream,float3(.952,.132,.047),dusk),float3(.11,.171,.362),night),cover*.9);
                float3 disc=lerp(float3(1.,.76,.448),float3(.093,.202,.349),night);
                float radius=lerp(.060+.008*dusk,.032,night);
                float edge=cos(radius);
                color+=disc*(.027*pow(s,6.)+.235*pow(s,114.))*float3(1.,1.-.59*dusk,1.-.56*dusk);
                color+=night*float3(.04,.913,.799)*pow(s,357.);
                float3 solar=lerp(float3(.921,.938,.637),float3(1.,.703,.336),dusk);
                float discMask=smoothstep(edge-.00004,edge,s);
                color=lerp(color,lerp(solar,float3(1.,.961,.728),night),discMask);
                float dots=sin(dot(i.p.xy,float2(.69,.27)))+cos(dot(i.p.xy,float2(-.27,.69)));
                color*=1.-(.069+.189*dusk)*smoothstep(1.11,1.61,dots)*(1.-.9*discMask*(1.-night));
                uint2 xy=(uint2)i.p.xy;
                uint rank=((xy.x^xy.y)&1u)*8u+(xy.y&1u)*4u+((xy.x^xy.y)&2u)+(xy.y&2u)/2u;
                float dither=(rank/15.-.5)*.020;
                color=lerp(color,pow(max(0.,sqrt(color)+dither),2.),night);
                if(_Sounding.x>0.)
                    color=lerp(color,WaterVeil(_WorldSpaceCameraPos,dir,_Sounding,night,_Almanac.z),_Sounding.x);
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
