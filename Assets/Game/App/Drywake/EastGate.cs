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
            {
                float side=i*.5f;
                // Wind has broken through the east shoulder. The west abutment
                // runs towards the road in two long, offset sandstone ribs.
                float west=Exp(-Pow((side+27)*.156f,2));
                float toe=Exp(-Pow((side+20)*.263f,2));
                float east=Exp(-Pow((side-27)*.163f,2));
                float ledge=west*14+toe*9+east*4;
                int reach=CeilToInt(18+2*ledge);
                for (int j=-28;j<=reach;j++)
                {
                    float edge=Abs(j)*.5f+Sin(side*.48f)+Noise(i>>2,j>>2);
                    float bend=side+.53f*Sin(j*.4f);
                    float vault=9.35f+1.77f*Cos(side*.118f)+Noise(i>>1,j>>2)*.68f;
                    float spring=Abs(bend)-(bend>0 ? 14 : 11);
                    if (spring>0) vault-=Pow(spring,1.56f);
                    if (spring>4) vault=-9;
                    // A shallow saddle splits the skyline above the crown. Keep
                    // two metres of continuous stone over the lane at its thinnest.
                    float crest=13.2f+.91f*Sin(side*.37f)+.73f*Cos(side*.56f)+Noise(i>>2,j>>2)*1.4f;
                    float apex=crest+west*(8+2*Sin(side*1.49f))+east*3;
                    apex-=3*toe;
                    if (side>28) apex=Min(apex,2+(47-side)*.77f);
                    apex=Max(apex,vault+2);
                    for (int k=FloorToInt(vault);k<=CeilToInt(apex);k++)
                    {
                        float shelf=1.43f*Sin(k*1.21f+side*.19f)+Noise(i>>2,k);
                        float rib=j>0 ? ledge*(1.24f-.026f*Max(k,0)) : .32f*ledge;
                        if (edge>5.2f+rib+shelf) continue;
                        beds.Add(328+i,j,Max(2*k,FloorToInt(2*vault)),Min(2*k+2,CeilToInt(apex*2)));
                    }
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
