using UnityEngine;
using Unity.Mathematics;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // A single flooded caldera. World height and support remain in Sand and Badlands.
    internal static class Sounding
    {
        internal static readonly Vector3 Ramp = new Vector3(110,1,837);
        internal static readonly Vector3 Mouth = new Vector3(110,-84,1090);
        internal static readonly Vector3 Heart = new Vector3(110,-140,1376);
        internal static readonly Vector3 Ledge = new Vector3(110,-145,1307);
        internal static float Breath(uint tick) => .5f+.5f*Sin(tick*(2*PI/(60f*5.4f)));
        internal static float Proximity(Vector3 p) =>
            Ease(-54,-113,p.y)*Ease(1235,1300,p.z)*Ease(1490,1420,p.z)*Ease(155,64,(p-Heart).magnitude);
        internal static bool Near(float x,float z) => z>799 && z<2395;
        internal static float Radius(float x,float z)
        {
            float a=(x-110)/740,b=(z-1580)/730;
            return Sqrt(a*a+b*b)+.016f*Sin(.041f*x+.021f*z)*Sin(.024f*z)*Clamp01(Abs(x-110)*.008f);
        }
        internal static bool Inside(Vector3 p) => Near(p.x,p.z) && Radius(p.x,p.z)<1.004f;
        internal static bool Submerged(Vector3 p) => p.y<=0 && Inside(p);
        internal static float Surface(float x,float z) => Near(x,z)?Clamp01((1.014f-Radius(x,z))*100):0;
        internal static int Bedrock(float z) => z>=812 ? -208 : Sand.Bedrock;
        static float Ease(float a,float b,float x) => SmoothStep(0,1,InverseLerp(a,b,x));
        internal static float Channel(float z)
        {
            float bend=Sin(PI*InverseLerp(1090,1260,z));
            return 110+48*bend*bend;
        }
        static float Width(float z) => 22+5*Sin(z*.083f)+83*Ease(1228,1310,z)-91*Ease(1401,1455,z);
        // Submerged shelves break the surface as narrow tilted stacks. The same
        // shape is used by the cap, contact solver and first excavation.
        static float Stack(float x,float z,float height,float seam)
        {
            float radius=Sqrt(x*x+z*z)+seam*5;
            float baseLevel=height*.13f-.56f*radius;
            float table=height*(.74f+.18f*Sin(.061f*x))-.21f*radius-1.8f*Max(0,radius-26);
            float cap=height-.24f*radius-3*Max(0,radius-12);
            return Max(baseLevel,Max(table,cap))+seam*2;
        }

        internal static float Grade(float x,float z,float old)
        {
            if(z<801) return old;
            float r=Radius(x,z);
            float rough=Sin(.047f*x+.037f*z)*Cos(.057f*z)+.51f*Sin(.12f*x+.061f*z);
            float shore=(r-1)*730;
            float swell=Sin(x*.012f+z*.005f)+.5f*Cos(z*.019f-x*.009f);
            float mountain=Min(88,Max(0,shore)*.33f)*(.83f+.24f*swell)+8*rough*Ease(9,76,shore);
            float land=Max(1.4f,mountain)+Ease(884,1007,Abs(x))*85+Ease(2354,2427,z)*78;
            land=Lerp(old,land,Ease(801,839,z));
            float basin=-Min(147,Max(0,-shore)*.29f)-Ease(0,-87,shore)*rough*9;
            float depth=Max(0,-shore);
            float cliff=-19-27*Ease(38,210,depth)+rough*6;
            float floor=Lerp(basin,cliff,Ease(20,80,depth));
            // The channel is cut down into the lake bed. Its banks physically
            // support the voxel roof and rise between the player and the vault.
            float half=Width(z);
            float u=Abs(x-Channel(z))+.83f*rough;
            float inner=1-Ease(half-4,half+15,u);
            float slot=inner*Ease(923,1067,z)*(1-Ease(1412,1454,z));
            float bottom=-115-43*Ease(1210,1300,z)+4*rough+3*Sin(.17f*z+.19f*x);
            floor=Lerp(floor,bottom,slot);
            float outer=Ease(140,260,Abs(x-110))*Ease(70,360,depth);
            floor=Lerp(floor,-138+rough*13+8*Sin(x*.015f),outer);
            if(depth>60 && (Abs(x-110)>142 || z>1490))
            {
                float reef=Max(Stack(x+137,(z-1240)*.74f,48,rough),Stack(x-397,z-1478,69,rough));
                reef=Max(reef,Stack((x+203)*.7f,z-1327,29,rough));
                reef=Max(reef,Stack(x-295,(z-1574)*.64f,33,rough));
                reef=Max(reef,Stack(x+59,(z-1870)*.57f,66,rough));
                reef=Max(reef,Stack(x-153,(z-2020)*.7f,45,rough));
                float blend=Max(Ease(142,200,Abs(x-110)),Ease(1490,1580,z))*Ease(60,112,depth);
                floor=Lerp(floor,Max(floor,reef),blend);
            }
            floor=Lerp(floor,(r-1)*152,1-Ease(1,15,Abs(shore)));
            float grade=Lerp(floor,land,Ease(0,8,shore));
            float apron=(1-Ease(10,35,Abs(x-110)))*Ease(802,831,z)*(1-Ease(847,858,z));
            return Lerp(grade,Min(1,(850-z)*.19f),apron);
        }

        internal static Vector3 Flow(Vector3 p,uint tick)
        {
            float t=tick/60f;
            float pull=Ease(1080,1190,p.z)*(1-Ease(1360,1390,p.z));
            float lateral=Sin(.075f*p.z+t*.48f);
            var flow=new Vector3(.54f*lateral,.21f*Cos(t*.56f+p.x*.15f),
                .43f*Cos(.086f*p.x+t*.27f)+pull*(.54f+.76f*Sin(t*.88f)));
            if(p.z<1240 || p.y> -64) return flow;
            var outward=p-Heart;
            float pulse=Pow(Breath(tick),5);
            return flow+outward.normalized*(Proximity(p)*(-1.04f+5.9f*pulse));
        }

        // The resting animal diverts the current around its shell. Leave
        // clearance over its back, behind it and either side of its feet.
        internal static void Deflect(Vector3 p,ref Vector3 velocity)
        {
            var d=p-Heart;
            if(d.sqrMagnitude>68*68) return;
            var n=new Vector3(d.x/45,d.y/42,d.z/49);
            float range=n.magnitude;
            if(range>=1.14f) return;
            n=range>.001f?n/range:Vector3.back;
            if(n.y<0 && p.y< -148) n=Vector3.ProjectOnPlane(n,Vector3.up).normalized;
            float speed=Vector3.Dot(n,velocity);
            float minSpeed=Lerp(5,-45,Ease(.98f,1.14f,range));
            if(speed<minSpeed) velocity+=n*(minSpeed-speed);
        }

        internal const int MarkerPairs=32;
        // Shared by construction and presentation. A removed lamp must lose
        // its pool of light without moving the rest of the route.
        internal static Vector3 MarkerBase(int i,int side,out float bed)
        {
            float z=887+15*i;
            float w=10+Ease(1268,1320,z)*47;
            float mid=Channel(z)+side*w;
            bed=Sand.Bed(mid,z);
            float y=Max(bed+3,-8-80*Ease(893,1080,z))-Ease(1237,1309,z)*56;
            return new Vector3(mid,y,z);
        }

        internal static void Build(VoxelBank bank,VoxelBank works)
        {
            // A roof of bonded blocks on the shoulders of the submerged canyon.
            // Broad strata keep the number of exposed faces manageable.
            for(int z=1072;z<1450;z+=2)
            for(int x=-28;x<250;x+=2)
            {
                float u=x+1-Channel(z);
                float width=Width(z);
                float margin=width+21-Abs(u);
                if(margin<0 || z<1084+6*Sin(x*.16f)+2*Sin(x*.45f)) continue;
                float hall=Ease(1225,1302,z);
                float ratio=Clamp01(Abs(u)/width);
                float seam=3*Sin(.13f*z+.093f*x)+1.5f*Sin(.24f*x)+Badlands.Noise(x/4,z/4)*1.25f;
                float y=-53+hall*29-14*ratio*ratio+seam;
                float upper=Min(-8,y+5+3*Ease(0,18,margin));
                if(margin<13) y-=12*Ease(13,5,margin);
                if(z>1305 && z<1341 && Abs(x-157)<9+seam) continue;
                bank.Box(x,y,z,x+2,upper,z+2);
            }
            // A broken gallery below the main vault. Keep the approach
            // and the two return channels open between the buttresses.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<28;i++)
            {
                float z=1304+i*4;
                float x=110+side*(23+37*Ease(1307,1344,z)+10*Sin(.57f*i));
                float floor=Sand.Bed(x,z)-4;
                float h=18+12*Sin(.87f*i)+54*Ease(1321,1360,z);
                for(int j=0;j<14;j++)
                {
                    float f=j/14f;
                    float r=1.2f+4.8f*(1-f)+1.93f*Badlands.Noise(i,j);
                    float cx=x+side*4*f;
                    bank.Box(cx-r,floor+f*h-1,z-r,cx+r,floor+(j+1)*h/14,z+r);
                }
            }
            for(int i=-13;i<=13;i++)
            {
                float x=110+4*i;
                float z=1334+4*Sin(i*.84f);
                float end=-89-6*Cos(i*2.28f)-9*Abs(i/13f);
                for(int k=0;k<11;k++)
                {
                    float r=1.1f+.21f*k+Badlands.Noise(i,k);
                    float y=Lerp(end,-21,k/11f);
                    bank.Box(x-r,y,z-r,x+r,y+8,z+r);
                }
            }
            // Ragged stepped architraves break up the portal. Keep the marked lane clear.
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<55;i++)
            {
                float z=1070+Badlands.Noise(i,side)*50;
                float arm=26+Abs(Badlands.Noise(i,12))*102;
                float x=110+side*arm;
                float floor=Sand.Bed(x,z);
                float height=8+29*Abs(Sin(i*3.7f));
                for(int y=0;y<height;y+=3)
                {
                    float radius=Max(.5f,2.4f+2*Badlands.Noise(i,y)+.07f*(height-y));
                    bank.Box(x-radius,floor+y-3,z-radius,x+radius,floor+y+.5f,z+radius);
                }
            }
            for(int i=0;i<90;i++)
            {
                float a=i*2.39996f;
                int cx=RoundToInt(110+(25+140*Repeat(i*.618f,1))*Sin(a)),cz=RoundToInt(967+94*Cos(a));
                if(Abs(cx-110)<17) continue;
                float bottom=Sand.Bed(cx,cz);
                int h=Min(7+(i*17)%24,Max(2,(int)(-bottom*.8f)));
                for(int x=-10;x<=10;x++) for(int z=-10;z<=10;z++)
                {
                    float k=1-Sqrt(x*x+z*z)/10+Badlands.Noise(x+cx,z+cz)*.21f;
                    if(k>0) bank.Column(2*cx+x,2*cz+z,FloorToInt(bottom*2)-14,FloorToInt(2*(bottom+h*k)));
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=110+side*6;
                for(int i=0;i<4;i++)
                {
                    float z=835+i*10;
                    float y=Sand.Bed(x,z);
                    works.Box(x,y-1,z,x+1,y+2,z+1,Belfry.Iron);
                    works.Box(x,y+2,z,x+1,y+2.5f,z+1,Belfry.Safety);
                    works.Box(x+.25f,y+2.5f,z+.25f,x+.75f,y+2.75f,z+.75f,Belfry.Cold);
                }
                // Twin rows descending into the trench and on through the turns.
                for(int i=0;i<MarkerPairs;i++)
                {
                    var marker=MarkerBase(i,side,out float bed);
                    float mid=marker.x,y=marker.y,z=marker.z;
                    bank.Box(mid-1,bed-3,z-1,mid+1,y,z+1);
                    bank.Box(mid-2,y-1,z-2,mid+2,y,z+2);
                    works.Box(mid-.8f,y,z-.8f,mid+.8f,y+1.75f,z+.8f,Belfry.Cold);
                }
            }
        }

        internal static List<Fitting> Tender()
        {
            var parts=new List<Fitting>();
            void Fit(int kind,int x,int y,int z,int paint=0) =>
                parts.Add(new Fitting(kind,new int3(x,y,z),GarageDesigns.Size(kind)){Paint=paint});
            for(int i=-4;i<=0;i+=4)
            {
                Fit(5,i,3,-6);
                Fit(14,i,3,-2);
                Fit(5,i,3,2);
                int x=i<0?-6:4;
                for(int z=-6;z<=0;z+=6)
                {
                    Fit(GarageDesigns.Trim,x,3,z);
                    Fit(GarageDesigns.Wheel,i<0?-8:6,0,z);
                    Fit(10,x,5,z+2);
                }
                Fit(GarageDesigns.Screw,x,3,-8);
                Fit(11,i<0?-4:1,4,4);
            }
            Fit(GarageDesigns.Chair,-1,4,0);
            Fit(GarageDesigns.Locker,-2,4,-5);
            Fit(12,-4,4,-4);
            Fit(12,2,4,-4);
            Fit(1,-1,4,3);
            return parts;
        }
    }
}
