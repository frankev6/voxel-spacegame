using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    internal sealed partial class Badlands
    {
        // The second arch crosses the long freight straight. Low shelves make its crown reachable from the east.
        void EastGate(RockBeds beds)
        {
            for (int i=-94;i<=94;i++)
            for (int j=-32;j<=32;j++)
            {
                float side=i*.5f;
                float edge=Abs(j)*.5f+Sin(side*.48f)+Noise(i>>2,j>>2);
                float bend=side+.53f*Sin(j*.4f);
                float apex=13.3f+.8f*Cos(side*.22f)+1.2f*Sin(side*.134f)+Noise(i>>2,j>>2)*1.7f;
                // Two fractured shoulders rise above the span. The higher seam
                // stays outside the freight road and leaves the east ascent open.
                float spur=Exp(-Pow((side+32)*.158f,2))+Exp(-Pow((side-19)*.233f,2));
                apex+=spur*(9+1.6f*Sin(side*1.49f)+3*Noise(i>>1,j>>1));
                float vault=9.35f+.85f*Cos(side*.12f)+Noise(i>>1,j>>2)*.68f;
                if (Abs(bend)>11) vault-=Pow(Abs(bend)-11,1.56f);
                if (Abs(bend)>15) vault=-9;
                if (side>22) apex=Min(apex,2+(47-side)*.62f);
                for (int k=FloorToInt(vault);k<=CeilToInt(apex);k++)
                {
                    if (edge>5.2f+spur*(7-.16f*k)+1.45f*Sin(k*1.21f+side*.19f)+Noise(i>>2,k)) continue;
                    beds.Add(328+i,j,Max(2*k,FloorToInt(2*vault)),Min(2*k+2,CeilToInt(apex*2)));
                }
            }
            for (int i=0;i<12;i++)
            {
                int side=(i%2==0?-1:1), x=side<0 ? 154 : 176, z=12+i*4;
                works.Box(x,-1,z,x+.25f,1.75f,z+.25f,Belfry.Steel);
                works.Box(x,.5f,z,x+.25f,1.25f,z+.25f,Belfry.Oxide);
                works.Box(x,.75f,z,x+.25f,1,z+.25f,Belfry.Safety);
                works.Box(x,1.5f,z,x+.25f,2,z+.25f,Belfry.Lamp);
            }
            // Insulators and lamps sit on the destructible gantry. The lane stays clear for the hauler.
            for (int i=0;i<2;i++)
            {
                float x=i==0?145f:155.5f, z=i==0?60:54;
                float height=i==0?5.25f:6.25f;
                works.Box(x,-7,z,x+.25f,height,z+.25f,Belfry.Steel);
                works.Box(x-.75f,height-.25f,z,x+1,height,z+.25f,Belfry.Iron);
                works.Box(x-.5f,height-1,z,x+.75f,height-.75f,z+.25f,Belfry.Iron);
                works.Box(x,1.25f,z+.25f,x+.25f,2.25f,z+.5f,Belfry.Steel);
                works.Box(x,2.25f,z+.25f,x+.25f,3,z+.5f,Belfry.Lamp);
                works.Box(x-.25f,-1,z,x+.5f,1.5f,z+.25f,Belfry.Iron);
                for (int j=0;j<5;j++)
                {
                    float y=.25f*j;
                    works.Box(x-.25f,y,z,x+.5f,y+.25f,z+.5f,j%2==0?Belfry.Bone:Belfry.Oxide);
                }
                for (int side=-1;side<=1;side+=2)
                {
                    works.Box(x+side*.75f,height,z,x+side*.75f+.25f,height+.25f,z+.25f,Belfry.Steel);
                    works.Box(x+side*.5f,height-.75f,z,x+side*.5f+.25f,height-.5f,z+.25f,Belfry.Teal);
                }
            }
        }
    }
}
