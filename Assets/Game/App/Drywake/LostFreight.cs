using UnityEngine;
using static Game.App.Drywake.Switchyard;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Local sites, indexed by the enamel they yield. The seam is a real cell inside
    // each striped locker. Cutting through the housing exposes it from any side.
    internal static class LostFreight
    {
        internal const int Count=3;
        internal const int LastFinish=Count+Forge.Finds/3;
        internal static string Name(int id) => id switch
        {
            1 => "Kingfisher", 2 => "Sulphur", 3 => "Mulberry",
            4 => "Nacre", 5 => "Kelp", 6 => "Ultraviolet", 7 => "Magma", _ => "Original paint"
        };
        internal static Vector3 Origin(int id) => id switch
        {
            1 => new Vector3(498,12,110),
            2 => new Vector3(-268,0,-73),
            _ => new Vector3(24,0,277)
        };
        internal static Vector3 Seam(int id) => Origin(id)+new Vector3(.125f,id==1?-.375f:.625f,.125f);
        internal static Vector3 Beacon => Origin(2)+new Vector3(5.625f,3.375f,-2.125f);

        internal static void Build(VoxelBank w)
        {
            Barge(w,Origin(1));
            Derrick(w,Origin(2));
            Receiver(w,Origin(3));
            for (int id=1;id<=Count;id++)
            {
                var p=Origin(id);
                float y=p.y+(id==1 ? -.75f : .25f);
                byte pigment=id==1 ? Teal : id==2 ? Ochre : Oxide;
                w.Box(p.x-1,y-.75f,p.z-1,p.x+1,y+.75f,p.z+1,Iron);
                w.Box(p.x-.75f,y,p.z-1.25f,p.x+.75f,y+.75f,p.z+1.25f,pigment);
                w.Box(p.x-1,y+.75f,p.z-1,p.x+1,y+1,p.z+1,Safety);
                w.Box(p.x-.75f,y+1,p.z-.75f,p.x+.75f,y+1.25f,p.z+.75f,Iron);
                w.Box(p.x-.25f,y,p.z-1.25f,p.x+.25f,y+1.5f,p.z+1.25f,Cold);
                for (int s=-1;s<=1;s+=2)
                {
                    float x=p.x+s*.75f;
                    w.Box(x-.25f,y+.25f,p.z-1.25f,x,y+1.25f,p.z+1.25f,Steel);
                }
            }
        }

        // A broken sand ferry. Its keel noses under the sand, leaving the
        // propulsor rings, offset cabin and open holds above the wind line.
        static void Barge(VoxelBank w,Vector3 p)
        {
            float x=p.x,y=p.y,z=p.z;
            for (int i=-10;i<15;++i)
            {
                float a=x+i, b=y+Floor((i-5)*.45f)*.25f, width=4-Max(0,-i-5)*.5f;
                w.Box(a,b-1,z-width,a+1,b+.25f,z+width,Iron);
                for (int s=-1;s<=1;s+=2)
                {
                    float rail=z+s*width, cap=b+2.25f;
                    bool torn=s<0 && i>=-3 && i<=4;
                    if (torn) continue;
                    w.Box(a,b,rail-.25f,a+1,cap,rail+.25f,(i+10)%5==0?Steel:Teal);
                    w.Box(a,b+.5f,rail-.5f,a+1,b+.75f,rail+.5f,Bone);
                    w.Box(a,cap,rail-.25f,a+1,cap+.25f,rail+.25f,Iron);
                    if ((i&3)!=1 || i<0) continue;
                    w.Box(a,b,rail-.5f,a+.5f,cap+1.75f,rail+.5f,Steel);
                    w.Box(a,cap+1.5f,rail-.5f,a+.5f,cap+1.75f,rail+.5f,Lamp);
                }
            }
            // Peeled upper shell. The overhead spine connects both sides.
            for (int i=0;i<7;i++)
            {
                float a=x+4+i,b=y+.25f*Floor(i*.5f);
                w.Box(a,b,z+.5f,a+1,b+3.5f,z+3.75f,Teal);
                w.Box(a,b+3.5f,z+1,a+1,b+5,z+3.25f,i%3==0 ? Iron : Rubber);
                w.Box(a-.25f,b+5,z+.25f,a+1,b+5.5f,z+4,Bone);
                w.Box(a,b+1,z+.25f,a+.5f,b+3,z+.5f,Steel);
            }
            w.Box(x+10,y,z-4,x+11,y+6,z-3,Iron);
            w.Box(x+10,y+5.5f,z-3,x+11,y+6,z+3,Safety);
            w.Box(x+10,y+5.5f,z-.5f,x+10.5f,y+11,z,Steel);
            w.Box(x+9,y+9.5f,z-.75f,x+12,y+10,z+.25f,Oxide);
            w.Box(x+10,y+11,z-.5f,x+10.5f,y+11.5f,z,Marker);
            for (int s=-1;s<=1;s+=2)
            for (int i=-12;i<12;i++)
            for (int j=-12;j<12;j++)
            {
                float r=(i+.5f)*(i+.5f)+(j+.5f)*(j+.5f);
                if (r>144 || (r<85 && Abs(i)>1 && Abs(j)>1)) continue;
                float h=y+3.5f+i*.25f, a=z+3*s+j*.25f;
                w.Box(x+12,h,a,x+14,h+.25f,a+.25f,r>120?Teal:Iron);
                w.Box(x+14,h,a,x+14.5f,h+.25f,a+.25f,r>120?Bone:r<95?Oxide:Steel);
            }
        }

        // Stranded cable crawler, sunk on its side. Stack the hoist in
        // overlapping slices so every broken rib carries its own support.
        static void Derrick(VoxelBank w,Vector3 p)
        {
            float x=p.x,y=p.y,z=p.z;
            for (int i=0;i<21;i++)
            {
                float a=z-7+i, b=y-2+i*.25f, left=x-5+Floor(i*.5f)*.25f;
                w.Box(left,b-1,a,left+2,b+3,a+1,i%5==0?Steel:Ochre);
                w.Box(left+2,b,a,left+2.5f,b+2.5f,a+1,Iron);
                w.Box(left,b+2.25f,a,left+2.5f,b+2.75f,a+1,Bone);
                if (i%3==0) w.Box(left-.5f,b+1,a,left,b+3.5f,a+.5f,Rubber);
                if (i>12 || i<3) continue;
                w.Box(left,b-.75f,a,left+4,b-.25f,a+1,Steel);
            }
            for (int j=0;j<3;j++)
            for (int i=-9;i<9;i++)
            {
                float h=Sqrt(81-(i+.5f)*(i+.5f))*.25f, a=z+5*j-3+i*.25f, b=y+1.25f*j;
                w.Box(x-6,b-h,a,x-3,b+h,a+.25f,Rubber);
                if (h<1.5f) continue;
                w.Box(x-6.25f,b-h+.75f,a,x-6,b+h-.75f,a+.25f,Iron);
                w.Box(x-6.5f,b-.5f,a,x-6.25f,b+.5f,a+.25f,Oxide);
            }
            w.Box(x-3,y-1,z+4,x+1,y+3.25f,z+6,Iron);
            for (int i=0;i<16;++i)
            {
                float a=x-2+i*.5f,b=y+2+i*.5f;
                for (int k=0;k<2;++k)
                    w.Box(a,b,z+4+k*1.5f,a+1,b+1,z+4.5f+k*1.5f,i%4==0 ? Safety : Ochre);
                if (i%3==0) w.Box(a,b,z+4,a+.5f,b+.5f,z+6,Steel);
            }
            var mast=Beacon-new Vector3(.125f,3.375f,.125f);
            float m=mast.x,n=mast.z;
            w.Box(m-1,y-.75f,n-1,m+1,y+.5f,n+1,Safety);
            w.Box(m-.5f,y+.5f,n-.5f,m+.5f,y+3,n+.5f,Steel);
            w.Box(m-1,y+2.75f,n-1,m+1,y+3.75f,n+1,Iron);
            w.Box(m-.75f,y+3.25f,n-.75f,m+.75f,y+3.5f,n+.75f,Marker);
            w.Box(m-.5f,y+3.75f,n-.5f,m+.5f,y+4,n+.5f,Oxide);
        }

        static void Receiver(VoxelBank w,Vector3 p)
        {
            for (int i=0;i<5;i++)
            {
                float x=p.x-2+i;
                w.Box(x,-.5f,p.z+1.5f,x+.75f,3.25f,p.z+2,Teal);
                for (int j=0;j<5;j++)
                    w.Box(x,.5f+j*.5f,p.z+1.25f,x+.75f,.75f+j*.5f,p.z+1.5f,Iron);
                w.Box(x,3.25f,p.z+1.25f,x+1,3.5f,p.z+2.25f,i==2?Cold:Bone);
            }
            for (int s=-1;s<=1;s+=2)
            {
                float x=p.x+s*2;
                w.Box(x-.25f,-.5f,p.z-.75f,x+.25f,5,p.z,Steel);
                w.Box(x-.25f,2.75f,p.z-.75f,x+.25f,3,p.z,Lamp);
                w.Box(x-.25f,4.5f,p.z-.75f,x+.25f,5,p.z+2,Oxide);
            }
            w.Box(p.x-2,4.5f,p.z-.5f,p.x+2,5,p.z,Safety);
        }
    }
}
