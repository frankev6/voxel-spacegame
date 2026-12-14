using System.Globalization;
using System.IO;
using System.Text;
using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 §5.1. Record stock responses at 60 Hz. Compare by ride and trial
    /// across builds. Gameplay thresholds live in the handling tests.</summary>
    [Category("Drywake")]
    public sealed class DrywakeHandlingMeasurements
    {
        enum Trial
        {
            Forward, Reverse, Lock, ReverseLock, Quick, ReverseQuick, Slide, Side,
            AirPassive, AirPitch, AirRoll, AirYaw, Road, Bowl, BowlLock
        }

        [Test]
        public void StockRides_FixedControls_RecordHandling()
        {
            var table = new StringBuilder("ride\ttrial\tticks\tdx_m\tdz_m\tpeak_abs_mps\tend_mps\t" +
                "yaw_deg\tabs_yaw_deg\tpeak_yaw_dps\tpeak_slip_deg\tend_slip_deg\tmin_up\tend_up\t" +
                "max_air_s\tpitch_deg\troll_deg\tspin_dps\tend_side_mps\tparts_lost\tdriver_lost\n");
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            valley.Step(default);
            Assert.That(valley.Rides.Length, Is.EqualTo(GarageDesigns.Count));
            foreach (var ride in valley.Rides)
            {
                foreach (Trial trial in System.Enum.GetValues(typeof(Trial)))
                    Measure(valley, ride, trial, table);
                valley.Sim.ReturnHome();
                ride.Restore();
                ride.Place(Switchyard.Pitch(ride.Design));
            }
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "wld"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "handling.tsv"), table.ToString());
        }

        // On the two valley courses use the occupied driver seat, collisions, damage and
        // real surface types. Elsewhere isolate the production suspension on level hardpack.
        static void Stage(Valley valley, MotorPool ride, Trial trial)
        {
            valley.Sim.ReturnHome();
            ride.Restore();
            ride.HitDelay = 0;
            var p = trial == Trial.Road ? new Vector3(0, 0, 36) : new Vector3(456, 0, 64);
            p.y = valley.Dunes.Height(p.x, p.z);
            ride.Place(new Pose(p, Quaternion.identity));
            var seat = ride.Parts.Find(GarageDesigns.Driver);
            uint tick = valley.Sim.Tick;
            var request = new SeatRequest(tick, tick, new PersistentId(1), ride, seat);
            Assert.That(valley.Sim.TryBoard(request, ride, seat), Is.True, ride.Name);
        }

        static int Duration(Trial trial) => trial switch
        {
            Trial.Lock or Trial.ReverseLock or Trial.BowlLock => 150,
            Trial.Quick or Trial.ReverseQuick or Trial.Slide or Trial.Side => 180,
            Trial.AirPassive or Trial.AirPitch or Trial.AirRoll or Trial.AirYaw => 120,
            _ => 360
        };

        static DriveInput Controls(Trial trial, int tick)
        {
            // One second straight then 1.5 s held lock, or a half-second flick and
            // 1.5 s of recovery. Mirror the player's simultaneous steer/roll mapping.
            float throttle = trial switch
            {
                Trial.Reverse or Trial.ReverseLock or Trial.ReverseQuick or Trial.AirPitch => -1,
                Trial.AirPassive or Trial.AirRoll or Trial.AirYaw or Trial.Side or Trial.Slide => 0,
                _ => 1
            };
            float steer = trial switch
            {
                Trial.Lock or Trial.ReverseLock or Trial.BowlLock => tick >= 60 ? 1 : 0,
                Trial.Quick or Trial.ReverseQuick => tick >= 60 && tick < 90 ? 1 : 0,
                Trial.AirRoll => 1,
                _ => 0
            };
            return new DriveInput
            {
                Throttle = throttle, Steer = steer,
                AirControl = new Vector3(throttle, trial == Trial.AirYaw ? 1 : 0, -steer)
            };
        }

        static void Measure(Valley valley, MotorPool ride, Trial trial, StringBuilder table)
        {
            bool course = trial is Trial.Road or Trial.Bowl or Trial.BowlLock;
            bool flight = trial is Trial.AirPassive or Trial.AirPitch or Trial.AirRoll or Trial.AirYaw;
            var road = new DrywakeHandlingTests.Road { Gap = flight };
            var body = ride.Body;
            if (course) Stage(valley, ride, trial);
            else ride.Place(new Pose(Vector3.zero, Quaternion.identity));
            if (flight)
            {
                // A common clear trajectory isolates response to held S, D and E.
                // The passive run instead inherits 1 rad/s of pitch from takeoff.
                body.Velocity = new Vector3(0, 19, 24);
                if (trial == Trial.AirPassive) body.AngularVelocity = Vector3.right;
            }
            if (trial == Trial.Slide) body.Velocity = new Vector3(9, 0, 12);
            if (trial == Trial.Side)
            {
                // Just clear of the floor, lying on the left flank. Use the actual
                // widest surviving fitting so this works for both a bike and truck.
                float width = 0;
                foreach (var part in ride.Parts) width = Mathf.Max(width, -part.Min.x * VoxelShape.Cell);
                ride.Place(new Pose(Vector3.up * (width + .05f), Quaternion.Euler(0, 0, 90)));
            }

            int parts = ride.Parts.Count;
            var start = body.Position;
            float yaw = 0, absYaw = 0, peakYaw = 0, pitch = 0, roll = 0, peakSlip = 0, slip = 0;
            float minUp = (body.Rotation * Vector3.up).y, up = minUp, peakSpeed = 0, air = 0;
            var local = Vector3.zero;
            int ticks = Duration(trial);
            for (int i = 0; i < ticks; i++)
            {
                var input = Controls(trial, i);
                float before = body.Yaw;
                if (course) valley.Step(input);
                else ride.Motion.Step(body, input, road);
                var inverse = Quaternion.Inverse(body.Rotation);
                local = inverse * body.Velocity;
                var degrees = inverse * body.AngularVelocity * (Mathf.Rad2Deg * DriveSimulation.TickDelta);
                pitch += degrees.x;
                roll += degrees.z;
                float turn = Mathf.DeltaAngle(before, body.Yaw);
                yaw += turn;
                absYaw += Mathf.Abs(turn);
                peakYaw = Mathf.Max(peakYaw, Mathf.Abs(turn) / DriveSimulation.TickDelta);
                peakSpeed = Mathf.Max(peakSpeed, Mathf.Abs(local.z));
                slip = local.x * local.x + local.z * local.z < 1 ? 0 :
                    Mathf.Atan2(Mathf.Abs(local.x), Mathf.Abs(local.z)) * Mathf.Rad2Deg;
                peakSlip = Mathf.Max(peakSlip, slip);
                up = (body.Rotation * Vector3.up).y;
                minUp = Mathf.Min(minUp, up);
                air = Mathf.Max(air, ride.Motion.AirTime);
            }

            Vector3 travel = body.Position - start;
            table.Append(ride.Name).Append('\t').Append(trial).Append('\t').Append(ticks);
            foreach (float value in new[] { travel.x, travel.z, peakSpeed, local.z, yaw, absYaw, peakYaw,
                peakSlip, slip, minUp, up, air, pitch, roll, body.AngularVelocity.magnitude * Mathf.Rad2Deg, local.x })
            {
                Assert.That(float.IsNaN(value) || float.IsInfinity(value), Is.False, $"{ride.Name} {trial}");
                table.Append('\t').Append(value.ToString("F3", CultureInfo.InvariantCulture));
            }
            table.Append('\t').Append(parts - ride.Parts.Count).Append('\t')
                .AppendLine(course && valley.Sim.Active != ride ? "1" : "0");
        }
    }
}
