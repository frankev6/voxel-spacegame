using UnityEngine;
using static Game.App.Drywake.GarageDesigns;

namespace Game.App.Drywake
{
    // SPEC-94 WLD-016. All timers count simulation ticks. Presentation only reads these poses.
    internal sealed class WardenFlight
    {
        internal sealed class Drone
        {
            internal Vector3 Position, Mark, Flash, DownAt;
            internal int Health, Delay, Fragments;
        }

        internal struct Bolt
        {
            internal Vector3 Position, Step;
            internal int Ticks;
        }

        internal const int Charge=90, Burn=180, Cycle=480;
        internal readonly Drone[] Wing={new Drone(),new Drone(),new Drone()};
        internal readonly Bolt[] Shots=new Bolt[16];
        internal Fitting Mount { get; private set; }
        internal MotorPool Owner { get; private set; }
        internal int Count { get; private set; }
        internal int Alive { get; private set; }
        internal Vector3 Direction, Origin, End, Impact;
        internal int Age, Beam, Hit, Fired, Strikes, Defeated;
        bool released;
        internal bool Busy => Charging || Burning || Mount?.Type==Tempest && Age>0 && Age<9;
        internal bool Charging => !released && Mount?.Type==Rift && Age>0 && Age<=Charge;
        internal bool Burning => !released && Mount?.Type==Rift && Age>Charge && Age<=Charge+Burn;
        internal string Name => Mount?.Type switch { Rift=>"Convergence", Tempest=>"Tempest", Echo=>"Echo", _=>"" };
        internal string Status => Charging ? "Charge "+Age*100/Charge+"%" : Burning ? "Burn" :
            Age>0 && Mount?.Type==Rift ? "Cool "+((Cycle-Age+5)/6*.1f).ToString("0.0")+" s" : Name;
        uint revision;
        int elapsed;
        Vector3 course;
        Vector3 side => Vector3.Cross(Vector3.up,course);
        const float Reach=110;

        internal static Vector3 Port(int type) => type switch
        {
            Tempest => new Vector3(0,.139f,.38f), Echo => new Vector3(0,.079f,.34f),
            _ => new Vector3(0,.04f,.38f)
        };

        void Select(MotorPool ride, int change)
        {
            if (Owner==ride && (ride==null || (revision==ride.Revision && change==0))) return;
            int index=0;
            Count=0;
            if (ride!=null)
            {
                revision=ride.Revision;
                foreach (var part in ride.Parts)
                {
                    if (!IsTurret(part.Type)) continue;
                    if (part==Mount) index=Count;
                    Count++;
                }
            }
            Fitting next=null;
            if (Count>0)
            {
                index=(index+Count+change)%Count;
                foreach (var part in ride.Parts)
                    if (IsTurret(part.Type) && index--==0) { next=part; break; }
            }
            Owner=ride;
            if (Mount==next) return;
            Mount=next;
            Age=Beam=0;
            released=true;
            if (Mount!=null) Direction=ride.Body.Rotation*Orientation(next)*Vector3.forward;
        }

        void Disengage()
        {
            Recall();
            System.Array.Clear(Shots,0,Shots.Length);
            Hit=0;
        }

        void Recall()
        {
            Alive=0;
            foreach (var drone in Wing) drone.Health=drone.Fragments=0;
        }

        // T calls a flight into open space ahead. A roof, cliff or wall can deny a spawn.
        void Call(Valley world, Ray look)
        {
            if (Alive>0) { Recall(); world.Sim.Say("Wardens recalled"); return; }
            if (Mount==null) { world.Sim.Say("Fit a turret or try Ballast, Kite or Splinter"); return; }
            course=Vector3.ProjectOnPlane(look.direction,Vector3.up).normalized;
            if (course.sqrMagnitude<.5f) return;
            elapsed=0;
            for (int i=0;i<Wing.Length;i++)
            {
                var d=Wing[i];
                var p=Station(i);
                d.Fragments=0;
                var delta=p-look.origin;
                if (world.Trace(look.origin,delta.normalized,delta.magnitude,out _,Owner)) continue;
                d.Position=p;
                d.Health=100;
                d.Flash=default;
                d.Delay=138+i*72;
                Alive++;
            }
            world.Sim.Say(Alive>0 ? "Wardens inbound   /   T to recall" : "Face open ground to call wardens");
        }

        Vector3 Station(int i)
        {
            float phase=elapsed*.018f+i*2.1f;
            var p=Owner.Centre+course*(29+i*6+4*Mathf.Sin(phase*.6f))+
                side*((i==0?0:i==1?-13:13)+6*Mathf.Sin(phase));
            p.y+=5+i*1.2f+1.6f*Mathf.Sin(phase*1.5f);
            return p;
        }

        void Pursue(Valley world)
        {
            elapsed++;
            for (int i=0;i<Wing.Length;i++)
            {
                var d=Wing[i];
                if (d.Fragments>0) d.Fragments--;
                if (d.Health<=0) continue;
                var desired=Station(i);
                var next=Vector3.MoveTowards(d.Position,desired,.39f);
                if (world.Rocks.Solid(next-Vector3.up*1.5f)) next=d.Position+Vector3.up*.35f;
                if (!world.Rocks.Solid(next)) d.Position=next;
                if ((d.Position-Owner.Centre).sqrMagnitude>Reach*Reach)
                {
                    d.Health=0;
                    if (--Alive==0) world.Sim.Say("Outran the patrol");
                    continue;
                }
                if (--d.Delay==45) d.Mark=Owner.Centre;
                if (d.Delay>0) continue;
                d.Delay=210;
                var line=(d.Mark-d.Position).normalized;
                // Snapshot the warning point. Moving away or using the terrain breaks the attack.
                if (!world.Trace(d.Position,line,(d.Mark-d.Position).magnitude+2,out d.Flash) ||
                    Owner.At(d.Flash)==null || world.Rocks.Solid(d.Flash)) continue;
                Owner.Strike(d.Flash,27,world);
                Strikes++;
                world.Sim.Record(8,d.Flash,-line);
            }
        }

        internal static float Intersect(Vector3 from,Vector3 dir,Vector3 center,float radius)
        {
            var delta=center-from;
            float along=Vector3.Dot(dir,delta);
            float chord=radius*radius-delta.sqrMagnitude+along*along;
            if (along<0 || chord<0) return float.PositiveInfinity;
            return Mathf.Max(0,along-Mathf.Sqrt(chord));
        }

        // First visible shell wins. The sight has modest assistance, the actual pulse still checks cover.
        Drone Nearest(Vector3 from,Vector3 dir,float radius,ref float distance)
        {
            Drone target=null;
            foreach (var d in Wing)
            {
                if (d.Health<=0) continue;
                float t=Intersect(from,dir,d.Position,radius);
                if (t>=distance) continue;
                distance=t;
                target=d;
            }
            return target;
        }

        bool Cast(Valley world,Vector3 from,Vector3 dir,float range,int power,out Vector3 end)
        {
            var target=Nearest(from,dir,1.65f,ref range);
            if (world.Trace(from,dir,range,out end,Owner)) return true;
            if (target==null) return false;
            if (power>0)
            {
                Hit=8;
                Impact=end;
                target.Health=Mathf.Max(0,target.Health-power);
                if (target.Health==0)
                {
                    Defeated++;
                    target.Fragments=42;
                    target.DownAt=target.Position;
                    if (--Alive==0) world.Sim.Say("Sky clear   /   T to call another patrol");
                }
            }
            return true;
        }

        void UpdateBolts(Valley world)
        {
            for (int i=0;i<Shots.Length;i++)
            {
                ref var b=ref Shots[i];
                if (b.Ticks==0) continue;
                b.Ticks--;
                if (Cast(world,b.Position,b.Step.normalized,b.Step.magnitude,26,out var point)) b.Ticks=0;
                b.Position=point;
            }
        }

        internal void Step(Valley world,DriveInput input)
        {
            var s=world.Sim;
            var ride=s.Driver ? s.Active : null;
            if (Owner!=ride) Disengage();
            Select(ride,Busy?0:input.CycleMount);
            if (ride==null) return;
            if (input.Patrol) Call(world,input.Aim);
            Pursue(world);
            // A hit may have removed a turret or the seat supporting the driver.
            Select(ride.Parts.Contains(s.Seat)?ride:null,0);
            if (Owner==null) { Disengage(); return; }
            UpdateBolts(world);
            if (Hit>0) Hit--;
            if (Beam>0) Beam--;
            if (Mount==null) return;
            int type=Mount.Type;
            int interval=type==Rift?Cycle:type==Echo?32:39;
            // Swapping mounts, or leaving the seat, cannot refresh an installed fitting.
            int remaining=(int)(Mount.ReadyTick-s.Tick);
            Age=remaining>0 && remaining<=interval ? interval-remaining+1 : 0;
            if (Age==0 && (input.Fire || input.Trigger))
            {
                Age=1;
                released=false;
                Mount.ReadyTick=s.Tick+(uint)interval;
            }
            var pivot=ride.Body.Transform(Mount.Center);
            var aim=input.Aim;
            float distance=Reach;
            var near=Nearest(aim.origin,aim.direction,2.3f,ref distance);
            Vector3 goal=near?.Position ?? aim.GetPoint(distance);
            if (aim.direction.sqrMagnitude>.5f)
            {
                if (near==null && (Charging || Burning || Age==1 || type==Tempest && Age is 5 or 9) && world.Trace(aim.origin,aim.direction,Reach,out var wall,ride)) goal=wall;
                var want=(goal-pivot).normalized;
                if (want.sqrMagnitude>.5f)
                    Direction=Vector3.RotateTowards(Direction,want,((Charging || Burning) && Age>1 ? .5f : 7f)*Mathf.Deg2Rad,0);
            }
            Origin=pivot+Quaternion.LookRotation(Direction,ride.Body.Rotation*Vector3.up)*Port(type);
            if (Age==0 || released) return;
            if (type==Tempest && (Age==1 || Age==5 || Age==9))
            {
                Shots[Fired++%Shots.Length]=new Bolt {Position=Origin,Step=Direction*2.25f,Ticks=49};
            }
            if (type==Echo && Age==1)
            {
                Fired++;
                Beam=8;
                Cast(world,Origin,Direction,Reach,36,out End);
            }
            if (Charging || Burning)
            {
                if (Age==Charge+1) Fired++;
                Cast(world,Origin,Direction,Reach,Burning?2:0,out End);
            }
        }
    }
}
