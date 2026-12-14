using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class MotorPool
    {
        internal bool BlocksWindow(Vector3 eye,Vector3 target,Fitting seat)
        {
            for (int i=1; i<24; ++i)
            {
                Vector3 point = Vector3.Lerp(eye,target,i/24f);
                var other = At(point);
                if (other != null && other != seat && other.Structural && other.Type < 6 && point.y > target.y-.14f) return true;
            }
            return false;
        }

        internal float EffectiveMass(Vector3 point,Vector3 normal)
        {
            var arm = point-Centre;
            var torque = Quaternion.Inverse(Body.Rotation*Shape.InertiaOrientation)*Vector3.Cross(arm,normal);
            var inverse = Shape.DynamicMass.InverseInertia;
            return 1f/(1f/Shape.Mass + Vector3.Dot(torque,Vector3.Scale(torque,inverse)));
        }

        internal Vector3 ContactPoint(Vector3 normal,Badlands rocks)
        {
            Vector3 direction = Quaternion.Inverse(Body.Rotation)*-normal;
            float score = float.NegativeInfinity;
            Vector3 result = Centre;
            foreach (var part in Parts)
            {
                Vector3 ext = (Unity.Mathematics.float3)part.Size*.125f;
                Vector3 candidate = part.Center + Vector3.Scale(direction,ext);
                float rank = Vector3.Dot(candidate,direction);
                var point = Body.Transform(candidate);
                if (rocks.Solid(point-normal*.08f)) rank+=100;
                if (rank > score) { result=point; score=rank; }
            }
            return result;
        }
    }

    internal sealed partial class DriveSimulation
    {
        void PairContacts()
        {
            for (int i=0;i<Rides.Length;i++)
            for (int j=i+1;j<Rides.Length;j++)
            {
                var a = Rides[i];
                var b = Rides[j];
                if (a.Sleeping && b.Sleeping) continue;
                var separation = a.Body.Position-b.Body.Position;
                if (separation.sqrMagnitude > (a.Radius+b.Radius)*(a.Radius+b.Radius)) continue;
                Vector3 n = default;
                float d = 0;
                if (!VoxelShape.Touch(b.Shape.Blob,b.Body.Local(a.Body.Position),
                    Quaternion.Inverse(b.Body.Rotation)*a.Body.Rotation,a.Shape.Blob,ref n,ref d,out var hit)) continue;
                n = b.Body.Rotation*n.normalized;
                // The construction box around a tyre includes compression
                // travel. Do not apply a second hard impact to a loaded patch.
                // Recheck the chassis, retaining side and underside contacts.
                bool onB=n.y>.72f && DeckSurface.Carried(a,b);
                bool onA=n.y<-.72f && DeckSurface.Carried(b,a);
                if (onA || onB)
                {
                    var sa=onB ? a.Hull : a.Shape;
                    var sb=onA ? b.Hull : b.Shape;
                    n=default;
                    d=0;
                    if (!sa.Blob.IsCreated || !sb.Blob.IsCreated ||
                        !VoxelShape.Touch(sb.Blob,b.Body.Local(a.Body.Position),
                            Quaternion.Inverse(b.Body.Rotation)*a.Body.Rotation,sa.Blob,ref n,ref d,out hit)) continue;
                    n=b.Body.Rotation*n.normalized;
                }
                var point = b.Body.Transform(hit);
                float share = b.Shape.Mass/(a.Shape.Mass+b.Shape.Mass);
                a.Body.Position += n*d*share;
                b.Body.Position -= n*d*(1-share);
                float speed = -Vector3.Dot(a.VelocityAt(point)-b.VelocityAt(point),n);
                if (speed <= 0) continue;
                var impulse = n * (speed*1.18f/(1/a.EffectiveMass(point,n)+1/b.EffectiveMass(point,n)));
                session.Push(a,impulse,point);
                session.Push(b,-impulse,point);
                ImpactAt(a,speed*share*1.55f,point,n,false);
                ImpactAt(b,speed*(1-share)*1.55f,point,-n,false);
            }
        }

        internal void ImpactAt(MotorPool rig,float speed,Vector3 point,Vector3 normal,bool landing)
        {
            if (rig.HitDelay>0) return;
            if (rig==Active || (point-Diver.Position).sqrMagnitude<64) Record(speed,point,normal);
            if (speed < (landing ? 16 : 6)) return;
            float energy = (speed-(landing ? 13 : 4))*Mathf.Sqrt(rig.EffectiveMass(point,normal))*.52f;
            rig.HitDelay=16;
            if (rig.Strike(point,energy,world) && rig==Active) Say("Part lost   /   B   Workshop on foot");
        }

        void Recover(int option)
        {
            if (option==4 || option==0 && OnFoot) { ReturnHome(); Say("Switchyard   /   Service deck"); return; }
            var ride = Active ?? Last;
            if (ride==null) { Say("No recent ride"); return; }
            bool restore=option==3;
            bool home=option==2;
            var basePoint=restore && OnFoot ? Diver.Position : ride.Body.Position;
            var heading=restore && OnFoot ? Diver.Yaw : ride.Body.Yaw;
            Pose desired = home ? Switchyard.Pitch(ride.Design) :
                new Pose(basePoint,Quaternion.Euler(0,heading,0));
            // A sheared side pod might no longer fit. Test the whole build
            // before touching any live part, charge or seat.
            using var rebuilt=restore ? new VoxelShape() : null;
            if (restore) ride.PreviewRepair(rebuilt);
            if (!world.SafePitch(ride,desired,home,out var free,rebuilt)) { Say("Recovery area blocked"); return; }
            if (restore)
            {
                var socket=Seat;
                ride.Restore();
                if (!OnFoot) Seat=ride.At(socket.Min);
                ride.HitDelay=0;
            }
            ride.Place(free,keepCharge:!restore);
            Say(ride.Name + (option==3 ? "   /   Restored" : "   /   Recovered"));
        }
    }

    internal sealed partial class Valley
    {
        internal bool SafePitch(MotorPool ride,Pose pose,bool home,out Pose free,VoxelShape rebuilt=null)
        {
            free = pose;
            var shape=rebuilt ?? ride.Shape;
            int radius=rebuilt!=null ? ride.RepairRadius : ride.Radius;
            for (int i=0;i<17;i++)
            {
                var probe = pose.position + pose.rotation*Quaternion.Euler(0,(i-1)*45,0)*Vector3.forward*
                    (i==0 ? 0 : (i<=8?1:2)*(radius+2));
                if (Mathf.Abs(probe.x)>1016-radius || probe.z<radius-1016 || probe.z>2424-radius) continue;
                if (!Rocks.Sample(probe+Vector3.up*4,13,out var hit) || hit.Normal.y<.76f) continue;
                var p = hit.Point+Vector3.up*.22f;
                // Sample both ends of each tyre. The complete flat fitting box must
                // clear the high side of an incline before the suspension settles.
                float lift=p.y;
                foreach (var part in rebuilt!=null ? ride.RepairParts : ride.Parts)
                {
                    if (!GarageDesigns.IsWheel(part.Type) && part.Type!=GarageDesigns.Pad && part.Min.y>=0) continue;
                    float half=GarageDesigns.Size(part.Type).z*.125f;
                    float low=Mathf.Min(0,part.Min.y*VoxelShape.Cell);
                    for (int end=-1;end<=1;end+=2)
                    {
                        Vector3 local=part.Center+GarageDesigns.Orientation(part)*Vector3.forward*(end*half);
                        local.y=0;
                        var tyre=p+pose.rotation*local;
                        if (Rocks.Sample(tyre+Vector3.up*2,3,out var ground))
                            lift=Mathf.Max(lift,ground.Point.y+.07f-low);
                    }
                }
                p.y=lift;
                if (home && i==0 && hit.Point.y<pose.position.y-.3f) continue;
                bool blocked = Sim.OnFoot && (Sim.Diver.Position-p).sqrMagnitude < radius*radius;
                foreach (var other in Rides)
                    if (ride != other && (other.Body.Position-p).magnitude < radius+other.Radius) blocked=true;
                Vector3 n = default;
                float depth = .01f;
                if (blocked || Sim.Maw.Solid(p,radius,radius) || Rocks.Contact(p,pose.rotation,shape.Blob,radius,ref n,ref depth)) continue;
                free.position = p;
                return true;
            }
            return false;
        }
    }
}
