using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Cross sections in world metres. The lining follows these columns. Hulls,
    // swimmers and the camera query the same opening and digestive tract.
    internal sealed class Forge
    {
        internal const int Lip=1334, Throat=1342, End=1446, Half=37;
        internal const float X=110, Y=-134, Pitch=1.25f, Lift=15;
        internal const int Rows=(End-Throat)/2, Finds=12;
        internal static readonly Vector3 Face=new Vector3(X,Y,Lip);
        internal readonly struct Column
        {
            internal readonly float Lo,Hi,Floor,Roof;
            internal bool Exists => Hi>Lo;
            internal bool Hollow => Roof>Floor;
            internal Column(int row,int cell)
            {
                float z=Throat+row*2+1;
                var p=Spine(z);
                float x=cell*Pitch+X-p.x;
                float gut=SmoothStep(0,1,InverseLerp(1376,1400,z));
                float neck=SmoothStep(0,1,InverseLerp(1342,1364,z));
                float tail=SmoothStep(0,1,InverseLerp(1420,1446,z));
                float width=21-10*neck+16*gut-17*tail;
                float height=16-7*neck+11*gut-11*tail;
                float ridge=Cos(row*1.32f);
                float side=Abs(x)/(width+ridge*.77f);
                float shell=Abs(x)/(36+6*gut+ridge*1.6f);
                float rough=.43f*Sin(cell*2.9f+row*.57f)+.32f*Cos(cell+row*3.1f);
                float edge=Sqrt(Max(0,1-shell*shell));
                Lo=shell<1?p.y-(32+gut*3)*edge+rough:0;
                Hi=shell<1?p.y+(40+ridge*1.8f)*edge+rough:0;
                float span=height*Sqrt(Max(0,1-side*side*side))+rough+ridge*1.14f;
                bool open=side<1 && span>1 && row<Rows-1 && (row!=0 || Abs(cell)<=16);
                Floor=open?p.y-span:p.y;
                Roof=open?p.y+span:p.y;
            }
        }
        static Column[,] MakeColumns()
        {
            var result=new Column[Rows,Half*2+1];
            for(int r=0;r<Rows;r++)
                for(int j=-Half;j<=Half;j++) result[r,j+Half]=new Column(r,j);
            return result;
        }
        static readonly Column[,] walls=MakeColumns();
        internal static Column At(int r,int j)=>walls[r,j+Half];
        internal static Vector3 Spine(float z)
        {
            float bend=SmoothStep(0,1,InverseLerp(1347,1375,z));
            float chamber=SmoothStep(0,1,InverseLerp(1375,1409,z));
            return new Vector3(X+8*bend-11*chamber,Y+9*bend-6*chamber,z);
        }

        // Teeth meet at a wavy seam on closing. Outside the central lane the
        // jaw tapers into the cheeks. Teeth and backing both follow the hinge.
        internal static float Seam(int j)=>Y+2.15f*Cos(j*.25f)+.56f*Sin(j*1.92f);
        internal static float Bite(int j)=>2.64f+1.24f*Cos(j*2.81f)+2*Pow(Abs(j)/16f,3)
            +(Abs(j)==12 || Abs(j)==8 ? 3.1f:0);
        internal float Aperture => SmoothStep(0,1,travel);
        internal float Alert { get; private set; }
        internal bool Swallowed { get; private set; }
        internal bool Returning { get; private set; }
        internal int Taken { get; private set; }
        internal int Count { get; private set; }
        internal int Cells { get; private set; }
        internal float Surge => 1+.05f*Cells;
        internal int Nearest { get; private set; }=-1;
        float travel, closedTime;
        internal bool Sealed => Swallowed && !Returning && travel==0;
        internal bool Owned(int id)=>(Taken&(1<<id))!=0;
        internal static bool Within(Vector3 p)
        {
            if(p.z<Throat || p.z>=End || Abs(p.x-X)>46 || Abs(p.y-Y)>36) return false;
            var c=At(FloorToInt((p.z-Throat)*.5f),FloorToInt((p.x-X)/Pitch+.5f));
            return c.Hollow && p.y>c.Floor && p.y<c.Roof;
        }

        internal bool Solid(Vector3 p,float radius=0,float height=0)
        {
            if(p.z+radius<Lip || p.z-radius>=End || Abs(p.x-X)>57+radius ||
               p.y-height> -72 || p.y+height< -179) return false;
            if(p.z+radius>=1385)
                for(int k=0;k<Finds/3;k++)
                {
                    // Only the compact core of each swallowed wreck blocks a swim.
                    var delta=p-Wreck(k);
                    delta.y=Max(0,Abs(delta.y)-Max(0,height-radius));
                    float reach=WreckRadius+radius;
                    if(delta.sqrMagnitude<reach*reach) return true;
                }
            int left=Max(-Half,FloorToInt((p.x-radius-X)/Pitch+.5f));
            int right=Min(Half,FloorToInt((p.x+radius-X)/Pitch+.5f));
            int first=Max(0,FloorToInt((p.z-radius-Throat)*.5f));
            int last=Min(Rows-1,FloorToInt((p.z+radius-Throat)*.5f));
            for(int j=left;j<=right;j++)
            {
                if(p.z-radius<Throat && Abs(j)<=16 && Abs(p.y-Y)<32+height &&
                   Abs(p.y-Seam(j))+height+Bite(j)>=Aperture*Lift) return true;
                for(int r=first;r<=last;r++)
                {
                    var wall=At(r,j);
                    if(wall.Exists && p.y+height>wall.Lo && p.y-height<wall.Hi &&
                        (p.y-height<=wall.Floor || p.y+height>=wall.Roof)) return true;
                }
            }
            return false;
        }

        internal void Constrain(MotorPool ride)
        {
            var b=ride.Body;
            if(b.Position.z<Lip-ride.Radius || b.Position.z>End+ride.Radius) return;
            float r=ride.Radius;
            if(!Solid(b.Position,r,r)) return;
            var next=b.Previous;
            for(int axis=0;axis<3;axis++)
            {
                var step=next;
                step[axis]=b.Position[axis];
                if(Solid(step,r,r)) b.Velocity[axis]=0;
                else next=step;
            }
            b.Position=next;
        }

        static bool InBite(Vector3 p,float r)=>p.z>=Lip-r-1 && p.z<Throat+r+1 &&
            Abs(p.x-X)<21+r && Abs(p.y-Y)<33+r;

        internal void Step(Vector3 p,MotorPool[] rides)
        {
            const float dt=DriveSimulation.TickDelta;
            bool near=(p-Face).sqrMagnitude<(travel>0?63*63:46*46) && p.y< -88;
            bool inside=Within(p) && !Solid(p);
            bool occupied=InBite(p,1);
            foreach(var rig in rides)
                if(InBite(rig.Body.Position,rig.Radius)) { occupied=true; break; }
            if(!inside && !occupied && (p.z<Lip-1 || !near))
            {
                Swallowed=Returning=false;
                closedTime=0;
            }
            if(inside && p.z>=Throat+15 && !Swallowed)
            {
                Swallowed=true;
                closedTime=0;
            }
            if(Sealed)
            {
                closedTime+=dt;
                if(closedTime>=1.35f && inside && p.z<Throat+13) Returning=true;
            }
            // A hull straddling the lip holds it. Reversing mid-swallow must
            // still permit a return instead of leaving the gate half closed.
            if(Swallowed && occupied && inside && p.z<Throat+5 && travel>0) Returning=true;
            bool awake=near || occupied || inside;
            Alert=MoveTowards(Alert,awake?1:0,dt*(awake?.84f:.41f));
            bool open=(occupied && !Sealed) || Returning || (awake && !Swallowed && Alert>.54f);
            travel=MoveTowards(travel,open?1:0,dt/(open?(Returning?2.3f:5.2f):(Swallowed?2.1f:4.2f)));
            Nearest=inside?Closest(p+Vector3.up,3.65f):-1;
        }

        // Four lost expeditions. A tag, a pressure cell and an enamel tin at
        // each site, in different positions around the wreckage.
        internal static Vector3 Drift(int id)=>id switch
        {
            0=>new Vector3(114,-130,1390),
            1=>new Vector3(92,-137,1407),
            2=>new Vector3(121,-124,1418),
            _=>new Vector3(107,-134,1434)
        };
        internal const float WreckRadius=1.04f;
        internal static Vector3 Wreck(int id)=>Drift(id)+new Vector3((id%2==0?1:-1)*.68f,-.25f,2.45f);
        internal static Vector3 Find(int id)
        {
            int station=id/3;
            float sign=station%2==0?1:-1;
            return Drift(station)+((id%3) switch
            {
                0=>new Vector3(-1.24f*sign,.17f,-.56f),
                1=>new Vector3(1.57f*sign,.32f,-1.61f),
                _=>new Vector3(2.69f*sign,.12f,.74f)
            });
        }
        internal int Closest(Vector3 p,float limit)
        {
            int best=-1;
            float d=limit*limit;
            for(int i=0;i<Finds;i++)
            {
                if(Owned(i)) continue;
                float next=(Find(i)-p).sqrMagnitude;
                if(next<d) { best=i; d=next; }
            }
            return best;
        }
        internal static string Label(int id)=>(id%3) switch
        {
            0=>"Diver tag",
            1=>"Pressure cell",
            _=>LostFreight.Name(4+id/3)+" enamel"
        };
        static string Log(int station)=>station switch
        {
            0=>"Senn   /   We moored to a tooth.",
            1=>"Ivo   /   The current changes when it breathes.",
            2=>"Lin   /   We heard the others through the hull.",
            _=>"Orr   /   Return to the teeth. Wait for the next breath."
        };
        internal bool Take(DriveSimulation s)
        {
            int id=Nearest;
            if(id<0 || Owned(id) || !s.Swimming ||
                (Find(id)-s.Diver.Position-Vector3.up).sqrMagnitude>3.65f*3.65f) return false;
            Taken|=1<<id;
            Count++;
            Nearest=-1;
            int station=id/3;
            string text;
            if(id%3==0) text=Log(station);
            else if(id%3==1)
            {
                Cells++;
                text="Water jet   /   +"+(Cells*5)+"% pack thrust";
            }
            else
            {
                s.UnlockEnamel(4+station);
                text=Label(id)+"   /   C in the driver's seat";
            }
            s.Say(text);
            return true;
        }
    }
}
