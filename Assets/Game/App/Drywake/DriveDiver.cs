using Game.Core.Components;
using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class DriveSimulation
    {
        internal bool DiverGrounded, Flying;
        internal MotorPool Deck { get; private set; }
        internal bool OnStreet { get; private set; }
        internal bool OnDeck => Deck != null || OnStreet;
        internal Vector3 StandingVelocity => supportVelocity;
        internal float Brace, Stride;
        float grace, jumpBuffer, ignition;
        Vector3 supportVelocity;
        uint lastTransfer;

        const float SeatReach = 4.3f, DriverNeighbourhood = 2.25f;
        const float DryPace = 7.5f, StepHeight = .39f;

        static Vector3 Opening(MotorPool ride, Fitting seat) =>
            ride.Body.Transform(GarageDesigns.Seat(seat)) + Vector3.up*.41f;

        bool ClearOpening(MotorPool ride, Fitting seat, Vector3 eye, Vector3 socket, float distance) =>
            !world.Trace(eye,(socket-eye)/distance,distance-.12f,out _,ride) &&
            !ride.BlocksWindow(eye,socket,seat);

        internal bool FindSeat(Ray aim, out MotorPool choice, out Fitting seat)
        {
            choice = null;
            seat = null;
            float best = float.MaxValue;
            Vector3 eye = Diver.Position + Vector3.up*1.56f;
            foreach (var ride in Rides)
            {
                if ((eye-ride.Body.Position).sqrMagnitude > (ride.Radius+5)*(ride.Radius+5)) continue;
                foreach (var part in ride.Parts)
                {
                    if (!GarageDesigns.IsSeat(part.Type)) continue;
                    var socket = Opening(ride,part);
                    Vector3 reach = socket-eye, sight = socket-aim.origin;
                    float d = reach.magnitude;
                    if (d > SeatReach || d < .01f) continue;
                    float facing = Vector3.Dot(aim.direction,sight.normalized);
                    if (facing < (d < 2 ? .24f : .78f)) continue;
                    float error = (1-facing)*14 + d*.4f;
                    if (error >= best || !ClearOpening(ride,part,eye,socket,d)) continue;
                    choice = ride;
                    seat = part;
                    best = error;
                }
            }
            if (choice == null) return false;
            // In solo the only occupied ride is Active. First pick what was
            // aimed at, then look for a reachable driver in that seat group.
            if (choice == Active || GarageDesigns.Driver(seat)) return true;
            var target = GarageDesigns.Seat(seat);
            float nearest = float.MaxValue;
            foreach (var part in choice.Parts)
            {
                if (!GarageDesigns.Driver(part)) continue;
                if ((GarageDesigns.Seat(part)-target).sqrMagnitude > DriverNeighbourhood*DriverNeighbourhood)
                    continue;
                var socket = Opening(choice,part);
                float d = (socket-eye).magnitude;
                if (d < .01f || d > SeatReach || d >= nearest || !ClearOpening(choice,part,eye,socket,d))
                    continue;
                nearest = d;
                seat = part;
            }
            return true;
        }

        internal bool TryBoard(SeatRequest request, MotorPool ride, Fitting seat)
        {
            if (!OnFoot || request.Actor.Value != 1 || lastTransfer == Tick ||
                !request.Valid(Tick,ride,seat)) return false;
            lastTransfer = Tick;
            Active = Last = ride;
            Seat = seat;
            Deck = null;
            OnStreet = false;
            DiverGrounded = Flying = false;
            supportVelocity = Vector3.zero;
            ignition = grace = jumpBuffer = 0;
            ride.Wake();
            return true;
        }

        void Board(Ray aim)
        {
            if (FindSeat(aim,out var ride,out var seat) &&
                TryBoard(new SeatRequest(Tick,Tick,new PersistentId(1),ride,seat),ride,seat))
                Say(ride.Name + (Driver ? "   /   F   Exit" : "   /   Passenger"));
            else Say("Look at a seat within reach");
        }

        // A gap between axles is free now but a rolling tyre can sweep through
        // it as the Diver slows. Project the fitted wheels and upright suit onto
        // the chosen horizontal exit direction, including bank and diagonal yaw.
        static float TyreClearance(MotorPool ride, Vector3 socket, Vector3 axis)
        {
            var local = Quaternion.Inverse(ride.Body.Rotation)*axis;
            float suit = VoxelShape.Cell*(Mathf.Abs(axis.x)+Mathf.Abs(axis.z));
            float distance = 0;
            foreach (var part in ride.Parts)
            {
                if (!GarageDesigns.IsWheel(part.Type)) continue;
                float radius = .5f*VoxelShape.Cell*(Mathf.Abs(local.x)*part.Size.x +
                    Mathf.Abs(local.y)*part.Size.y + Mathf.Abs(local.z)*part.Size.z);
                float centre = Vector3.Dot(ride.Body.Transform(part.Center)-socket,axis);
                distance = Mathf.Max(distance,centre+radius+suit+.04f);
            }
            return distance;
        }

        internal bool Exit(bool forced)
        {
            var ride = Active;
            var body = ride.Body;
            var socket = body.Transform(GarageDesigns.Seat(Seat));
            bool fast = body.Velocity.sqrMagnitude > 36;
            var right = Quaternion.Euler(0,body.Yaw,0)*Vector3.right *
                (Seat.Center.x < 0 ? -1 : 1);
            Vector3 position = default, kick = default;
            bool clear = false;
            for (int pass = 0; pass < 3 && !clear; pass++)
            {
                var axis = pass == 2 ? Vector3.up : pass == 0 ? right : -right;
                float clearance = pass < 2 && body.Velocity.sqrMagnitude > .0225f
                    ? TyreClearance(ride,socket,axis) : 0;
                for (float distance = .65f; distance <= (ride.Design==9 ? 6 : 3.8f); distance+=.25f)
                {
                    var test = socket + distance*axis;
                    if (world.Rocks.Solid(test + Vector3.up*.42f)) break;
                    if (distance < clearance) continue;
                    if (pass < 2 && !fast && world.Floor(test+Vector3.up*.4f,2.2f,out var floor,out _))
                        test.y = Mathf.Min(test.y,floor.Point.y+.04f);
                    if (!world.Free(test)) continue;
                    position = test;
                    if (pass < 2) kick = axis;
                    clear = true;
                    break;
                }
            }
            if (!clear && !forced) { Say("Exit blocked   /   Move into the open"); return false; }
            Active = null;
            Seat = null;
            if (!clear) { ReturnHome(); Say("Seat lost   /   Returned to safety"); return true; }
            Diver.Position = position;
            Diver.Velocity = ride.VelocityAt(socket);
            if (fast) Diver.Velocity += Vector3.up*6.9f + kick*1.45f;
            Diver.Yaw = body.Yaw;
            Diver.Rotation = Quaternion.Euler(0,body.Yaw,0);
            Diver.Save();
            lastTransfer = Tick;
            if (forced) Say("Seat lost");
            return true;
        }

        internal void ReturnHome()
        {
            Vector3 spawn = Switchyard.Spawn;
            for (int i=0; i<40; ++i)
            {
                var probe = i == 0 ? spawn : new Vector3((i%8-4)*4,8,-7-(i/8)*6);
                if (world.Floor(probe+Vector3.up*.3f,18,out var floor,out var on) && on == null &&
                    world.Free(floor.Point+Vector3.up*.03f))
                {
                    spawn = floor.Point+Vector3.up*.03f;
                    break;
                }
            }
            for (int i=0; i<40 && !world.Free(spawn); i++) spawn.y++;
            StandAt(spawn,0);
        }

        void StandAt(Vector3 spawn,float yaw)
        {
            Active=Deck=null;
            OnStreet=Swimming=false;
            Seat=null;
            PackFlow=Vector3.zero;
            Diver.Position = spawn;
            Diver.Yaw = yaw;
            Diver.Rotation = Quaternion.Euler(0,yaw,0);
            Diver.Velocity = supportVelocity = Vector3.zero;
            Diver.Save();
            Flying=false;
            DiverGrounded=world.Floor(spawn+.1f*Vector3.up,.19f,out _,out _);
            Fuel = 1;
            ignition = grace = jumpBuffer = 0;
        }

        void MoveDiver(DriveInput input)
        {
            var body = Diver;
            Vector3 p = body.Position;
            Vector3 v = body.Velocity - supportVelocity;
            if (Deck != null)
            {
                var oldLocal = Quaternion.Inverse(Deck.Body.Before)*(p-Deck.Body.Previous);
                p = Deck.Body.Transform(oldLocal);
                var turn = Deck.Body.Rotation*Quaternion.Inverse(Deck.Body.Before);
                supportVelocity = Deck.VelocityAt(p);
                v = turn*v;
            }
            else if (OnStreet)
            {
                p += world.Rocks.Crossing.Delta;
                supportVelocity = world.Rocks.Crossing.Velocity;
            }
            var facing = Quaternion.Euler(0,input.Yaw,0);
            Vector3 move = facing * Vector3.ClampMagnitude(new Vector3(input.Steer,0,input.Throttle),1);
            float dt = TickDelta;
            var horizontal = Vector3.ProjectOnPlane(v,Vector3.up);
            if (DiverGrounded)
                horizontal = Vector3.MoveTowards(horizontal,move*DryPace,dt*(move.sqrMagnitude>.1f ? 32 : 41));
            else if (move.sqrMagnitude>.01f)
            {
                float along = Vector3.Dot(horizontal,move);
                horizontal += move*Mathf.Clamp((Flying ? 15 : DryPace)-along,0,(Flying?16:9)*dt);
            }
            v = horizontal + Vector3.up*v.y;
            grace = DiverGrounded ? .105f : grace-dt;
            jumpBuffer = input.JumpEdge ? .135f : jumpBuffer-dt;
            bool jump = jumpBuffer > 0 && grace > 0;
            if (jump)
            {
                v.y = 6.65f;
                jumpBuffer = grace = 0;
            }
            ignition = input.Jump ? ignition+dt : 0;
            Flying = ignition > .155f && Fuel>0 && (!DiverGrounded || !jump);
            if (Flying)
            {
                float burn = Mathf.Min(1,Fuel*11);
                v.y += Mathf.Clamp(19.1f+(11-v.y)*3,0,43)*dt*burn;
                Fuel = Mathf.Max(0,Fuel-dt*.34f);
            }
            else if (DiverGrounded && !input.Jump) Fuel = Mathf.Min(1,Fuel+dt*.48f);
            // While supported we already transformed the boots into this tick's
            // deck pose. Integrate only relative motion here, including on jump.
            Vector3 carried=supportVelocity;
            v.y = Mathf.Max(-46,v.y-19.1f*dt);
            bool grounded = false, street = false;
            MotorPool deck = null;
            var stride = Vector3.ProjectOnPlane(v,Vector3.up);
            int steps = Mathf.Max(1,Mathf.CeilToInt(v.magnitude*dt/.2f));
            for (int i=0; i<steps; i++)
            {
                grounded=false;
                var next = p + v*(dt/steps);
                float step = DiverGrounded && !jump ? StepHeight : .12f;
                if (world.Floor(next+Vector3.up*step,step+(DiverGrounded?.38f:.055f),out var hit,out var support)
                    && v.y+carried.y <= hit.Velocity.y+.01f)
                {
                    if (hit.Normal.y >= .66f)
                    {
                        if (!DiverGrounded && v.y < -5)
                        {
                            Brace = Mathf.Clamp01((-v.y-4)*.07f);
                            Record(-v.y,hit.Point,hit.Normal);
                        }
                        next.y = hit.Point.y+.009f;
                        v.y = hit.Velocity.y-carried.y;
                        grounded = true;
                        deck = support;
                        street = hit.Support == LastCrossing.Support;
                    }
                    else v = Vector3.ProjectOnPlane(v,hit.Normal);
                }
                if (!world.Free(next))
                {
                    bool stepped = false;
                    if (DiverGrounded && !jump && !Flying && stride.sqrMagnitude > .1f)
                    {
                        for (float h = .125f; h <= StepHeight; h+=.125f)
                        {
                            var above = next+Vector3.up*h;
                            if (!world.Free(above) || !world.Free(p+Vector3.up*h)) continue;
                            next=above;
                            stepped=true;
                            break;
                        }
                    }
                    if (!stepped) world.Slide(ref next,ref v,p);
                }
                p = next;
            }
            Deck = grounded ? deck : null;
            OnStreet = grounded && street;
            supportVelocity = OnStreet ? world.Rocks.Crossing.Velocity :
                Deck == null ? Vector3.zero : Deck.VelocityAt(p);
            v+=carried;
            if (OnDeck)
            {
                // On touchdown keep world momentum. Boot friction removes slip
                // over the next ticks instead of adding the truck speed twice.
                stride=Vector3.ProjectOnPlane(v-supportVelocity,Vector3.up);
            }
            body.Position = p;
            body.Velocity = v;
            DiverGrounded = grounded;
            if (grounded) Stride += stride.magnitude*dt*3.7f;
            Brace = Mathf.Max(0,Brace-3.2f*dt);
            body.Yaw = Mathf.MoveTowardsAngle(body.Yaw,input.Yaw,dt*540);
            body.Rotation = Quaternion.Euler(0,body.Yaw,0);
            if (p.y < -170) ReturnHome();
        }
    }
}
