using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §11. Scripted driver in a fresh valley. The gates steer and set a
    /// target speed only. Boarding, dismounts and all movement go through Valley.Step.</summary>
    internal sealed class BrineCircuit : IDriveCircuit
    {
        readonly struct Gate
        {
            internal readonly Vector2 Point;
            internal readonly float Speed;
            internal readonly string Name;
            internal Gate(float x, float z, float speed, string name)
            {
                Point = new Vector2(x, z);
                Speed = speed;
                Name = name;
            }
        }
        readonly Gate[] keel =
        {
            new(0, 0, 0, "Deck"),
            new(0, 20, 3.8f, "Apron"),
            new(0, 41, 3.8f, "Sleepers"),
            new(1, 66, 28, "Arch"),
            new(0, 113, 34, "Shelf"),
            new(0, 194, 37, "Landing"),
            new(0, 313, 38, "Bore"),
            new(-5, 351, 18, "Salt"),
            new(-20, 370, 14, "Turn"),
            new(-39, 366, 12, "Hook"),
            new(-40, 350, 12, "Exit"),
            new(-9, 321, 17, "Return"),
            new(0, 296, 21, "Portal"),
            new(0, 207, 23, "Bore south"),
            new(-25, 175, 16, "West fork"),
            new(-34, 127, 17, "Shoulder"),
            new(0, 87, 13, "Arch approach"),
            new(1, 53, 12, "Arch south"),
            new(-5, 34, 9, "Yard"),
            new(-26, 28, 0, "Park")
        };
        readonly Gate[] undertow =
        {
            new(-35, 22, 0, "Slipway"),
            new(-48, 42, 13, "Slip"),
            new(-78, 44, 18, "Spur"),
            new(-139, 42, 20, "West road"),
            new(-168, 61, 14, "Steps"),
            new(-171, 149, 22, "Viaduct"),
            new(-173, 265, 29, "Foot"),
            new(-148, 352, 28, "Flats"),
            new(-96, 422, 34, "Salt"),
            new(-73, 532, 27, "Brine"),
            new(-53, 561, 16, "North"),
            new(-23, 555, 17, "Spin"),
            new(-5, 523, 24, "Return"),
            new(-6, 318, 28, "Brine south"),
            new(0, 221, 14, "Tunnel"),
            new(8, 196, 12, "Bend"),
            new(44, 196, 13, "East fork"),
            new(56, 101, 24, "Freight"),
            new(49, 53, 17, "Gate"),
            new(33, 31, 10, "Belfry"),
            new(30, 12, 0, "Park")
        };
        internal const int TickLimit = 8400;
        public bool Helmet => Stage == "Bore south";
        public bool Finished { get; private set; }
        public bool Passed { get; private set; }
        public string Stage { get; private set; } = "Deck";
        public string Summary { get; private set; } = "Circuit incomplete";

        // Four normal F interactions, in order. Confirm each transfer on the following tick.
        int transfers, settled, next = 1;
        uint deadline;
        bool packUsed, clearOfTyres, arch, bore, returnBore, northBank, padReturn, landed;
        int wetNorth, wetSouth;
        float longest;

        public DriveInput Next(Valley world)
        {
            var s = world.Sim;
            if (Finished) return default;
            if (s.Tick == 0) deadline = 540;
            if (s.Tick >= TickLimit || s.Tick > deadline)
                return End(s, false, "timeout");
            if (transfers == 4)
            {
                var park = s.Rides[GarageDesigns.Undertow].Body;
                Stage = "Home";
                if (s.OnFoot && ++settled < 60)
                    return new DriveInput { Yaw = park.Yaw - Min(30, settled), Pitch = 7 };
                bool ok = packUsed && arch && landed && bore && returnBore && northBank && padReturn &&
                    wetNorth > 32 && wetSouth > 32 && s.OnFoot && park.Velocity.magnitude < 1 &&
                    (park.Position - new Vector3(30, 0, 12)).sqrMagnitude < 9;
                return End(s, ok, "Belfry");
            }
            var ride = s.Rides[transfers < 2 ? GarageDesigns.Keel : GarageDesigns.Undertow];
            if (ride.Parts.Count != ride.FactoryParts.Count) return End(s, false, "lost part");
            DriveInput input;
            if (transfers % 2 == 0)
            {
                if (!s.OnFoot) return End(s, false, "exit blocked");
                Stage = transfers == 0 ? "Deck" : "Swap";
                input = Approach(s, ride);
            }
            else
            {
                if (s.Active != ride || !s.Driver) return End(s, false, "driver lost");
                if ((ride.Body.Rotation * Vector3.up).y < .6f) return End(s, false, "rollover");
                Observe(ride);
                int gate = next;
                input = Navigate(ride);
                if (gate != next) deadline = s.Tick + 900;
            }
            if (input.Interact)
            {
                transfers++;
                next = 1;
                deadline = s.Tick + 600;
            }
            return input;
        }

        DriveInput End(DriveSimulation s, bool success, string reason)
        {
            Passed = success;
            Finished = true;
            Summary = $"{(success ? "PASS" : "FAIL")} {reason} / {Stage} at tick {s.Tick}, {s.Diver.Position}. " +
                $"Keel air {longest:F2}s. Undertow brine support north {wetNorth}, south {wetSouth} ticks.";
            return default;
        }

        void Observe(MotorPool ride)
        {
            var p = ride.Body.Position;
            bool tunnel = Abs(p.x) < 11 && Abs(p.z - 260) < 2 && p.y < 4;
            if (ride.Design == GarageDesigns.Keel)
            {
                if (Abs(p.x) < 6 && Abs(p.z - 65) < 2) arch = true;
                if (arch && p.z > 126 && p.z < 191) longest = Max(longest, ride.Motion.AirTime);
                if (longest > .6f && p.z < 210 && ride.Motion.Grounded) landed = true;
                if (landed && tunnel && ride.Body.Velocity.z > 10) bore = true;
                if (bore && tunnel && ride.Body.Velocity.z < -10) returnBore = true;
                return;
            }
            if (p.z > 550 && ride.Motion.Grounded) northBank = true;
            if (northBank && tunnel && ride.Body.Velocity.z < -10) padReturn = true;
            if (p.z < 430 || p.z > 539) return;
            foreach (var pad in ride.Motion.Contacts)
            {
                if (!pad.Hover || !pad.Grounded || pad.Load <= 0 || pad.Surface != GroundSurface.Brine) continue;
                if (!northBank && ride.Body.Velocity.z > 5) wetNorth++;
                if (northBank && ride.Body.Velocity.z < -5) wetSouth++;
                break;
            }
        }

        DriveInput Approach(DriveSimulation sim, MotorPool ride)
        {
            var d = sim.Diver;
            var seat = ride.Parts.Find(GarageDesigns.Driver);
            var eye = d.Position + Vector3.up * 1.56f;
            var socket = ride.Body.Transform(GarageDesigns.Seat(seat)) + Vector3.up * .41f;
            var sight = socket - eye;
            var aim = new Ray(eye, sight);
            float yaw = Atan2(sight.x, sight.z) * Rad2Deg;
            // Approach the open right side of both cabs, staying off the wheel guards.
            var target = ride.Body.Transform(transfers == 0 ? new Vector3(2.65f, 0, -.28f) :
                new Vector3(3.2f, 0, .2f));
            if (transfers == 2 && !clearOfTyres)
            {
                // Walk round the front wheel of the car we just parked.
                target = sim.Rides[GarageDesigns.Keel].Body.Transform(new Vector3(3.2f, 0, 4.6f));
                clearOfTyres = Vector3.ProjectOnPlane(target - d.Position, Vector3.up).sqrMagnitude < .4f;
            }
            var delta = Vector3.ProjectOnPlane(target - d.Position, Vector3.up);
            var move = Quaternion.Euler(0, -yaw, 0) * Vector3.ClampMagnitude(delta * 1.6f, 1);
            if (sim.Flying) packUsed = true;
            bool arrest = transfers == 0 && !sim.DiverGrounded && d.Velocity.y < (packUsed ? -3 : -5);
            return new DriveInput
            {
                Aim = aim, Yaw = yaw, Pitch = Clamp(-Asin(sight.normalized.y) * Rad2Deg - 8, -16, 22),
                Throttle = move.z, Steer = move.x, Jump = arrest, Boost = transfers == 0 && d.Position.z < -10.5f,
                Interact = (transfers == 0 || clearOfTyres) && delta.magnitude < 1.4f && sim.DiverGrounded &&
                    sim.FindSeat(aim, out var picked, out var part) && picked == ride && part == seat
            };
        }

        // Anticipate each corner by travel time. Steering and throttle are analogue
        // inputs. The hover pads need more lead to arrest sideways momentum.
        DriveInput Navigate(MotorPool ride)
        {
            bool pad = ride.Design == GarageDesigns.Undertow;
            var line = pad ? undertow : keel;
            var body = ride.Body;
            var p = new Vector2(body.Position.x, body.Position.z);
            float speed = ride.Motion.Speed;
            float distance = (p - line[next].Point).magnitude;
            if (next + 1 < line.Length && distance < Max(3f, speed * (pad ? .92f : .52f)))
            {
                next++;
                distance = (p - line[next].Point).magnitude;
            }
            Stage = line[next].Name;
            bool park = next + 1 == line.Length;
            float goal = line[next].Speed;
            if (park) goal = Min(7, Sqrt(Max(0, distance - 1) * 10));
            else if (line[next-1].Speed > goal) goal = Min(line[next-1].Speed, Sqrt(goal * goal + distance * 11));
            Vector2 aim = line[next].Point - p;
            float bearing = Atan2(aim.x, aim.y) * Rad2Deg;
            float error = DeltaAngle(body.Yaw, bearing) - body.AngularVelocity.y * (pad ? 14 : 8);
            float steer = Clamp(error / (pad ? 18 : 25), -1, 1);
            float throttle = speed > goal + .7f ? -1 : Clamp01((goal - speed) * .5f + .15f);
            if (park && distance < 1.7f && Abs(speed) < .5f) return new DriveInput { Interact = true, Yaw = body.Yaw };
            return new DriveInput { Throttle = throttle, Steer = steer, AirControl = new Vector3(throttle, 0, -steer) };
        }
    }
}
