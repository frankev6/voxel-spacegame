using System.Globalization;
using System.IO;
using System.Text;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 §3.2. One continuous, unboosted lap in a stock occupied Keel.
    /// Stage the car once on the south straight. Count both halves as south.</summary>
    [Category("Drywake")]
    public sealed class DrywakeOuterLapTests
    {
        const float Rim = 790;
        const int Limit = 18000;

        [Test]
        public void OuterRim_FourSides_ReturnToTheStartUnderOrdinaryPower()
        {
            using var world = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = world.Sim;
            var car = world.Rides[GarageDesigns.Keel];
            var body = car.Body;
            var start = new Vector3(0, world.Dunes.Height(0, -Rim) + .04f, -Rim);
            car.Place(new Pose(start, Quaternion.Euler(0, 90, 0)));
            sim.Diver.Position = body.Transform(new Vector3(2.6f, 0, 0));
            var seat = car.Parts.Find(GarageDesigns.Driver);
            var eye = sim.Diver.Position + Vector3.up * 1.56f;
            var target = body.Transform(GarageDesigns.Seat(seat)) + Vector3.up * .41f;
            world.Step(new DriveInput { Aim = new Ray(eye, target - eye), Interact = true });
            Assert.That(sim.Active == car && sim.Driver);
            uint before = car.Revision;

            var table = new StringBuilder("tick\tside\tx\ty\tz\tspeed\tthrottle\tsteer\tup\tair\tmetres\n");
            var names = new[] { "South", "East", "North", "West" };
            var directions = new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down };
            var ticks = new int[4];
            int leg = 0, elapsed = 0;
            float distance = 0, minUp = 1, air = 0, peak = 0, deepest = 0;
            while (elapsed < Limit)
            {
                int side = leg % 4;
                var dir = directions[side];
                var normal = new Vector2(dir.y, -dir.x);
                var p = new Vector2(body.Position.x, body.Position.z);
                float along = Vector2.Dot(p, dir);
                float across = Vector2.Dot(p, normal);
                if (leg == 4 && along >= 0) break;
                float remaining = Rim - along;
                float speed = car.Motion.Speed;

                // Turn in progressively over the last 45 m. Release the brake
                // before the apex and feed in power down the new straight.
                float lead = 7 + Max(0, speed) * .65f;
                float bend = Clamp01((lead + 45 - remaining) / 45);
                var aim = dir * lead + normal * (Rim - across - 21 * bend * bend);
                float bearing = Atan2(aim.x, aim.y) * Rad2Deg;
                float steer = Clamp((DeltaAngle(body.Yaw, bearing) - body.AngularVelocity.y * 8) / 22, -1, 1);
                float targetSpeed = Min(55, Sqrt(16 * 16 + Max(0, remaining - 50) * 19));
                float pedal = speed > targetSpeed + .5f ? -1 : Clamp01((targetSpeed - speed) * .5f + .15f);
                world.Step(new DriveInput { Throttle = pedal, Steer = steer, AirControl = new Vector3(pedal, 0, -steer) });
                ticks[side]++;
                elapsed++;
                float step = (body.Position - body.Previous).magnitude;
                float up = (body.Rotation * Vector3.up).y;
                distance += step;
                minUp = Min(minUp, up);
                air = Max(air, car.Motion.AirTime);
                peak = Max(peak, car.Motion.Speed);
                var pos = body.Position;
                // The chassis can compress over the cap. Its centre must stay above it.
                deepest = Max(deepest, world.Dunes.Height(pos.x, pos.z) - pos.y);
                if (step > 1 || up < .65f || sim.Active != car || !sim.Driver ||
                    Abs(Max(Abs(pos.x), Abs(pos.z)) - Rim) > 18)
                    Assert.Fail($"{names[side]} tick {elapsed} at {pos}, up {up:F2}, step {step:F2} m");
                bool corner = leg < 4 && along > Rim - 15 && across < Rim - 13;
                if (corner || elapsed % 60 == 0)
                    table.AppendFormat(CultureInfo.InvariantCulture,
                        "{0}\t{1}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}\t{6:F2}\t{7:F2}\t{8:F3}\t{9:F2}\t{10:F1}\n",
                        elapsed, names[side], pos.x, pos.y, pos.z, car.Motion.Speed, pedal, steer, up, car.Motion.AirTime, distance);
                if (corner) leg++;
            }
            string directory = Path.Combine(Application.dataPath, "..", "Logs", "wld");
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory, "outer-lap.tsv"), table.ToString());
            TestContext.Out.WriteLine($"Lap {elapsed / 60f:F2}s, {distance:F1}m. Peak {peak:F1} m/s, " +
                $"minimum up {minUp:F3}, longest flight {air:F2}s, maximum origin compression {deepest:F2}m.");
            for (int side = 0; side < 4; side++) TestContext.Out.WriteLine($"{names[side]} {ticks[side] / 60f:F2}s");
            Assert.That(leg, Is.EqualTo(4));
            Assert.That((body.Position - start).magnitude, Is.LessThan(4));
            Assert.That(Abs(DeltaAngle(body.Yaw, 90)), Is.LessThan(6));
            Assert.That(distance, Is.InRange(6100f, 6400f));
            Assert.That(elapsed / 60f, Is.InRange(120f, 240f));
            Assert.That(deepest, Is.LessThan(.35f));
            Assert.That(car.Revision, Is.EqualTo(before));
        }
    }
}
