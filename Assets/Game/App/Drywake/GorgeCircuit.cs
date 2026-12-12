using Game.Core.Components;
using UnityEngine;
using static Game.App.Drywake.CircuitPilot;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §11.3. Stage the same slow approach to the broken bridge
    /// on two machines. Use one local restore after the fall. Needle takes the
    /// rising western road to the rim, Mantle checks the lower escape lane.</summary>
    internal sealed class GorgeCircuit : IDriveCircuit
    {
        static Gate West(float z, float speed, string name) => new(Basin.WestRoad(z), z, speed, name);

        readonly Gate[] climb =
        {
            new(-538, -277, 0, "Floor"),
            new(-549, -284, 7, "Turn"),
            new(-559, -288, 8, "Approach"),
            new(-574, -293, 10, "Toe"),
            West(-312, 14, "Rise"),
            West(-338, 21, "Ledge"),
            West(-366, 22, "Gallery"),
            West(-391, 22, "Underpass"),
            West(-418, 22, "Spur"),
            West(-447, 22, "West cut"),
            West(-474, 22, "Overlook"),
            West(-500, 19, "Shelf"),
            West(-531, 11, "Crest"),
            West(-543, 0, "Rim")
        };
        internal const int TickLimit = 3000;
        readonly int design;
        readonly int centre = RoundToInt(Basin.Gorge(-277));
        int tick, next = 1, driving, lost;
        uint damaged;
        float air, heading, error;
        Vector3 floor;
        public string Stage { get; private set; } = "Bridge";
        public string Summary { get; private set; } = "Gorge incomplete";
        public bool Finished { get; private set; }
        public bool Passed { get; private set; }
        public bool Helmet => false;

        internal GorgeCircuit(int design = GarageDesigns.Needle) { this.design = design; }

        public DriveInput Next(Valley world)
        {
            if (Finished) return default;
            var s = world.Sim;
            var ride = world.Rides[design];
            var body = ride.Body;
            if (++tick == 1)
            {
                ride.Place(new Pose(new Vector3(centre - 24, -2.44f, -277), Quaternion.Euler(0, 90, 0)));
                return default;
            }
            if (tick == 2)
            {
                var seat = ride.Parts.Find(GarageDesigns.Driver);
                s.TryBoard(new SeatRequest(s.Tick, s.Tick, new PersistentId(1), ride, seat), ride, seat);
            }
            if (s.Active != ride || !s.Driver || tick >= TickLimit) return End(ride, false);

            var p = body.Position;
            if (Stage == "Bridge" || Stage == "Fall")
            {
                air = Max(air, ride.Motion.AirTime);
                if (p.y < -3) Stage = "Fall";
                if (p.y < -18 && (ride.Motion.Grounded || body.Velocity.y >= -1))
                {
                    lost = ride.FactoryParts.Count - ride.Parts.Count;
                    damaged = ride.Revision;
                    if (air < .6f || Abs(p.x - centre) > 20 || lost < 1) return End(ride, false);
                    Stage = "Restore";
                    return new DriveInput { Recovery = 3 };
                }
                float throttle = ride.Motion.Speed < 4 && p.x < centre - 4 ? 1 : 0;
                return new DriveInput { Throttle = throttle, Brake = p.y < -3, AirControl = Vector3.right * throttle };
            }
            if (Stage == "Restore")
            {
                floor = p;
                heading = body.Yaw;
                if (ride.Revision == damaged || p.y >= -18) return End(ride, false);
            }
            if (ride.Parts.Count != ride.FactoryParts.Count || (body.Rotation * Vector3.up).y < .65f)
                return End(ride, false);

            if (design == GarageDesigns.Mantle)
            {
                Stage = "Lower lane";
                if (++driving > 90) return End(ride, Vector3.ProjectOnPlane(p - floor, Vector3.up).magnitude > 4 && ride.Motion.Speed > 4);
                return new DriveInput { Throttle = 1, AirControl = Vector3.right };
            }
            if (p.z < -319) error = Max(error, Abs(p.x - Basin.WestRoad(p.z)));
            var input = Navigate(ride, climb, ref next);
            Stage = climb[next].Name;
            // Full lock consumes too much rear traction when starting uphill.
            if (ride.Motion.Speed < 4)
            {
                input.Steer = Clamp(input.Steer, -.65f, .65f);
                input.AirControl.z = -input.Steer;
            }
            if (input.Interact) return End(ride, error < 7 && p.y > 34 && p.z < -538 && ride.Motion.Grounded);
            return input;
        }

        DriveInput End(MotorPool ride, bool success)
        {
            Finished = true;
            Passed = success;
            var b = ride.Body;
            Summary = $"{(success ? "PASS" : "FAIL")} {ride.Name} / {Stage} tick {tick-1}, chassis {b.Position}, " +
                $"{ride.Motion.Speed:F1} m/s at {b.Yaw:F1}°. Fall {air:F2}s, lost {lost}, " +
                $"restored at {floor} facing {heading:F1}°. Max climb offset {error:F2} m.";
            return default;
        }
    }
}
