// One sun pass for the local driving area. The sky and distant desert share
// the same horizon function so towers fade into suspended sand at distance.
const cameraSource=`
uniform vec3 eye, right, ahead, up;
uniform vec2 lens;
uniform float time;
uniform mat4 lightVP;
uniform vec3 sun;
uniform sampler2D grain;
float grit(vec2 p){ return texture(grain,p/256.).r; }
vec3 horizon(vec3 ray){
    float lobe=pow(max(dot(ray,sun),0.),5.);
    return mix(vec3(.87,.65,.46), vec3(1.,.845,.62), lobe);
}
`;
const skyVS=`#version 300 es
out vec2 screen;
void main(){
    screen=vec2(gl_VertexID==1?3.:-1.,gl_VertexID==2?3.:-1.);
    gl_Position=vec4(screen,1.,1.);
}`;
const skyFS=`#version 300 es
precision highp float;
in vec2 screen;
out vec4 frag;
${cameraSource}
void main(){
    vec3 d=normalize(ahead+right*screen.x/lens.x+up*screen.y/lens.y);
    vec3 sky=mix(horizon(d),vec3(.16,.31,.43),pow(smoothstep(-.04,.65,d.z),.48));
    vec2 p=d.xy/max(.045,d.z)*vec2(2.,8.)+vec2(time*.08,0.);
    float cloud=.49*grit(p)+.27*grit(p*2.4)+.16*grit(p*5.)+.08*grit(p*11.);
    sky=mix(sky,vec3(.98,.87,.69),smoothstep(.47,.86,cloud)*.31*smoothstep(0.,.4,d.z));
    float glow=max(0.,dot(d,sun));
    sky+=vec3(.53,.36,.16)*pow(glow,17.)+vec3(.93,.74,.43)*pow(glow,430.);
    sky+=smoothstep(.9996,.9998,glow);
    frag=vec4(sky,1.);
}`;

const solidVS=`#version 300 es
precision highp float;
layout(location=0) in vec3 vertex;
layout(location=1) in vec3 normal;
layout(location=2) in vec3 pigment;
layout(location=3) in float surface;
layout(location=4) in mat4 model;
layout(location=8) in vec4 swatch;
uniform bool casting;
uniform float units;
${cameraSource}
out vec3 world,N,local,tint;
out vec4 light;
flat out int kind;
void main(){
    local=vertex*units;
    world=(model*vec4(local,1.)).xyz;
    light=lightVP*vec4(world,1.);
    vec3 d=world-eye;
    float depth=dot(d,ahead);
    gl_Position=casting?light:vec4(dot(d,right)*lens.x,dot(d,up)*lens.y,depth*1.00018-.20002,depth);
    N=normalize(mat3(model)*normal);
    kind=int(swatch.a<0.?surface:swatch.a);
    tint=(surface==2.||units==1.)?swatch.rgb:pigment;
}`;
const depthFS=`#version 300 es
precision highp float;
void main(){}`;
const solidFS=`#version 300 es
precision highp float;
precision highp sampler2DShadow;
uniform sampler2DShadow shadow;
uniform vec3 car;
in vec3 world,N,local,tint;
in vec4 light;
flat in int kind;
out vec4 frag;
${cameraSource}
float shade(vec3 n){
    vec3 p=light.xyz*.5+.5;
    float edge=max(abs(light.x),abs(light.y));
    if(edge>.999||abs(light.z)>.999)return 1.;
    p.z-=.00018+.00055*(1.-max(dot(n,sun),0.));
    float s=0.;
    for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++)
        s+=texture(shadow,p+vec3(float(i),float(j),0.)*.00049);
    return mix(s/9.,1.,smoothstep(.79,.99,edge));
}
void main(){
    vec3 v=eye-world;
    float dist=length(v);
    v/=max(dist,.001);
    vec3 n=normalize(N), color=tint;
    float spec=.04, rough=18., ao=1.;
    if(kind==5){
        vec2 uv=world.xy;
        float macro=grit(uv*.042)+grit(uv*.141)*.48;
        float pebbles=grit(uv*7.6);
        float sand=grit(uv*86.);
        float dust=grit(uv*1.55);
        float wave=uv.x*19.+uv.y*7.+sin(uv.y*1.2)+macro*7.+dust*.43;
        float ripple=sin(wave)*(1.-smoothstep(7.,41.,dist));
        color=mix(vec3(.67,.333,.172),vec3(.963,.728,.447),clamp(macro*.56+.25*n.x+.16*dust,0.,1.));
        color=mix(color,vec3(.47,.32,.264),smoothstep(296.,396.,world.x)*.78);
        float wear=1.-smoothstep(.11,.31,abs(abs(uv.x+.21*sin(uv.y*.082))-1.25));
        float path=1.-smoothstep(5.,14.,abs(uv.x));
        wear*=smoothstep(-227.,-200.,uv.y)*(1.-smoothstep(330.,372.,uv.y));
        color*=.82+pebbles*.16+sand*.17+ripple*.044-.063*path-wear*(.09+.17*step(.43,fract(uv.y*4.+uv.x*.43)));
        n=normalize(n+vec3(ripple*.069,(pebbles-.5)*.115,0.));
        ao=1.-.61*exp(-.27*dot(car.xy-world.xy,car.xy-world.xy)-.86*abs(car.z-world.z));
        spec=.014;
    } else if(kind==6||kind==7){
        // Layered sandstone. Project on the exposed axis so the chisel marks
        // continue across adjacent packed runs and survive wall excavation.
        vec2 p=abs(n.z)>.8?world.xy:abs(n.x)>.8?world.yz:world.xz;
        float stain=grit(p*vec2(.24,.81)), gritA=grit(p*vec2(1.84,5.3));
        float shear=.061*sin(p.x*.83)+.017*sin(p.x*2.68)+.097*stain;
        float chip=grit(p*vec2(8.1,14.6)),silt=grit(p*57.);
        float veins=grit(vec2(p.x*.56,(p.y+shear)*9.81));
        float thin=grit(vec2(p.x*2.71,(p.y+shear)*48.));
        float crack=abs(fract((p.y+shear)*1.43+.1*chip)-.5);
        float joint=abs(fract(p.x*.81+floor((p.y+shear)*1.43)*.64+shear*.62+.083*chip)-.5);
        float split=min(crack,joint+.036*veins);
        float chips=smoothstep(.53,.75,.42*stain+.28*gritA+.3*chip);
        float occlusion=mix(.41,1.,smoothstep(.006,.055,split+dist*.00032));
        vec2 tile=abs(fract(p*2.)-.5);
        float rim=smoothstep(.42,.5,max(tile.x,tile.y))*(1.-smoothstep(7.,46.,dist));
        color=mix(color,vec3(.392,.19,.11),chips*.63);
        if(kind==7)color=mix(color,vec3(.479,.261,.171),.35);
        color*=.43+.34*stain+.29*gritA+.25*chip+.23*silt+.15*veins+.13*thin+.19*n.z;
        color*=occlusion*(1.-rim*.142)*mix(.58,1.,smoothstep(.165,.36,veins*.61+thin*.39));
        color=mix(color,color*vec3(.64,.79,1.12),smoothstep(266.,425.,world.x)*.74);
        n=normalize(n+vec3(gritA-.5,chip-.5,veins+thin-1.)*.32);
    } else if(kind==1){
        color*=1.66;
    } else if(kind==3){
        vec3 d=reflect(-v,n);
        color=mix(vec3(.055,.122,.135),vec3(.44,.58,.62),clamp(d.z,0.,1.));
        color+=pow(max(0.,dot(d,sun)),58.);
        spec=.44;
    } else {
        vec2 p=local.xy+vec2(.75,1.3)*local.z;
        float a=grit(p*9.),b=grit(p*53.),c=grit(p*280.);
        float worn=smoothstep(.748,.826,.41*a+.4*b+.19*c);
        color*=.64+.33*a+.28*b+.15*c;
        if(kind==2 || kind==4)color=mix(color,vec3(.56,.467,.33),worn);
        spec=kind==4?.58:.22;
        rough=kind==4?34.:24.;
    }
    float s=shade(n);
    vec3 ambient=mix(vec3(.336,.211,.157),vec3(.397,.463,.519),n.z*.5+.5);
    vec3 direct=max(dot(n,sun),0.)*vec3(1.16,.95,.75)*s;
    float shine=spec*pow(max(dot(n,normalize(v+sun)),0.),rough)*s;
    float rim=pow(1.-clamp(dot(v,n),0.,1.),4.);
    if(kind!=1&&kind!=3) color=color*sqrt(ambient+direct)*ao+shine+rim*(kind<=4?.084:.018);
    float haze=1.-exp(-pow(dist*.00315,1.37));
    color=mix(color,horizon(-v),haze);
    frag=vec4(color,1.);
}`;
const moteVS=`#version 300 es
layout(location=0) in vec4 centre;
layout(location=1) in vec4 pigment;
${cameraSource}
out vec4 c;
void main(){
    vec3 d=centre.xyz-eye;
    float depth=dot(d,ahead);
    gl_Position=vec4(dot(d,right)*lens.x,dot(d,up)*lens.y,depth*1.00018-.20002,depth);
    gl_PointSize=clamp(centre.w/max(.01,depth),1.,220.);
    c=pigment;
}`;
const moteFS=`#version 300 es
precision highp float;
in vec4 c;
out vec4 frag;
void main(){
    float a=max(0.,1.-2.*length(gl_PointCoord-.5));
    frag=vec4(c.rgb,c.a*(a*a*(3.-2.*a)));
}`;
