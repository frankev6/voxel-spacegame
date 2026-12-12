using UnityEngine;
using Unity.Physics;

namespace Game.App.Drywake
{
    // One cast against committed fitting geometry, shared by boots and tyres.
    // Remember the starting motion so that a carrier's place in the solver
    // loop cannot change what another ride feels at the tread.
    internal readonly struct DeckPose
    {
        internal readonly MotorPool Ride;
        readonly Vector3 position, centre, velocity, spin;
        readonly Quaternion rotation, inverse;

        internal DeckPose(MotorPool ride)
        {
            Ride=ride;
            position=ride.Body.Position;
            rotation=ride.Body.Rotation;
            inverse=Quaternion.Inverse(rotation);
            centre=ride.Centre;
            velocity=ride.Body.Velocity;
            spin=ride.Body.AngularVelocity;
        }

        internal bool Near(Vector3 at,float range)
        {
            float sum=Ride.Radius+range;
            return (position-at).sqrMagnitude<=sum*sum;
        }

        internal bool Top(Vector3 top,float range,ref GroundHit ground,bool found)
        {
            if (!Near(top,range) || !Ride.Shape.Blob.IsCreated) return false;
            var ray=new RaycastInput {
                Start=inverse*(top-position), End=inverse*(top-position-Vector3.up*range),
                Filter=CollisionFilter.Default };
            if (!Ride.Shape.Blob.Value.CastRay(ray,out Unity.Physics.RaycastHit hit)) return false;
            float clearance=range*hit.Fraction;
            if (found && clearance>=ground.Clearance) return false;
            Vector3 point=top-clearance*Vector3.up;
            ground=new GroundHit { Point=point, Normal=rotation*(Vector3)hit.SurfaceNormal,
                Clearance=clearance, Velocity=velocity+Vector3.Cross(spin,point-centre),
                Surface=GroundSurface.Metal, Vehicle=true, Support=Ride.Id.Value, Revision=Ride.Revision };
            return true;
        }
    }

    internal sealed class DeckSurface : IGroundWorld
    {
        readonly Badlands rocks;
        readonly GroundSession session;
        readonly DeckPose[] start,near;
        int count;

        internal DeckSurface(Valley valley,GroundSession physics)
        {
            session=physics;
            rocks=valley.Rocks;
            start=new DeckPose[valley.Rides.Length];
            near=new DeckPose[start.Length];
        }

        internal void Capture(MotorPool[] rides)
        {
            for (int i=0;i<rides.Length;i++) start[i]=new DeckPose(rides[i]);
        }

        internal IGroundWorld For(MotorPool rider)
        {
            count=0;
            foreach (var pose in start)
                if (pose.Ride!=rider && pose.Near(rider.Body.Position,rider.Radius+2))
                    near[count++]=pose;
            return count==0 ? rocks : this;
        }

        public bool Sample(Vector3 top,float range,out GroundHit hit)
        {
            bool found=rocks.Sample(top,range,out hit);
            for (int i=0;i<count;i++)
                if (near[i].Top(top,range,ref hit,found)) found=true;
            return found;
        }

        internal void React(WheelContact patch,Vector3 impulse)
        {
            // Static works have their own support namespace. Only an actual
            // carrier receives the opposite spring and tyre impulse.
            for (int i=0;i<count;i++)
            {
                var carrier=near[i].Ride;
                if (carrier.Id.Value!=patch.Support || carrier.Revision!=patch.Revision) continue;
                session.Push(carrier,-impulse,patch.Point);
                return;
            }
        }

        internal static bool Carried(MotorPool ride, MotorPool by=null)
        {
            foreach (var c in ride.Motion.Contacts)
                if (c.Grounded && c.OnVehicle && (by==null || by.Id.Value==c.Support)) return true;
            return false;
        }
    }
}
