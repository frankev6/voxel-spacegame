using UnityEngine;
using static Game.App.Drywake.CircuitPilot;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §11. Scripted driver in a fresh valley. The gates steer and set a
    /// target speed only. Boarding, dismounts and all movement go through Valley.Step.</summary>
    internal sealed class BrineCircuit : IDriveCircuit
    {
        readonly CircuitPilot pilot = new CircuitPilot();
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
            new(33, 31, 10, "Switchyard"),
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
        bool arch, bore, returnBore, northBank, padReturn, landed;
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
                bool ok = pilot.PackUsed && arch && landed && bore && returnBore && northBank && padReturn &&
                    wetNorth > 32 && wetSouth > 32 && s.OnFoot && park.Velocity.magnitude < 1 &&
                    (park.Position - new Vector3(30, 0, 12)).sqrMagnitude < 9;
                return End(s, ok, "Switchyard");
            }
            var ride = s.Rides[transfers < 2 ? GarageDesigns.Keel : GarageDesigns.Undertow];
            if (ride.Parts.Count != ride.FactoryParts.Count) return End(s, false, "lost part");
            DriveInput input;
            if (transfers % 2 == 0)
            {
                if (!s.OnFoot) return End(s, false, "exit blocked");
                Stage = transfers == 0 ? "Deck" : "Swap";
                input = pilot.Approach(s, ride);
            }
            else
            {
                if (s.Active != ride || !s.Driver) return End(s, false, "driver lost");
                if ((ride.Body.Rotation * Vector3.up).y < .6f) return End(s, false, "rollover");
                Observe(ride);
                int gate = next;
                var line = transfers == 1 ? keel : undertow;
                input = Navigate(ride, line, ref next);
                Stage = line[next].Name;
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

    }
}
