using UnityEngine;
using static UnityEngine.Mathf;
using static Game.App.Drywake.ReefMesh;

namespace Game.App.Drywake
{
    internal sealed partial class LakeView
    {
        readonly Transform[] rays=new Transform[6];

        void BuildRays()
        {
            var m=new ReefMesh();
            for(int i=-23;i<=23;i++)
            {
                float f=Abs(i)/23f;
                float len=Lerp(7,.37f,Pow(f,.71f));
                m.Sway=new Vector4(f*f*2.6f,2.25f*f,1.89f,-32);
                var p=new Vector3(i*.34f,.54f*f,1.9f-4*f*f);
                m.Box(p,.37f,.28f+(1-f)*.45f,len,Ink(i%4==0?0x765973:0x314759));
                m.Box(p+Vector3.down*.27f,.34f,.31f,len*.86f,Ink(0xc5907a));
                m.Box(p+Vector3.forward*len*.49f,.37f,.16f,.23f,Ink(0xf4c684));
                m.Box(p+Vector3.forward*len*.36f+Vector3.up*.28f,.35f,.17f,.58f,Ink(i%6==0?0xffd988:0xb1392b));
                if(i%5==0) m.Box(p+Vector3.forward*len*.52f,.126f,.089f,.14f,Ink(0x70e1d2,1));
                if(i%2==0) m.Box(p+Vector3.up*.33f,.17f,.21f,len*.54f,Ink(0x65b7b7));
            }
            m.Sway=default;
            for(int s=-1;s<=1;s+=2)
            {
                var brow=new Vector3(.81f*s,.21f,4.74f);
                m.Box(brow,.65f,.63f,1.39f,Ink(0x243446));
                m.Box(brow+Vector3.forward*.66f,.29f,.15f,.17f,Ink(0xff9c32,1));
                m.Beam(brow,brow+new Vector3(.66f*s,-.95f,1.92f),.28f,.36f,Ink(0xdabc93));
                for(int i=0;i<7;i++)
                    m.Box(brow+new Vector3(.05f*s,-.56f,-.28f*i),1.2f,.27f,.14f,Ink(i%3==0?0xf9bb74:0xb95c43));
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
