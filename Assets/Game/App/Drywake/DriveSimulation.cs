using UnityEngine;
using Game.Core.Components;

namespace Game.App.Drywake
{
    internal struct DriveInput
    {
        public float Throttle, Steer, Yaw, Pitch;
        public Vector3 AirControl;
        public bool Boost, Brake, Dive, Jump, Interact, Recover, JumpEdge, Cut, Paint;
        public int Recovery;
        public Ray Aim;
        public bool Fire, Trigger, Patrol;
        public int CycleMount;
        public void Consume()
        {
            Paint = Interact = Recover = JumpEdge = false;
            Recovery = CycleMount = 0;
            Trigger = Patrol = false;
        }
    }

    internal sealed class DriveBody
    {
        public Vector3 Position, Velocity, AngularVelocity;
        public Quaternion Rotation = Quaternion.identity;
        public float Yaw;
        internal Vector3 Previous;
        internal Quaternion Before = Quaternion.identity;
        internal void Save() { Previous = Position; Before = Rotation; }
        internal Vector3 Transform(Vector3 p) => Position + Rotation*p;
        internal Vector3 Local(Vector3 p) => Quaternion.Inverse(Rotation)*(p-Position);
        internal Vector3 RenderPosition(float alpha) => Vector3.Lerp(Previous,Position,alpha);
        internal Quaternion RenderRotation(float alpha) => Quaternion.Slerp(Before,Rotation,alpha);
    }

    internal readonly struct SeatRequest
    {
        internal readonly uint Tick, Sequence, Seat, Revision;
        internal readonly PersistentId Actor, Grid;
        internal SeatRequest(uint tick, uint sequence, PersistentId actor, MotorPool ride, Fitting seat)
        {
            Tick=tick; Sequence=sequence; Actor=actor; Grid=ride.Id; Seat=seat.Id; Revision=ride.Revision;
        }
        internal bool Valid(uint tick, MotorPool ride, Fitting seat) =>
            Tick == tick && !Actor.IsNone && Grid.Equals(ride.Id) && Revision == ride.Revision &&
            seat != null && Seat == seat.Id && GarageDesigns.IsSeat(seat.Type) && ride.Parts.Contains(seat);
        internal static bool Earlier(SeatRequest a, SeatRequest b) =>
            a.Actor.Value < b.Actor.Value || (a.Actor.Equals(b.Actor) && a.Sequence < b.Sequence);
    }

    internal sealed partial class DriveSimulation
    {
        internal const float TickDelta = Game.Core.SimTime.FixedTimestep;
        readonly Valley world;
        readonly GroundSession session;
        readonly DeckSurface surfaces;
        internal readonly MotorPool[] Rides;
        internal readonly Forge Maw = new Forge();
        internal readonly DriveBody Diver = new DriveBody();
        internal MotorPool Active { get; private set; }
        internal MotorPool Last { get; private set; }
        internal Fitting Seat { get; private set; }
        internal bool OnFoot => Active == null;
        internal bool Driver => !OnFoot && GarageDesigns.Driver(Seat);
        internal float Impact, Fuel = 1f;
        internal Vector3 ImpactPoint, ImpactNormal;
        internal uint Tick { get; private set; }
        internal string Message = "";
        int lifetime;
        uint supportRevision;

        internal DriveSimulation(Valley valley, MotorPool[] rides, GroundSession physics)
        {
            world = valley;
            session = physics;
            surfaces = new DeckSurface(valley,physics);
            Rides = rides;
            foreach (var rig in rides) session.Register(rig);
            ReturnHome();
        }

        internal void Say(string text)
        {
            Message = text;
            lifetime = 135;
        }

        internal void Record(float strength, Vector3 point, Vector3 normal)
        {
            if (strength < 2.8f || strength <= Impact) return;
            Impact = strength;
            ImpactNormal = normal;
            ImpactPoint = point;
        }

        internal void Step(DriveInput input)
        {
            session.Begin(++Tick);
            world.Rocks.Crossing.Step(Tick);
            Impact = 0;
            if (lifetime > 0 && --lifetime == 0) Message = "";
            Diver.Save();
            foreach (var ride in Rides) ride.Body.Save();
            var previous = Active;
            if (input.Recovery != 0 || input.Recover) Recover(input.Recovery);
            else if (input.Interact)
            {
                if (OnFoot) { if(!Maw.Take(this)) Board(input.Aim); }
                else Exit(false);
            }
            surfaces.Capture(Rides);
            bool changed = supportRevision != world.Rocks.Revision;
            supportRevision = world.Rocks.Revision;
            foreach (var ride in Rides)
            {
                if (ride.HitDelay > 0) ride.HitDelay--;
                bool drive = ride == Active && Driver;
                if (drive || changed || ride.Motion.Water.Wet || DeckSurface.Carried(ride)) ride.Wake();
                if (ride.Sleeping) continue;
                var body = ride.Body;
                if (drive) ride.LastInput = Tick;
                var approach=body.Velocity;
                ride.Motion.Step(body, drive && previous == ride ? input : default, surfaces.For(ride), drive, Tick);
                if (!drive || (input.Throttle==0 && !input.Boost))
                    world.Rocks.Crossing.Park(ride,approach);
                if (ride.Motion.Impact > 0)
                    ImpactAt(ride,ride.Motion.Impact,ride.Motion.ImpactPoint,ride.Motion.ImpactNormal,true);
                world.Resolve(ride,session);
                if (!drive && ride.Motion.Grounded && body.Velocity.sqrMagnitude < .0225f &&
                    body.AngularVelocity.sqrMagnitude < .01f)
                {
                    if (++ride.Quiet >= 90) body.Velocity = body.AngularVelocity = Vector3.zero;
                }
                else ride.Wake();
            }
            PairContacts();
            session.Commit(Rides);
            world.Patrol.Step(world,input);
            if (!OnFoot && !Active.Parts.Contains(Seat)) Exit(true);
            PackFlow=Vector3.zero;
            Swimming=OnFoot && Diver.Position.y<(Swimming?-.71f:-1.14f) && Sounding.Inside(Diver.Position);
            if (Swimming) Swim(input);
            else if (OnFoot) MoveDiver(input);
            else
            {
                Diver.Position = Active.Body.Transform(GarageDesigns.Seat(Seat));
                Diver.Velocity = Active.VelocityAt(Diver.Position);
                Fuel = Mathf.Min(1,Fuel+TickDelta*.32f);
            }
            Maw.Step(Diver.Position,Rides);
            Listen();
        }
    }
}
