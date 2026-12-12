using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>Analogue inputs shared by the production-yard driving proofs.</summary>
    internal sealed class CircuitPilot
    {
        internal bool PackUsed { get; private set; }
        bool clearOfTyres;

        internal readonly struct Gate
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

        internal DriveInput Approach(DriveSimulation sim, MotorPool ride)
        {
            var d = sim.Diver;
            var seat = ride.Parts.Find(GarageDesigns.Driver);
            var eye = d.Position + Vector3.up * 1.56f;
            var socket = ride.Body.Transform(GarageDesigns.Seat(seat)) + Vector3.up * .41f;
            var sight = socket - eye;
            var aim = new Ray(eye, sight);
            float yaw = Atan2(sight.x, sight.z) * Rad2Deg;
            // Approach the open right side of both cabs, staying off the wheel guards.
            var target = ride.Body.Transform(ride.Design == GarageDesigns.Keel ? new Vector3(2.65f, 0, -.28f) :
                new Vector3(3.2f, 0, .2f));
            if (ride.Design == GarageDesigns.Undertow && !clearOfTyres)
            {
                // Walk round the front wheel of the car we just parked.
                target = sim.Rides[GarageDesigns.Keel].Body.Transform(new Vector3(3.2f, 0, 4.6f));
                clearOfTyres = Vector3.ProjectOnPlane(target - d.Position, Vector3.up).sqrMagnitude < .4f;
            }
            var delta = Vector3.ProjectOnPlane(target - d.Position, Vector3.up);
            var move = Quaternion.Euler(0, -yaw, 0) * Vector3.ClampMagnitude(delta * 1.6f, 1);
            if (sim.Flying) PackUsed = true;
            bool arrest = ride.Design == GarageDesigns.Keel && !sim.DiverGrounded && d.Velocity.y < (PackUsed ? -3 : -5);
            return new DriveInput
            {
                Aim = aim, Yaw = yaw, Pitch = Clamp(-Asin(sight.normalized.y) * Rad2Deg - 8, -16, 22),
                Throttle = move.z, Steer = move.x, Jump = arrest, Boost = ride.Design == GarageDesigns.Keel && d.Position.z < -10.5f,
                Interact = (ride.Design == GarageDesigns.Keel || clearOfTyres) && delta.magnitude < 1.4f && sim.DiverGrounded &&
                    sim.FindSeat(aim, out var picked, out var part) && picked == ride && part == seat
            };
        }

        // Anticipate each corner by travel time. Steering and throttle are analogue
        // inputs. The hover pads need more lead to arrest sideways momentum.
        internal static DriveInput Navigate(MotorPool ride, Gate[] line, ref int next)
        {
            bool pad = ride.Design == GarageDesigns.Undertow;
            var body = ride.Body;
            var p = new Vector2(body.Position.x, body.Position.z);
            float speed = ride.Motion.Speed;
            float distance = (p - line[next].Point).magnitude;
            if (next + 1 < line.Length && distance < Max(3f, speed * (pad ? .92f : .52f)))
            {
                next++;
                distance = (p - line[next].Point).magnitude;
            }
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
