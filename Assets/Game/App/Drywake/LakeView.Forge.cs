using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    // One creature, three study carapaces. All use the same pose, lighting,
    // pressure field and clocks. Only the selected meshes are constructed.
    internal sealed partial class LakeView
    {
        Transform forge,thorax,mandible;
        readonly Vector3[] vents=new Vector3[17];
        const int Chitin=10, Lumen=11;

        static Color32 Shell(int hex) => Ink(hex,Chitin);
        static Color32 Pore(int hex) => Ink(hex,Lumen);

        // Step the limbs and horns in two planes so even a long tusk has a
        // worn leading edge and a darker root. Lengths are in local metres.
        static void Spine(ReefMesh m,Vector3 a,Vector3 bend,Vector3 b,
            float width,Color32 baseTint,Color32 tip,int steps=13)
        {
            var prev=a;
            for(int i=1;i<=steps;i++)
            {
                float f=i/(float)steps;
                var q=Vector3.Lerp(a,b,f)+bend*(4*f*(1-f));
                float w=width*(1.07f-.99f*f);
                m.Beam(prev,q,w,w*.81f,i<steps*.38f?baseTint:tip);
                if(i%4==1) m.Beam(prev,Vector3.Lerp(prev,q,.25f),w*1.1f,w*.92f,baseTint);
                prev=q;
            }
        }

        static void Shield(ReefMesh m,Vector3 centre,float w,float h,float depth,Color32 tone)
        {
            for(int j=-7;j<=7;j++)
            {
                float a=j/7.55f;
                float k=Sqrt(1-a*a);
                var p=centre+Vector3.forward*(depth*a*.5f);
                m.Box(p,w*k,h*k*.77f,.071f*depth,tone);
                m.Box(p,w*k*.77f,h*k,.072f*depth,tone);
            }
        }

        void BuildForge(string variant)
        {
            bool chalk=variant=="chalk", basalt=variant=="basalt";
            var shell=Shell(chalk?0xe1ba82:basalt?0x343647:0xc04725);
            var lip=Shell(chalk?0xffebbd:basalt?0x787687:0xef792e);
            var dark=Shell(chalk?0x513838:basalt?0x1a1b2c:0x632533);
            var bone=Shell(chalk?0xfce7ba:basalt?0xd98a4d:0xffda97);
            var seam=Shell(0x17172c);
            var heat=Pore(basalt?0xff3910:0xff6828);
            var eyes=Pore(chalk?0x68f3ed:0xffb337);
            forge=new GameObject("Forge").transform;
            forge.SetParent(root,false);
            forge.position=Sounding.Heart+Vector3.down*15;
            forge.rotation=Quaternion.Euler(0,-15,0);
            forge.localScale=Vector3.one*1.24f;
            var legs=new ReefMesh();
            var head=new ReefMesh();
            var jaw=new ReefMesh();
            Shield(head,new Vector3(0,13,4),42,23,45,dark);
            Shield(head,new Vector3(0,11,-14),26,15,18,seam);
            Shield(jaw,new Vector3(0,5,-18),30,8,13,dark);

            // Offset mantle rings, chipped plates and clusters of hollow stacks.
            for(int j=-9;j<=9;j++)
            for(int i=-9;i<=9;i++)
            {
                float r=Sqrt(i*i+j*j);
                if(r>9.6f) continue;
                int id=(j+9)*19+i+104;
                float h=25-.107f*r*r+Rand(id)*1.75f;
                var p=new Vector3(i*2.08f,h,j*2.08f+4);
                head.Box(p-Vector3.up*4,2.39f,8.4f,2.42f,Rand(id+74)>.76f?lip:shell);
                if(basalt)
                {
                    float top=2+7*Rand(id+938);
                    head.Box(p,2.17f,top,2.17f,dark);
                    head.Box(p+Vector3.up*top*.33f,2.22f,.18f,2.22f,heat);
                    head.Box(p+Vector3.up*top*.51f,2,.37f,1.96f,shell);
                }
                else if(id%3==0)
                    Spine(head,p,Vector3.up*1.4f,p+new Vector3(i*.72f,3+Rand(id)*6,6),2.4f,shell,lip,7);
            }
            for(int i=0;i<vents.Length;i++)
            {
                float a=i*2.4f;
                float r=6+10*Rand(i+144);
                float height=(basalt?21:chalk?8:14)*(.44f+Rand(i+58)*.71f);
                var p=new Vector3(r*Sin(a),20,r*Cos(a)+5);
                for(int j=0;j<10;j++)
                {
                    float f=j*.1f;
                    float w=(basalt?4.8f:2.8f)*(1-.47f*f);
                    var q=p+new Vector3(f*Sin(a)*4,f*height,3*f);
                    head.Box(q,w,2.7f,w,j%3==0?lip:dark);
                    if(j==9)
                    {
                        vents[i]=q+Vector3.up*1.4f;
                        head.Box(vents[i],w*.72f,.24f,w*.72f,heat);
                        for(int k=0;k<4;k++)
                            head.Box(q+Quaternion.Euler(0,90*k,0)*Vector3.back*w*.5f,.29f,1.74f,.29f,heat);
                    }
                }
            }

            for(int side=-1;side<=1;side+=2)
            {
                var x=Vector3.right*side;
                // Braced knees disappear into the sediment, even on the
                // lower lip of the uneven trench.
                for(int j=0;j<4;j++)
                {
                    var hip=x*13+new Vector3(0,9,14-j*9);
                    var elbow=hip+x*(7+j*1.85f)+new Vector3(0,7-j,-4);
                    var toe=elbow+x*5+new Vector3(0,-24,-11);
                    legs.Beam(hip,elbow,7,7,dark);
                    legs.Beam(elbow,toe,4.6f,5.3f,seam);
                    Shield(legs,elbow,8,7,9,shell);
                    for(int k=0;k<9;k++)
                    {
                        var p=Vector3.Lerp(elbow,toe,k/10f);
                        legs.Box(p,6-.29f*k,2.58f,6-.18f*k,k%3==2?dark:shell);
                        if(k<5) Spine(legs,p,x*1.3f,p+x*(7-k)+new Vector3(0,3,-5),2.3f,lip,bone,7);
                    }
                }

                var cheek=x*10+new Vector3(0,13,-10);
                Shield(head,cheek,basalt?22:16,chalk?17:14,22,shell);
                for(int j=0;j<13;j++)
                {
                    float f=j/12f;
                    float y=15+3*Sin(f*PI);
                    var p=x*(4.2f+13*f)+new Vector3(0,y,-20+f*f*4);
                    float rise=chalk?7+8*f:basalt?2.7f:6;
                    var tip=p+x*(chalk?4+8*f:basalt?14:7)+new Vector3(0,rise,4);
                    Spine(head,p,new Vector3(0,1,-1.8f),tip,basalt?3.31f:2.57f,dark,shell);
                    if(chalk)
                    {
                        Spine(head,tip-x*2,Vector3.back*2,tip+x*Rand(j)*6+Vector3.up*6,1.46f,shell,lip,8);
                        Spine(head,tip-x*3,x,tip+x*7+Vector3.down*2,.81f,shell,bone,8);
                    }
                    var organ=p+new Vector3(0,-1.32f,-.5f);
                    head.Box(organ,1.41f,3,1.93f,seam);
                    if(j%2==0) head.Box(organ+Vector3.back,.69f,1.39f-.52f*f,.23f,eyes);
                    head.Box(organ+new Vector3(0,1.5f,-1.04f),1.41f,.62f,.75f,lip);
                    var whisker=p-Vector3.up*(y-8);
                    Spine(head,whisker,x*2,whisker+x*(9+6*f)+new Vector3(0,-2+5*f,-11),1.49f,dark,lip);
                    for(int k=0;k<3;k++)
                        head.Box(p+new Vector3(0,.58f+k*.63f,-1.55f+k*.16f),.72f,.48f,.31f,k==0?dark:shell);
                }

                var rootTooth=x*11+new Vector3(0,7,-19);
                var top=chalk?x*(side==1?3:7)+new Vector3(0,29,-24):
                    basalt?x*21+new Vector3(0,15,-29):x*7+new Vector3(0,24,-27);
                var bend=basalt?new Vector3(0,-2,-6):x*3+Vector3.back*3;
                Spine(head,rootTooth,bend,top,basalt?6.8f:4.84f,lip,bone,26);
                if(chalk || basalt)
                    Spine(head,rootTooth+x*3,x*3+Vector3.back*2,top+x*7-Vector3.up*5,3.31f,shell,bone,19);
                if(!basalt)
                    Spine(head,cheek,x*5+Vector3.back*5,x*26+new Vector3(0,30,-15),3.52f,dark,lip,18);
                for(int k=0;k<8;k++)
                {
                    var q=cheek+x*(5+.62f*k)-Vector3.forward*(6-k*.4f);
                    head.Box(q,1.37f,6,.78f,dark);
                    head.Box(q+Vector3.back*.41f,.33f,3+.37f*k,.16f,heat);
                }
            }
            // Distinctive old growth around a scoured enamel brow.
            for(int s=-1;s<=1;s+=2)
            for(int k=0;k<52;k++)
            {
                float f=k/52f;
                var p=new Vector3(s*(5+11*f),18+1.4f*Sin(f*PI),-20+4*f*f);
                head.Box(p,.32f,.79f+Rand(k),1.63f,k%6==0?lip:dark);
                if(k%3==1)
                    head.Box(p+new Vector3(0,.63f,-.8f),.38f,.31f,.15f,k%4==0?bone:shell);
            }
            for(int j=-19;j<=19;j++)
            {
                float f=j/19f;
                var p=new Vector3(f*10,10,-22.36f+3*f*f);
                head.Box(p,.69f,8.2f,2.8f,seam);
                head.Box(p+Vector3.back*1.47f,.23f,2.4f+1.36f*Rand(j),.43f,j%3==0?dark:heat);
                var gum=p+new Vector3(0,4.7f-2*f*f,-1.42f);
                head.Box(gum,.74f,3.21f+Rand(j+37)*2,2.32f,j%3==0?dark:shell);
                head.Box(gum+new Vector3(0,1,-1.17f),.51f,1.68f,.34f,lip);
                var chin=p+new Vector3(0,-3.27f,-2);
                jaw.Box(chin-Vector3.up*2,.74f,4.6f+Rand(j)*1.5f,2.44f,j%4==0?dark:shell);
                jaw.Box(chin+Vector3.back*1.29f,.36f,1.52f,.29f,lip);
                if((basalt || chalk) && j%2==0) continue;
                float w=basalt?1.16f:chalk?.79f:.44f;
                Spine(head,gum-Vector3.up,Vector3.back*.39f,gum+new Vector3(-f, -3.6f-2*Rand(j+47),-1.77f),w,lip,bone,7);
                Spine(jaw,chin,Vector3.back*.28f,chin+new Vector3(-.54f*f,2+2.14f*Rand(j+94),-1.58f),w,lip,bone,7);
            }

            var feet=Make(legs.Bake("Forelegs"),Vector3.zero);
            feet.SetParent(forge,false);
            thorax=Make(head.Bake("Furnace mantle"),Vector3.zero);
            thorax.SetParent(forge,false);
            mandible=Make(jaw.Bake("Grindstone"),Vector3.zero);
            mandible.SetParent(thorax,false);
        }

        void AnimateForge(DriveSimulation s)
        {
            float air=Sounding.Breath(s.Tick);
            float rise=SmoothStep(0,1,InverseLerp(.4f,5,s.WakePhase));
            float look=Clamp((s.Diver.Position.x-Sounding.Heart.x)*.32f,-12,12);
            thorax.localPosition=Vector3.up*((air-.5f)*1.33f-4*(1-rise));
            thorax.localRotation=Quaternion.Euler(-9*(1-rise)+air*2.8f,-look*rise,1.1f*Sin(s.Tick*.014f));
            mandible.localRotation=Quaternion.Euler(1.5f-13*Pow(air,3)*rise,0,0);
        }

        void VentBubbles(float t,Vector3 eye,float strength)
        {
            for(int i=0;i<420;i++)
            {
                float age=Repeat(.37f*t+Rand(i+138),1);
                var p=thorax.TransformPoint(vents[i%vents.Length]);
                p+=new Vector3(Sin(i+t)*4,13+Rand(i+534)*15,Cos(i-t)*5)*age;
                float a=strength*InverseLerp(105,33,(eye-p).magnitude)*(1-age*age);
                float r=.05f+.24f*Rand(i+293);
                if(a>0) Glint(p,r,1.39f*r,new Color(1,.27f,.044f,a),1);
            }
        }
    }
}
