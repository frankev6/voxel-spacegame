using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView
    {
        void BuildPassage()
        {
            var gut=new Gullet();
            Make(gut.Build(),Vector3.zero);
        }

        // Follow the occupied columns around the bend. The throat is a thin muscular
        // tube with paired filter combs. In the stomach the combs fan into broad
        // folds around hanging digestive glands and the bones of earlier meals.
        sealed class Gullet
        {
            const int Sectors=112;
            const float Turn=2*PI, Step=Turn/Sectors;
            const float Start=Forge.Throat, Stop=Forge.End-2;
            static readonly Vector4 Contraction=new Vector4(0,0,0,-34);
            readonly ReefMesh m=new ReefMesh { Sway=Contraction };
            readonly float[,] lumen=new float[Forge.Rows,Sectors];
            readonly float[,] shell=new float[Forge.Rows,Sectors];
            readonly Color32 plum=Shell(0x381836), wine=Shell(0x7a2039), lacquer=Shell(0xb73a43),
                rose=Shell(0xef674e), pearl=Shell(0xffcb8e), teal=Shell(0x306076), slate=Shell(0x392444);

            internal Mesh Build()
            {
                Measure();
                Membrane();
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<11;i++) Fold(side,i);
                    for(int i=0;i<22;i++) LateralLine(side,i);
                    for(int i=0;i<7;i++) Gland(side,i);
                }
                LastMeal();
                Skeleton(1394,-1,1);
                Skeleton(1412,1,1.44f);
                Skeleton(1426,-1,.83f);
                return m.Bake("Forge  /  sieve and stomach");
            }

            // Bracket both surfaces on each ray directly from Forge.At. The last row
            // is solid. Carry the last open section to its front and close it there.
            void Measure()
            {
                for(int row=0;row<Forge.Rows;row++)
                {
                    var centre=Forge.Spine(Start+2*row+1);
                    for(int k=0;k<Sectors;k++)
                    {
                        float x=Cos(k*Step), y=Sin(k*Step);
                        float Boundary(bool outer)
                        {
                            float lo=0,hi=58;
                            for(int j=0;j<11;j++)
                            {
                                float r=(lo+hi)*.5f;
                                int cell=FloorToInt((centre.x+x*r-Forge.X)/Forge.Pitch+.5f);
                                if(Abs(cell)>Forge.Half) { hi=r; continue; }
                                var c=Forge.At(row,cell);
                                float h=centre.y+y*r;
                                if(outer ? c.Exists && h>c.Lo && h<c.Hi :
                                            c.Hollow && h>c.Floor && h<c.Roof) lo=r;
                                else hi=r;
                            }
                            return lo;
                        }
                        shell[row,k]=Boundary(true);
                        lumen[row,k]=row==Forge.Rows-1?lumen[row-1,k]:Boundary(false);
                    }
                }
            }

            static float Section(float[,] samples,float row,float a)
            {
                int i=Clamp(FloorToInt(row),0,Forge.Rows-1),j=Min(i+1,Forge.Rows-1);
                float sector=Repeat(a/Step,Sectors);
                int k=FloorToInt(sector),next=(k+1)%Sectors;
                if(k==Sectors) k=0;
                sector=Repeat(sector,1);
                return Lerp(Lerp(samples[i,k],samples[i,next],sector),
                            Lerp(samples[j,k],samples[j,next],sector),row-i);
            }

            // The same sampling path seats the lips, veins and teeth. Restrict the
            // smoothing to a fraction of a column so a camera near a wall sees skin.
            Vector3 Skin(float a,float z,float relief=0)
            {
                float row=(z-Start-1)*.5f;
                float r=.61f*Section(lumen,row,a)+
                    .12f*(Section(lumen,row,a-Step)+Section(lumen,row,a+Step))+
                    .075f*(Section(lumen,row-1,a)+Section(lumen,row+1,a));
                r+=.16f*Sin(a*12+z*.33f+Sin(z*.8f))+.085f*Cos(a*23-z*.72f);
                return Forge.Spine(z)+new Vector3(Cos(a),Sin(a),0)*(r-relief);
            }

            void Membrane()
            {
                var inner=new Vector3[Sectors];
                var outer=new Vector3[Sectors];
                var lastInner=new Vector3[Sectors];
                var lastOuter=new Vector3[Sectors];
                for(int step=0;step<=Stop-Start;step++)
                {
                    float z=Start+step;
                    for(int i=0;i<Sectors;i++)
                    {
                        float a=i*Step;
                        inner[i]=Skin(a,z);
                        outer[i]=Forge.Spine(z)+new Vector3(Cos(a),Sin(a),0)*
                            Section(shell,(z-Start-1)*.5f,a);
                    }
                    for(int i=0;i<Sectors;i++)
                    {
                        int j=(i+1)%Sectors;
                        float a=(i+.5f)*Step;
                        if(step==0)
                        {
                            m.Quad(inner[i],inner[j],outer[j],outer[i],Blood);
                            continue;
                        }
                        float scallop=Sin(z*.67f-1.38f*Sin(a*2+z*.19f))+.46f*Sin(a*12+z*.46f);
                        var shade=scallop<-.88f?slate:scallop<-.17f?plum:scallop<.67f?Blood:wine;
                        m.Quad(lastInner[i],inner[i],inner[j],lastInner[j],shade);
                        m.Quad(lastOuter[i],lastOuter[j],outer[j],outer[i],scallop>.45f?Rust:Blood);
                    }
                    (inner,lastInner)=(lastInner,inner);
                    (outer,lastOuter)=(lastOuter,outer);
                }
                // Spiral the terminal folds into a closed recess, with no daylight
                // through the far end of the animal from either side.
                for(int k=0;k<Sectors;k++)
                {
                    int j=(k+1)%Sectors;
                    Vector3 End(int i,float f)
                    {
                        float a=i*Step+.83f*f;
                        var p=Forge.Spine(Stop);
                        float r=1-f;
                        return p+(Skin(a,Stop)-p)*r+Vector3.back*(Sin(PI*f)*(1+.75f*Cos(8*a)));
                    }
                    for(int t=0;t<9;t++)
                    {
                        float a=t*.11f,b=(t+1)*.11f;
                        m.Quad(End(k,a),End(k,b),End(j,b),End(j,a),k%14<4?lacquer:wine);
                    }
                    var centre=Forge.Spine(Stop)+Vector3.forward*2;
                    m.Quad(lastOuter[k],lastOuter[j],centre+(lastOuter[j]-centre)*.003f,
                        centre+(lastOuter[k]-centre)*.003f,plum);
                }
                m.Egg(Forge.Spine(Stop)+Vector3.forward,new Vector3(.4f,.4f,1.31f),Blood);
            }

            // Overlapping lips open towards the belly. The leading ridge is pale
            // and ridged, the back folds from red into the dark undercut.
            void Fold(int side,int i)
            {
                float start=1344.7f+9.42f*i+side*(.64f+Sin(i*.9f)*.57f);
                float spread=SmoothStep(0,1,InverseLerp(1376,1395,start));
                float height=.66f+.66f*spread;
                float longEdge=1.31f-.18f*Rand(i*31+side);
                Vector3 Point(float f,float u,float extra=0)
                {
                    float a=Lerp(-1.11f,longEdge,f);
                    float breadth=Sin(PI*f);
                    float width=(.35f+.65f*breadth)*(4+spread);
                    float lobe=.27f*Sin(a*9+i)+.10f*Sin(a*25);
                    float z=start+(u-.2f)*width+1.63f*Sin(a*2.36f+i*.46f)+lobe;
                    float rise=height*(.35f+.65f*breadth)*Sin(PI*Pow(u,.66f))-.03f;
                    return Skin(side<0?PI-a:a,Clamp(z,Start+.1f,Stop-.15f),rise+extra);
                }
                const int teeth=38;
                for(int j=0;j<teeth;j++)
                {
                    float f=j/(float)teeth,g=(j+1)/(float)teeth;
                    for(int k=0;k<6;k++)
                    {
                        float u=k/6f,v=(k+1)/6f;
                        var tone=k switch
                        {
                            0=>Blood, 1=>j%7==0?Clay:rose, 2=>lacquer, 3=>wine, 4=>Blood, _=>plum
                        };
                        var a=Point(f,u);
                        var b=Point(f,v);
                        var c=Point(g,v);
                        var d=Point(g,u);
                        if(side>0) m.Quad(a,b,c,d,tone);
                        else m.Quad(d,c,b,a,tone);
                    }
                    if(j<3 || j>34 || j%2!=0) continue;
                    float span=.25f+.65f*Sin(PI*f);
                    var basePoint=Point(f,.27f);
                    var tip=Point(f+.04f,.77f,.12f*span);
                    var crest=Point(f+.005f,.5f,.37f*span);
                    m.Tube(basePoint,crest,tip,.17f*span,.015f,j%6==0?pearl:Clay,6,6);
                    if(j%6==0)
                        m.Egg(Point(f,.24f,.09f),new Vector3(.113f,.133f,.16f),Ember,7);
                }
            }

            // Paired sensory canals on the floor. The turquoise tip of each seed
            // points back to the mouth, even through the two bends in the spine.
            void LateralLine(int side,int i)
            {
                float z=1342.5f+i*4.33f;
                float A(float v)=>-PI*.5f+side*(.30f+.074f*Sin(.29f*v)+.042f*Cos(.68f*v));
                Vector3 P(float v,float h)=>Skin(A(v),v,h);
                for(int k=0;k<4;k++)
                {
                    float t=z+k*1.083f;
                    m.Tube(P(t,.18f),P(t+.54f,.23f),P(t+1.083f,.18f),.18f,.18f,teal,3,7);
                }
                var pearlTip=P(z+.64f,.39f);
                m.Tube(P(z+2,.14f),P(z+1,.74f),pearlTip,.47f,.17f,teal,6,9);
                m.Tube(P(z+1.4f,.53f),P(z+.72f,.67f),P(z+.08f,.32f),.16f,.023f,Frost,6,7);
                m.Egg(pearlTip,new Vector3(.24f,.19f,.33f),Frost,8);
            }

            // Several different ages of the same hanging organ. Struts taper down
            // a swollen amber core into sensory filaments. The cluster drifts as one.
            void Gland(int side,int i)
            {
                int seed=i*7+side;
                float z=1379+8.45f*i+side*2.4f;
                float a=PI*.5f+side*(.31f+Rand(seed+122)*.58f);
                var anchor=Skin(a,z,.25f);
                float scale=.53f+Rand(seed+68)*.81f;
                var core=anchor+new Vector3(side*1.2f,-4,.55f)*scale;
                m.Sway=new Vector4(.14f,seed*2,.81f,-31);
                for(int j=-1;j<=1;j++)
                {
                    var stalk=Skin(a+.124f*j,z+j*.44f,-.43f);
                    m.Tube(stalk,anchor+Vector3.down*scale,core,.64f*scale,.17f*scale,j==0?rose:wine);
                }
                m.Egg(core,new Vector3(.76f,1.66f,.79f)*scale,Clay,14);
                m.Egg(core,new Vector3(.84f,1.16f,.88f)*scale,Pore(0xff842b),14);
                for(int j=0;j<8;j++)
                {
                    var dir=new Vector3(Cos(j*PI*.25f),0,Sin(j*PI*.25f));
                    var bottom=core+Vector3.down*(1.72f*scale);
                    m.Tube(core+Vector3.up*(scale*1.77f),
                       core+dir*(2.05f*scale),bottom,.23f*scale,.087f*scale,j%2==0?Blood:rose,9,6);
                    if(j%3==0)
                    {
                        var end=bottom+(dir*.97f+Vector3.down*(1.31f+.58f*j))*scale;
                        m.Tube(bottom,bottom+(dir*1.55f-Vector3.up)*scale,end,.078f,.018f,rose,7,5);
                        m.Egg(end,new Vector3(.082f,.22f,.082f),Gold,7);
                    }
                }
                m.Sway=Contraction;
            }

            // A much older meal. A long spine has curled into the final fold
            // around a tangle of broken spars and encrusted pressure vessels.
            void LastMeal()
            {
                var centre=Forge.Spine(Stop)+new Vector3(.8f,.85f,-2.8f);
                Vector3 Curl(float f,float offset=0)
                {
                    float a=5.89f*f+1.27f;
                    float r=7.9f-3.1f*f+offset;
                    return centre+new Vector3(Cos(a)*r*1.11f,Sin(a)*r,.6f*Sin(2*a)-.91f*f);
                }
                for(int i=0;i<36;i++)
                {
                    float f=i/36f;
                    float r=.96f-.77f*f;
                    var a=Curl(f);
                    var b=Curl(f+1/36f);
                    var mid=(a+b)*.5f;
                    m.Tube(a,mid,b,.44f*r,.34f*r,pearl,4,10);
                    m.Egg(a,Vector3.one*(r*.56f),Bone,10);
                    if(i%9==6) continue;
                    for(int s=-1;s<=1;s+=2)
                    {
                        float reach=r*(1.16f+Rand(i+5*s));
                        var end=Curl(f+.07f,s*reach)+Vector3.back*(1.47f*r);
                        var bend=Curl(f+.006f,s*reach*1.63f)+Vector3.forward*(.72f*r);
                        m.Tube(a,bend,end,.21f*r,.019f,i%3==0?pearl:Bone,10,7);
                    }
                }
                var head=Curl(0);
                for(int s=-1;s<=1;s+=2)
                {
                    var hinge=head+new Vector3(.71f,s*.7f,-.25f);
                    var beak=head+new Vector3(3.46f,s*.56f,-1.31f);
                    m.Egg(hinge,new Vector3(1.41f,1.02f,.83f),Bone,16);
                    m.Egg(hinge+Vector3.back*.68f,new Vector3(.69f,.54f,.28f),plum,12);
                    m.Tube(hinge,beak+Vector3.up*s,beak,.6f,.07f,pearl,13,11);
                    m.Tube(hinge,hinge+new Vector3(-2,s*2,-.44f),hinge+new Vector3(-3,s,-1.28f),
                        .37f,.022f,Bone);
                }
                for(int i=0;i<17;i++)
                {
                    float a=2*PI*i/17;
                    var p=Curl(i/17f,2);
                    m.Tube(p+Vector3.forward*5,p+new Vector3(2*Cos(a),Sin(a),.5f),
                        Curl(i/17f,-.7f)+Vector3.back*.54f,.59f,.048f,i%3==1?rose:wine,13,9);
                }
                for(int i=0;i<11;i++)
                {
                    var p=centre+new Vector3(4.3f*Cos(2.2f*i),2.57f*Sin(2.2f*i)-1,.45f*Cos(i));
                    var v=new Vector3(Sin(i),Cos(i),.48f);
                    if(i%3==0)
                    {
                        m.Tube(p-v,p,p+v,.45f,.41f,ReefMesh.Ink(0x426076),3,14);
                        for(int s=-1;s<=1;s+=2)
                        {
                            var cap=p+v*s;
                            m.Tube(cap,cap+.05f*v*s,cap+.13f*v*s,.46f,.44f,ReefMesh.Ink(0xc47c3f),2,14);
                            m.Egg(cap+.18f*v*s,Vector3.one*.23f,slate);
                        }
                    }
                    else
                    {
                        m.Beam(p-v*1.48f,p+v,.21f,.29f,ReefMesh.Ink(0x536478));
                        m.Beam(p+v,p+v*.72f,.24f,.32f,Rust);
                    }
                }
            }

            // A ray half dissolved into the lower folds. Some ribs have broken
            // free. The fused beak, spinal knots and forked tail remain readable.
            void Skeleton(float z,int side,float scale)
            {
                float angle=side>0?-.64f:PI+.71f;
                Vector3 Joint(float t)=>Skin(angle+side*.14f*Sin(t*4),z+t*11*scale,1.07f*scale);
                for(int k=0;k<14;k++)
                {
                    float f=k/14f;
                    var p=Joint(f);
                    float size=(1-.71f*f)*scale;
                    m.Tube(p,Joint(f+.036f),Joint(f+.072f),.24f*size,.19f*size,pearl,5,8);
                    m.Egg(p,new Vector3(.4f,.38f,.31f)*size,Bone,8);
                    for(int s=-1;s<=1;s+=2)
                    {
                        if((k+side*2+s)%7==0) continue;
                        float width=s*(.14f+.19f*Sin(PI*f))*(k==9?.58f:1);
                        var end=Skin(angle+width,z+(f*11+3.4f)*scale,.28f);
                        m.Tube(p,p+Vector3.up*(width*24)+new Vector3(-side,1,.8f),end,
                            .20f*size,.026f,k<4?Bone:pearl,9,7);
                    }
                }
                var head=Joint(0);
                for(int s=-1;s<=1;s+=2)
                {
                    var socket=head+new Vector3(.33f*s,s,-.34f)*scale;
                    m.Egg(socket,new Vector3(.57f,.74f,.96f)*scale,Bone,10);
                    m.Egg(socket+new Vector3(-side*.43f,.08f,-.3f)*scale,
                        new Vector3(.21f,.36f,.34f)*scale,slate,9);
                    m.Tube(socket,head+new Vector3(-side*.71f,.3f*s,-1.7f)*scale,
                        head+Vector3.back*2.4f*scale,.51f*scale,.045f,pearl,8,8);
                    var tail=Joint(1);
                    m.Tube(tail,tail+new Vector3(.3f*s,s,1.16f)*scale,
                        tail+new Vector3(.6f*s,s*1.46f,3.57f)*scale,.15f*scale,.021f,Bone,8,6);
                }
            }
        }
    }
}
