using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeBowlTests
    {
        [Test]
        public void WindwardFace_SlideAcrossSouthBankAndRejoinTheYard()
        {
            using var world = new Valley(DrywakeFittingTests.ReadDesigns());
            var run = new BowlCircuit();
            var car = world.Rides[GarageDesigns.Keel];
            uint before = car.Revision;
            int drift = 0;
            bool crest = false, far = false, returned = false;
            float metres = 0;
            while (!run.Finished && world.Sim.Tick <= 5200)
            {
                var input = run.Next(world);
                if (run.Finished) break;
                if (input.Recover || input.Recovery != 0) Assert.Fail(run.Stage);
                world.Step(input);
                var body = car.Body;
                metres += (body.Position - body.Previous).magnitude;
                var p = body.Position;
                if (p.x > 210 && p.x < 260 && p.y > 18) crest = true;
                if (p.x > 540 && p.z > 90) far = true;
                if (far && p.x < 400 && p.z > 95 && body.Velocity.x < -10) returned = true;
                if (p.x > 470 && p.z < 40 && car.Motion.Grounded &&
                    Mathf.Abs(Vector3.Dot(body.Velocity, body.Rotation * Vector3.right)) > 3) drift++;
            }
            Assert.That(run.Passed, Is.True, run.Summary);
            Assert.That(crest && far && returned);
            Assert.That(drift, Is.GreaterThan(8));
            Assert.That(metres, Is.GreaterThan(1200));
            Assert.That(car.Revision, Is.EqualTo(before));
            TestContext.WriteLine($"{run.Summary} Travel {metres:F1} m, slide {drift} ticks over 3 m/s.");
        }

        [TestCase(GarageDesigns.Needle)]
        [TestCase(GarageDesigns.Mantle)]
        public void StockMachine_ClimbsTheHighRoute_ThenMissesTheBrokenSpan(int design)
        {
            using var world = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = world.Sim;
            var ride = world.Rides[design];
            var body = ride.Body;
            uint version = ride.Revision;

            // Separate staged approaches. Both machines start at rest with
            // the same driver line. No position changes during either run.
            void Stage(Vector3 from)
            {
                ride.Place(new Pose(from, Quaternion.Euler(0, 90, 0)));
                world.Step(default);
                var driver = ride.Parts.Find(GarageDesigns.Driver);
                var request = new SeatRequest(sim.Tick, sim.Tick, new PersistentId(1), ride, driver);
                Assert.That(sim.TryBoard(request, ride, driver));
            }

            // The riverbank has a slight crossfall. No steering correction on
            // the run-up or steps, either at a cruise or with W held throughout.
            foreach (bool full in new[] { false, true })
            {
                Stage(new Vector3(-174, world.Dunes.Height(-174, 260) + .06f, 260));
                float error = 0;
                int climbed = 0;
                while (body.Position.x < 35 && climbed < 1700)
                {
                    float throttle = full || ride.Motion.Speed < 17 ? 1 : 0;
                    world.Step(new DriveInput { Throttle = throttle, AirControl = Vector3.right * throttle });
                    error = Mathf.Max(error, Mathf.Abs(Mathf.DeltaAngle(90, body.Yaw)));
                    climbed++;
                }
                TestContext.WriteLine($"{ride.Name} full throttle {full}, crest {body.Position} in " +
                    $"{climbed / 60f:F2}s. Peak heading error {error:F2} degrees.");
                Assert.That(body.Position.x, Is.GreaterThan(34), body.Position.ToString());
                Assert.That(body.Position.y, Is.GreaterThan(26));
                Assert.That(Mathf.Abs(body.Position.z - 260), Is.LessThan(3));
                Assert.That(error, Is.LessThan(1.5f));
                Assert.That(sim.Active == ride && sim.Driver && ride.Revision == version);
                Assert.That(sim.Exit(false));
            }

            var run = new GorgeCircuit(design);
            int restored = 0;
            bool beneathSpan = false;
            float distance = 0;
            while (!run.Finished)
            {
                var input = run.Next(world);
                if (run.Finished) break;
                if (input.Recovery == 3)
                {
                    restored++;
                    Assert.That(ride.Parts.Count, Is.LessThan(ride.FactoryParts.Count));
                    Assert.That(body.Position.y, Is.LessThan(-18));
                }
                else if (input.Recovery != 0 || input.Recover || input.Cut) Assert.Fail(run.Stage);
                world.Step(input);
                if (restored == 0 || input.Recovery != 0) continue;
                var p = body.Position;
                var step = (p - body.Previous).magnitude;
                if (step > 1) Assert.Fail($"Discontinuous motion at {sim.Tick}, {p}");
                distance += step;
                if (Mathf.Abs(p.z + 380) < 1 && p.y < 0) beneathSpan = true;
            }
            TestContext.WriteLine($"{run.Summary} Drove {distance:F1} m after recovery.");
            Assert.That(run.Passed, Is.True, run.Summary);
            Assert.That(restored, Is.EqualTo(1));
            Assert.That(ride.Parts.Count, Is.EqualTo(ride.FactoryParts.Count));
            Assert.That(sim.Active == ride && sim.Driver);
            if (design == GarageDesigns.Needle)
            {
                Assert.That(beneathSpan && body.Position.y > 34);
                Assert.That(distance, Is.GreaterThan(270));
            }
            else Assert.That(distance, Is.GreaterThan(4));
        }
    }
}
