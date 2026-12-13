using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView
    {
        readonly Transform[] hands=new Transform[3], bones=new Transform[45], wires=new Transform[15],
            marionettes=new Transform[15], arms=new Transform[30], rays=new Transform[6];
        readonly Vector3[] knuckles=new Vector3[5];
        readonly float[] lengths={.68f,.97f,1.12f,1.01f,.81f};

        // Serrated keratin grows over the joint. A separate living thread passes
        // down each side of the dorsal ridge and on through the knuckle.
        static Mesh Phalanx(int joint)
        {
            var m=new ReefMesh();
            for(int i=0;i<13;i++)
            {
                float r=i/12f;
                float w=(1.66f-.56f*Sin(r*PI))*(1-joint*.086f);
                if(joint==2) w*=1-.82f*r;
                var p=new Vector3(0,-i*.74f,-.64f*r*r);
                m.Box(p,2*w,.87f,1.52f*w,Ink(0x502344));
                m.Box(p+Vector3.back*w*.42f,1.47f*w,.79f,1.12f*w,
                    Ink(i%4==0?0xba8969:0xf5d8aa));
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(p+new Vector3(s*w*.71f,0,-w*.81f),w*.23f,.75f,.41f,Ink(0xff5825,1));
                    if(i%3==0) m.Box(p+Vector3.right*s*w,.52f,1.14f,1.03f,Ink(0x857065));
                }
            }
            m.Box(Vector3.zero,3.34f,2.33f,3.64f,Ink(0x553748));
            m.Box(Vector3.back*1.77f,2.27f,1.54f,.36f,Ink(0xb39368));
            for(int j=-2;j<=2;j++) m.Box(new Vector3(j*.4f,0,-2),.17f,.91f,.22f,Ink(0xffbd55,1));
            return m.Bake("Ivory / joint");
        }

        Mesh Metacarpals()
        {
            var m=new ReefMesh();
            for(int i=0;i<5;i++)
            {
                knuckles[i]=i==0?new Vector3(-13,7,-4):new Vector3((i-2.5f)*6,Abs(i-2)*1.1f,0);
                var p=knuckles[i];
                var tendon=new Vector3((i-2)*1.8f,23,5);
                m.Beam(p,tendon,3.34f,5.2f,Ink(0x66414e));
                for(int k=0;k<17;k++)
                {
                    float a=k/17f;
                    var q=Vector3.Lerp(p,tendon,a);
                    m.Box(q+Vector3.back*2.7f,3.4f-.76f*a,1.42f,1.14f,Ink(0xddbd94));
                    m.Box(q+Vector3.back*3.45f,.29f,1.55f,.22f,Ink(0xff762f,1));
                    if(k%3==1)
                        m.Beam(q+Vector3.left*1.2f,q+new Vector3(-2,3,-5.2f),.49f,.48f,Ink(0xe2c7a4));
                }
                var prev=tendon;
                for(int j=1;j<=14;j++)
                {
                    var q=tendon+new Vector3(Sin(i*3+j*.36f)*2,j*4.1f,j*1.03f);
                    m.Beam(prev,q,1.92f,2.64f,Ink(0x926555));
                    m.Beam(prev+Vector3.back*1.44f,q+Vector3.back*1.44f,.19f,.23f,Ink(0xff7950,1));
                    prev=q;
                }
            }
            for(int i=0;i<13;i++)
            {
                float w=6.6f+4*Sin(.25f*i);
                var p=new Vector3(0,21+1.16f*i,5+i*.28f);
                m.Box(p,2*w,1.01f,w,Ink(i%3==0?0x533247:0xaa846e));
                for(int s=-1;s<=1;s+=2)
                    m.Beam(p+Vector3.right*s*w,p+new Vector3(s*(w+4),6,1),.72f,.69f,Ink(0xffdfbb));
            }
            return m.Bake("Harp / carpus");
        }

        void BuildProcession(ModelLibrary models)
        {
            var palm=Metacarpals();
            Mesh first=Phalanx(0), second=Phalanx(1), third=Phalanx(2);
            var line=new ReefMesh();
            line.Box(Vector3.down*.5f,.047f,1,.047f,Ink(0xff8652,1));
            var cord=line.Bake("Sounding line");
            for(int h=0;h<3;h++)
            {
                var hand=hands[h]=Make(palm,Vector3.zero);
                hand.localScale=Vector3.one*(h==0?1:.71f);
                for(int i=0;i<5;i++)
                {
                    int j=5*h+i;
                    Transform parent=hand;
                    for(int k=0;k<3;k++)
                    {
                        var joint=bones[3*j+k]=Make(k==0?first:k==1?second:third,Vector3.zero);
                        joint.SetParent(parent,false);
                        joint.localPosition=k==0?knuckles[i]:new Vector3(0,-9,-.64f);
                        if(k==0) joint.localScale=Vector3.one*lengths[i];
                        parent=joint;
                    }
                    wires[j]=Make(cord,Vector3.zero);
                    var suit=marionettes[j]=new GameObject("Echo").transform;
                    suit.SetParent(root,false);
                    suit.localScale=Vector3.one*(h==0?1.45f:1);
                    foreach(var key in new[]{"pelvis","chest","collar","helmet","pack","scarf"})
                        models.Show(key,suit,Vector3.zero);
                    for(int k=0;k<2;k++)
                    {
                        int s=k*2-1;
                        foreach(var key in new[]{"thigh","shin","boot","knee"})
                            models.Show(key+s,suit,Vector3.zero);
                        var upper=arms[2*j+k]=new GameObject("Strand").transform;
                        upper.SetParent(suit,false);
                        upper.localPosition=new Vector3(.298f*s,1.342f,0);
                        foreach(var key in new[]{"arm","cap","sleeve","glove"})
                            models.Show(key+s,upper,-upper.localPosition);
                    }
                }
            }
            var chorus=new ReefMesh();
            for(int i=0;i<56;i++)
            {
                float a=.12f*i;
                float r=73+Rand(i)*18;
                var p=new Vector3(110+r*Cos(a),-157,1342+r*Sin(a));
                if(p.z<1300 && Abs(p.x-110)<34) continue;
                float h=33+Rand(37+i)*78;
                chorus.Box(p+Vector3.up*h*.5f,3,h,3,Ink(0x544057));
                for(int j=0;j<6;j++)
                {
                    var q=p+Vector3.up*(h-j*2.6f);
                    chorus.Box(q,5-j*.3f,1.3f,5-j*.3f,Ink(0xb5a779));
                    chorus.Box(q+Vector3.up,4,.21f,4,Ink(0xfe6623,1));
                }
            }
            Make(chorus.Bake("Pipes"),Vector3.zero);
        }

        void Procession(DriveSimulation s,float t,float alarm)
        {
            var diver=s.Diver;
            for(int h=0;h<3;h++)
            {
                float offset=h==0?0:h==1?-47:47;
                float raised=SmoothStep(0,1,InverseLerp(.22f+h*.77f,4.5f+h,s.WakePhase));
                float draw=Clamp((diver.Position.x-110)*.33f,-13,13)*alarm;
                var hand=hands[h];
                hand.position=new Vector3(110+offset+draw,-74+Sin(.91f*t+h)*1.6f+(1-raised)*29+4*h,1374-h*13-8*raised);
                hand.rotation=Quaternion.Euler(11-14*raised,-offset*.64f,offset*.56f+Sin(.39f*t)*6);
                for(int i=0;i<5;i++)
                {
                    int j=h*5+i;
                    float beat=Sin(1.21f*t+j*1.16f);
                    float spread=(i==0?-40:(i-2.5f)*12)*(.52f+.48f*raised);
                    for(int k=0;k<3;k++)
                    {
                        float curl=(1-raised)*43+(k+1)*(6+5*beat);
                        bones[3*j+k].localRotation=Quaternion.Euler(curl,0,k==0?spread:0);
                    }
                    Vector3 anchor=bones[3*j+2].TransformPoint(new Vector3(0,-9,-.64f));
                    float depth=10+6*Sin(j*5.22f)+2*beat;
                    var thread=wires[j];
                    thread.position=anchor;
                    thread.localScale=new Vector3(1,depth,1);
                    thread.rotation=Quaternion.Euler(6*beat,0,11*Sin(t*.81f+j));
                    var echo=marionettes[j];
                    echo.rotation=Quaternion.Euler(16*beat,180+12*Sin(t+j),-6*beat);
                    echo.position=thread.TransformPoint(Vector3.down)-echo.up*1.7f*echo.localScale.y;
                    for(int k=0;k<2;k++)
                    {
                        float gesture=Clamp01(diver.Velocity.magnitude*.14f)*raised;
                        arms[2*j+k].localRotation=Quaternion.Euler(-29-37*beat,0,(2*k-1)*(35+31*beat+69*gesture));
                    }
                }
            }
        }

        void BuildRays()
        {
            var m=new ReefMesh();
            for(int i=-23;i<=23;i++)
            {
                float f=Abs(i)/23f;
                float len=Lerp(7,.37f,Pow(f,.71f));
                m.Sway=new Vector4(f*f*2.6f,2.25f*f,1.89f,-31);
                var p=new Vector3(i*.34f,.54f*f,1.9f-4*f*f);
                m.Box(p,.37f,.28f+(1-f)*.45f,len,Ink(i%4==0?0x765973:0x314759));
                m.Box(p+Vector3.down*.27f,.34f,.31f,len*.86f,Ink(0xc5907a));
                m.Box(p+Vector3.forward*len*.49f,.37f,.11f,.18f,Ink(0x8fffff,1));
                if(i%2==0) m.Box(p+Vector3.up*.33f,.17f,.21f,len*.54f,Ink(0x65b7b7));
            }
            for(int i=0;i<26;i++)
            {
                m.Sway=new Vector4(.082f*i,i*.29f,2.2f,-31);
                m.Box(new Vector3(0,0,-1.52f-i*.43f),.26f-i*.008f,.16f,.56f,Ink(i%4==0?0xfbac58:0x615469,i%4==0?1:7));
            }
            var shape=m.Bake("Sailback");
            for(int i=0;i<rays.Length;i++) rays[i]=Make(shape,Vector3.zero);
        }

        void Migrate(float t)
        {
            for(int i=0;i<rays.Length;i++)
            {
                float a=.142f*t+i*1.72f;
                float z=944+21*i+18*Sin(a);
                rays[i].SetPositionAndRotation(new Vector3(110+Cos(a)*34,-10-3*i+2*Cos(2*a),z),
                    Quaternion.LookRotation(new Vector3(-34*Sin(a),-4*Sin(2*a),18*Cos(a))));
            }
        }
    }
}
