using UnityEngine;
using static Game.App.Drywake.CircuitPilot;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §11. A second continuous drive from the Switchyard. Leave the arch
    /// road, take the windward face and use the handbrake on the south bank.</summary>
    internal sealed class BowlCircuit : IDriveCircuit
    {
        readonly CircuitPilot pilot = new CircuitPilot();
        readonly Gate[] line =
        {
            new(0, 0, 0, "Deck"),
            new(0, 25, 13, "Apron"),
            new(2, 43, 10, "Turn"),
            new(28, 49, 14, "Gate"),
            new(71, 55, 23, "Freight"),
            new(125, 89, 24, "Meander"),
            new(173, 99, 28, "Approach"),
            new(237, 85, 25, "Crest"),
            new(300, 90, 19, "Trough"),
            new(390, 92, 29, "Saddle"),
            new(450, 66, 25, "Dip"),
            new(486, 26, 21, "South"),
            new(536, 39, 23, "Drift"),
            new(560, 92, 23, "East"),
            new(535, 151, 22, "North"),
            new(477, 169, 24, "Runout"),
            new(430, 137, 18, "Exit"),
            new(378, 102, 21, "West saddle"),
            new(287, 107, 25, "Dunes"),
            new(222, 111, 23, "Drop"),
            new(147, 133, 20, "Return"),
            new(72, 108, 24, "Home straight"),
            new(54, 58, 14, "Yard"),
            new(33, 31, 10, "Switchyard"),
            new(30, 12, 0, "Park")
        };
        int next = 1, settled;
        bool boarded, exited, caught;
        float lateral, peak;
        public bool Helmet => false;
        public bool Finished { get; private set; }
        public bool Passed { get; private set; }
        public string Stage { get; private set; } = "Deck";
        public string Summary { get; private set; } = "Wind bowl incomplete";

        public DriveInput Next(Valley world)
        {
            if (Finished) return default;
            var s = world.Sim;
            var ride = s.Rides[GarageDesigns.Keel];
            var body = ride.Body;
            if (s.Tick >= 5200 || ride.Parts.Count != ride.FactoryParts.Count)
                return End(s, false);
            if (!boarded)
            {
                var foot = pilot.Approach(s, ride);
                boarded = foot.Interact;
                return foot;
            }
            if (exited)
            {
                if (!s.OnFoot) return End(s, false);
                if (++settled < 60) return new DriveInput { Yaw = body.Yaw - Min(30, settled), Pitch = 7 };
                return End(s, caught && (body.Position - new Vector3(30, 0, 12)).magnitude < 3);
            }
            if (s.Active != ride || !s.Driver || (body.Rotation * Vector3.up).y < .55f)
                return End(s, false);
            var input = Navigate(ride, line, ref next);
            Stage = line[next].Name;
            input.Brake = Stage == "Drift" && body.Position.x < 491;
            float side = Abs(Vector3.Dot(body.Velocity, body.Rotation * Vector3.right));
            if (Stage == "Drift" && ride.Motion.Grounded) lateral = Max(lateral, side);
            if (Stage == "East" && lateral > 3 && side < 1 && ride.Motion.Speed > 15) caught = true;
            peak = Max(peak, ride.Motion.Speed);
            exited = input.Interact;
            return input;
        }

        DriveInput End(DriveSimulation sim, bool success)
        {
            Finished = true;
            Passed = success;
            Summary = $"{(success ? "PASS" : "FAIL")} Wind bowl / {Stage} tick {sim.Tick}, {sim.Diver.Position}. " +
                $"Peak {peak:F1} m/s, lateral {lateral:F1} m/s, recovered {caught}.";
            return default;
        }
    }
}
