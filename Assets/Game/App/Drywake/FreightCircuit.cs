using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    internal interface IDriveCircuit
    {
        DriveInput Next(Valley world);
        bool Finished { get; }
        bool Passed { get; }
        bool Helmet { get; }
        string Stage { get; }
        string Summary { get; }
    }

    /// <summary>SPEC-94 §11.5. Start at the Belfry, board from the freight stair,
    /// stop, pull away, leave the cab and fly back onto the unpiloted hauler.</summary>
    internal sealed class FreightCircuit : IDriveCircuit
    {
        enum Leg { Gantry, Cabin, Drive, Brake, Park, Haul, Pack, Deck, WalkOff }
        readonly Vector2[] stairs =
        {
            new(11.4f, -13.8f), new(11.4f, 13.4f), new(30, 13.4f), new(33.5f, 10),
            new(43.6f, 10), new(44.8f, 8.4f), new(48, 8.4f), new(48.75f, 10.1f)
        };
        internal const int TickLimit = 2100;
        Leg leg;
        int gate, stopped, flight, walked, settled;
        float look, tilt = 10, launchSpeed, landSpeed, stepSpeed, landing;
        bool burning, crossed;
        uint lastInput;
        public bool Finished { get; private set; }
        public bool Passed { get; private set; }
        public bool Helmet => false;
        public string Stage => leg == Leg.Gantry ? $"Gantry {gate}" : leg.ToString();
        public string Summary { get; private set; } = "Freight drive incomplete";

        public DriveInput Next(Valley world)
        {
            var s = world.Sim;
            var truck = s.Rides[GarageDesigns.Breakwater];
            var body = truck.Body;
            var speed = truck.Motion.Speed;
            var local = body.Local(s.Diver.Position);
            if (Finished) return default;
            if (s.Tick >= TickLimit || truck.Parts.Count != truck.FactoryParts.Count)
                return End(s, false, "timeout or damage");
            if (leg >= Leg.Drive && leg <= Leg.Haul && (s.Active != truck || !s.Driver))
                return End(s, false, "lost driver");
            if (leg >= Leg.Pack && (!s.OnFoot || truck.LastInput != lastInput))
                return End(s, false, "still controlling cab");

            switch (leg)
            {
                case Leg.Gantry:
                    var p = new Vector2(s.Diver.Position.x, s.Diver.Position.z);
                    var delta = stairs[gate] - p;
                    if (delta.magnitude < .34f)
                    {
                        if (++gate == stairs.Length)
                        {
                            leg = Leg.Cabin;
                            return Walk(Vector3.right, 90, 9);
                        }
                        delta = stairs[gate] - p;
                    }
                    // Look along the catwalk while stepping round the support post.
                    float heading = gate >= 3 ? 81 : Atan2(delta.x, delta.y) * Rad2Deg;
                    return Walk(new Vector3(delta.x, 0, delta.y), heading, gate == 1 ? 15 : 5, gate < 4);
                case Leg.Cabin:
                    var seat = truck.Parts.Find(GarageDesigns.Driver);
                    var eye = s.Diver.Position + Vector3.up * 1.56f;
                    var aim = new Ray(eye, body.Transform(GarageDesigns.Seat(seat)) + Vector3.up * .41f - eye);
                    var target = local.x < -.4f ? new Vector3(.25f, 0, .15f) : new Vector3(.375f, 0, 5.65f);
                    var walk = Walk(body.Rotation * (target - local), local.x < -.4f ? 90 : 0, 8);
                    walk.Aim = aim;
                    walk.Interact = s.Deck == truck && local.z > 5 &&
                        s.FindSeat(aim, out var choice, out var driver) && choice == truck && driver == seat;
                    if (walk.Interact) leg = Leg.Drive;
                    return walk;
                case Leg.Drive:
                    if (body.Position.z < 20) return Pedal(1);
                    leg = Leg.Brake;
                    return Pedal(-1);
                case Leg.Brake:
                    if (speed > .25f) return Pedal(-1);
                    leg = Leg.Park;
                    return default;
                case Leg.Park:
                    if (body.Velocity.magnitude < .1f && ++stopped >= 36) leg = Leg.Haul;
                    return default;
                case Leg.Haul:
                    if (speed < 12) return Pedal(1);
                    launchSpeed = speed;
                    lastInput = truck.LastInput;
                    leg = Leg.Pack;
                    look = body.Yaw - 23;
                    tilt = 11;
                    return new DriveInput { Interact = true, Yaw = look, Pitch = tilt };
                case Leg.Pack:
                    burning |= s.Flying;
                    if (s.Deck == truck)
                    {
                        landing = local.z;
                        landSpeed = speed;
                        leg = Leg.Deck;
                        goto case Leg.Deck;
                    }
                    if (s.DiverGrounded || flight > 170) return End(s, false, "missed deck");
                    // Counter the outward kick, shed forward momentum and then
                    // coast down. The rig brakes under drag during the same arc.
                    flight++;
                    var thrust = flight <= 55 ? body.Rotation * new Vector3(-.4f, 0, -.917f) : Vector3.zero;
                    // Turn back towards the cab during descent, while the eye is
                    // above the rails. Keep the thrust vector relative to the truck.
                    var jet = Walk(thrust, body.Yaw - (flight <= 60 ? 135 : 0), flight <= 85 ? 30 : 15);
                    jet.Jump = flight <= 38;
                    jet.JumpEdge = flight == 1;
                    return jet;
                case Leg.Deck:
                    if (s.Deck != truck) return End(s, false, "lost deck");
                    if (speed > 1) walked++;
                    if (local.z >= -.05f)
                    {
                        crossed = true;
                        leg = Leg.WalkOff;
                        goto case Leg.WalkOff;
                    }
                    return Walk(body.Rotation * (new Vector3(0, 0, .48f) - local), body.Yaw, 11);
                case Leg.WalkOff:
                    if (s.Deck == truck)
                    {
                        stepSpeed = speed;
                        return Walk(body.Rotation * (new Vector3(-6, 0, .3f) - local), body.Yaw + 26, 17);
                    }
                    if (!s.DiverGrounded || ++settled < 60)
                        return Walk(Vector3.zero, body.Yaw + 26, 7);
                    return End(s, burning && crossed && landing < -2 && landSpeed > 4 &&
                        walked >= 30 && stepSpeed > 1 && local.x < -4 && s.Deck == null, "Freight road");
                default:
                    return End(s, false, "unexpected stage");
            }
        }

        static DriveInput Pedal(float value) =>
            new DriveInput { Throttle = value, AirControl = Vector3.right * value };

        DriveInput Walk(Vector3 direction, float heading, float pitch, bool sprint = false)
        {
            look = MoveTowardsAngle(look, heading, 2.25f);
            tilt = MoveTowards(tilt, pitch, .9f);
            direction.y = 0;
            var move = Quaternion.Euler(0, -look, 0) * Vector3.ClampMagnitude(direction, 1);
            return new DriveInput { Throttle = move.z, Steer = move.x, Yaw = look, Pitch = tilt, Boost = sprint };
        }

        DriveInput End(DriveSimulation sim, bool ok, string reason)
        {
            Passed = ok;
            Finished = true;
            Summary = $"{(ok ? "PASS" : "FAIL")} {reason} / {Stage} tick {sim.Tick}, Diver {sim.Diver.Position}. " +
                $"Ejected at {launchSpeed:F2} m/s, landed aft z {landing:F2} at {landSpeed:F2} m/s. " +
                $"Walked {walked} moving ticks, stepped off at {stepSpeed:F2} m/s.";
            return default;
        }
    }
}
