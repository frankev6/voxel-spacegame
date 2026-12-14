using UnityEngine;
using static Game.App.Drywake.Switchyard;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // The inspection stair rises around three sides of the breached tank.
    // Its low run hugs the inside edge so the centre stays open to bikes.
    internal static class Waterworks
    {
        internal static void Build(VoxelBank w)
        {
            w.Box(-343,-4,482,-312,.25f,488,Steel);
            // Flat landings keep the inner corners usable without pack fuel.
            w.Box(-321,5.75f,469,-319,6.25f,471,Steel);
            w.Box(-347,17.75f,469,-345,18.25f,471,Steel);
            for (int i=0;i<96;i++)
            {
                float y=.5f+.25f*i;
                bool west=i>=24 && i<72;
                float x=i<24 ? -321 : west ? -321-(i-23)*.5f : -347;
                float z=i<24 ? 482.5f-i*.5f : west ? 469 : 471+(i-72)*.5f;
                float dx=west ? .5f : 2, dz=west ? 2 : .5f;
                w.Box(x,y-.5f,z,x+dx,y,z+dz,Steel);
                w.Box(x,y-.25f,z,x+(west ? .5f : .25f),y,z+(west ? .25f : .5f),Ochre);
                if (i%8!=0) continue;
                w.Box(x,-4,z,x+.5f,y,z+.5f,Iron);
                w.Box(x,y,z,x+.25f,y+.75f,z+.25f,Iron);
                w.Box(x,y+.75f,z,x+.25f,y+1,z+.25f,Lamp);
            }
            // A service gantry crosses above the tank to an open lookout.
            for (int s=-1;s<=1;s+=2)
            {
                float z=485+s*2.5f;
                w.Box(s<0 ? -344 : -349,23,z,-307,24,z+.5f,Iron);
                w.Box(-317,-4,z,-316,23,z+.75f,Teal);
                w.Box(-317,17,z,-316,19,z+.75f,Ochre);
                for (int x=-343;x<=-309;x+=4)
                {
                    w.Box(x,23,z,x+.5f,24.75f,z+.5f,Steel);
                    w.Box(x,24.75f,z,x+.5f,25,z+.5f,x%3==0 ? Cold : Oxide);
                }
            }
            w.Box(-349,23.5f,483,-307,24.25f,488,Steel);
            w.Box(-345,23.75f,482,-341,24.25f,483,Iron);
            for (int x=-347;x<-309;x+=3)
                w.Box(x,24,484,x+1,24.25f,484.5f,Ochre);
            // Exterior gauges, ruptured overflow pipes and a salt-stained crown.
            for (int i=0;i<4;i++)
            {
                float x=-343+6*i,z=506-Abs(i-1)*.5f;
                w.Box(x-1,-4,z-2,x+1,26,z+2,Iron);
                w.Box(x-.75f,-4,z+1.5f,x+.75f,25,z+2.5f,i%2==0 ? Oxide : Teal);
                for (int j=0;j<5;j++)
                {
                    float y=2+5*j;
                    w.Box(x-1,y,z-1,x+1,y+.75f,z+2.75f,Steel);
                    w.Box(x-.5f,y+.75f,z+2.25f,x+.5f,y+1,z+2.5f,Bone);
                }
                w.Box(x-1,25,z-3,x+1,27,z+2,Steel);
                w.Box(x-.75f,26.5f,z-3,x+.75f,27,z+2,i==2?Lamp:Safety);
            }
            w.Box(-345,3,503,-319,4,506,Oxide);
            w.Box(-345,16,503,-319,17,506,Iron);
            // Two remnants of the intake run on the far bank. The gap is
            // intentionally wide enough to leave the north crossing open.
            for (int i=0;i<6;i++)
            {
                float x=i<3 ? -159+i*18 : 30+(i-3)*22;
                float z=593+6*i;
                float h=i==0?38:i==1?28:i==5?17:9+i;
                for (int k=0;k<2;k++)
                {
                    float a=x+k*6;
                    w.Box(a,-5,z,a+2,h,z+3,Teal);
                    w.Box(a-.5f,h-6,z-.5f,a+2.5f,h-4,z+3.5f,i%2==0 ? Bone : Oxide);
                    w.Box(a,-5,z-.5f,a+.75f,h-1,z,Iron);
                }
                w.Box(x-2,h-1,z-1,x+10,h+1,z+4,Steel);
                w.Box(x-1,h+1,z,x,h+1.5f,z+1,Marker);
                if (i!=0 && i!=3) continue;
                for (int j=0;j<6;j++)
                    w.Box(x+8+j*3,h-3-j,z+j,x+12+j*3,h-1-j,z+j+2,Ochre);
            }
        }
    }
}
