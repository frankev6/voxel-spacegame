using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // WLD-039. A scale walk south of the yard. Use the posed Diver as the ruler.
    // Each imported child keeps its authored pivot and faces local +Z.
    internal readonly struct MarketWalk
    {
        internal readonly string Name;
        internal readonly Vector3 Origin;
        internal readonly float Scale, Distance, Pitch;
        internal float Yaw => Origin.z < -280 ? 180 : 0;
        internal Vector3 Arrival => Origin + Vector3.forward*(Yaw == 180 ? Distance : -Distance);

        internal MarketWalk(string name, float x, float z, float distance, float pitch, float height=0, float suit=.265f)
        {
            Name=name;
            Origin=new Vector3(x,6+height,z);
            Scale=1/suit;
            Distance=distance;
            Pitch=pitch;
        }

        internal const int Count=8;
        internal static MarketWalk Stop(int i) => i switch
        {
            1 => new("The Inverted",-185,-323,21,-17),
            2 => new("The Tenant",-19,-348,79,-15,19.75f,.265f*.882f),
            3 => new("The Appraiser",100,-358,76,6,-15.5f),
            4 => new("The Molter",218,-358,81,-11),
            5 => new("Underbite",-60,-230,23,-16),
            6 => new("Snip",-20,-230,23,-17),
            7 => new("Tassel",20,-230,23,-14),
            8 => new("Double Take",60,-230,23,-16),
            _ => throw new System.ArgumentOutOfRangeException(nameof(i))
        };

        internal static MolterRig Place(GameObject model,Transform parent)
        {
            var market=Object.Instantiate(model,parent,false).transform;
            for(int i=1;i<=Count;i++)
            {
                var stall=Stop(i);
                var shop=market.GetChild(i-1);
                shop.SetLocalPositionAndRotation(stall.Origin,Quaternion.Euler(0,stall.Yaw+180,0));
                shop.localScale=Vector3.one*stall.Scale;
            }
            return new MolterRig(market.Find("molter"));
        }

        // A graded apron, with the gravity well open below its bridge.
        internal static float Grade(float x,float z,float bed)
        {
            if (z> -178 || z< -460 || x< -282 || x>306) return bed;
            float edge=Max(Abs(x-12)-239,Abs(z+319)-103);
            float floor=Lerp(6,bed,SmoothStep(0,1,edge/38));
            float radius=Sqrt((x-100)*(x-100)+(z+358)*(z+358));
            float pit=Lerp(-51.25f,floor,SmoothStep(0,1,(radius-34)/19));
            // Leave the bridge clear of the sand where it descends through the rim.
            float along=z+358;
            if (along<34 || along>76 || Abs(x-100)>14) return pit;
            float below=Min(pit,-9.75f+(along-18.3f)*.289f);
            below=Lerp(below,pit,SmoothStep(0,1,(along-69)/3));
            return Lerp(below,pit,SmoothStep(0,1,(Abs(x-100)-6)/8));
        }

        // Static, unrendered blocking in the ordinary quarter-metre grid. Only
        // support the stairs, floors, counters and large masses for the walk.
        internal static void BlockOut(VoxelBank bank, int mask = -1)
        {
            for (int i=1;i<=Count;i++)
            {
                if ((mask & (1 << (i-1))) == 0) continue;
                var stall=Stop(i);
                var p=stall.Origin;
                float front=stall.Yaw==180?1:-1;
                void Box(float half,float start,float end,float bottom,float top)
                {
                    float a=p.z+front*start,b=p.z+front*end;
                    bank.Box(p.x-half,p.y+bottom,Min(a,b),p.x+half,p.y+top,Max(a,b));
                }
                switch(i)
                {
                    case 1:
                        Box(6.3f,2.1f,5.25f,0,1);
                        break;
                    case 2:
                        Box(27,-22,20.25f,-2.75f,0);
                        Box(10,-12,3.5f,0,3);
                        Box(4,3.5f,5,0,1.25f);
                        for (int j=0;j<188;j++)
                        {
                            float d=20.25f+j*.25f, h=-(d-20.25f)*.423f;
                            Box(9.25f,d,d+.25f,h-1.25f,h);
                        }
                        break;
                    case 3:
                        for(int j=-51;j<51;j++)
                        {
                            float d=j*.25f;
                            Box(Sqrt(12.85f*12.85f-d*d),d,d+.25f,-2,0);
                        }
                        Box(3.5f,-2,3.5f,0,1.75f);
                        for(int j=0;j<244;j++)
                        {
                            float d=11+j*.25f,h=Max(0,(d-18.3f)*.289f);
                            Box(4.16f,d,d+.25f,h-1,h);
                        }
                        break;
                    case 4:
                        Box(6,-3,5.5f,0,9);
                        Box(3,5.5f,6.75f,0,1.25f);
                        Box(2.8f,10.5f,79,-.25f,.25f);
                        MolterCave(bank,p);
                        break;
                    default:
                        Box(12,-4,3,0,5);
                        if(i==8)
                        {
                            for(int j=0;j<10;j++)
                                Box(4.6f,3+j*.5f,3.5f+j*.5f,0,(10-j)*.25f);
                        }
                        else
                        {
                            Box(7,3,5.25f,0,3.25f);
                            Box(3.75f,5.25f,i==5?7.25f:i==6?6.25f:7,0,1.25f);
                        }
                        break;
                }
            }
        }

        // Same two-metre ledges as molter_grotto.shelf. A single span per
        // column leaves open sky over the original four approach arches.
        static void MolterCave(VoxelBank bank,Vector3 origin)
        {
            for (int d=-43;d<41;d+=2)
            for (int x=-47;x<48;x+=2)
            {
                float side=Abs(x+1.62f*Sin(d*.21f));
                float back=d+17+1.66f*Cos(x*.31f);
                float lip=15+.014f*x*x+.14f*x+2.72f*Sin(x*.34f)+1.26f*Cos(.78f*x)-d;
                float fissure=1.51f*Cos(.28f*x+.15f*d)+.93f*Sin(.71f*d-.24f*x);
                float bottom=side>=24 || back<0 ? 0 : 29-.017f*x*x+fissure;
                float ridge=Max(0,15-.97f*Abs(x-13)-.87f*Abs(d+1));
                float peak=Max(0,10-1.32f*Abs(x+17)-Abs(d+8));
                float cap=34+.091f*x-.008f*x*x+ridge+peak+fissure;
                float fall=Max(Max(0,side-25),Max(-back-2,(side-back-22)*.73f));
                float top=cap-1.86f*fall-2.8f*Max(0,d-31);
                if (lip<0)
                {
                    if (bottom>0) continue;
                    top-=6-1.96f*lip;
                }
                if (top>bottom)
                    bank.Box(origin.x+x-1,origin.y+bottom,origin.z+d-1,
                        origin.x+x+1,origin.y+top,origin.z+d+1);
            }
        }
    }

    internal sealed partial class DriveSimulation
    {
        internal bool VisitMarket(int index) => VisitMarket(index,MarketWalk.Stop(index));

        internal bool VisitMarket(int index,MarketWalk stall,string hint="1–8   Stalls")
        {
            if (!OnFoot) return false;
            var top=stall.Arrival;
            top.y=8;
            if (!world.Floor(top,3,out var floor,out var ride) || ride!=null ||
                !world.Free(floor.Point+Vector3.up*.02f))
            {
                Say("Market approach obstructed");
                return false;
            }
            StandAt(floor.Point+Vector3.up*.02f,stall.Yaw);
            Say(index+"   /   "+stall.Name+"     ·     "+hint+"     ·     R   Home");
            return true;
        }
    }
}
