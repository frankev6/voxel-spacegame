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

            int centre = Mathf.RoundToInt(Basin.Gorge(-277));
            Stage(new Vector3(centre - 24, -2.44f, -277));
            float fall = 0;
            for (int i = 0; i < 550; i++)
            {
                float throttle = ride.Motion.Speed < 4 && body.Position.x < centre - 4 ? 1 : 0;
                world.Step(new DriveInput { Throttle = throttle, Brake = body.Position.y < -3,
                    AirControl = Vector3.right * throttle });
                fall = Mathf.Max(fall, ride.Motion.AirTime);
                if (body.Position.y < -18 && (ride.Motion.Grounded || body.Velocity.y >= -1)) break;
            }
            TestContext.WriteLine($"{ride.Name} fall {fall:F2}s to {body.Position}, aboard {sim.Active == ride}, loss {ride.FactoryParts.Count - ride.Parts.Count}.");
            Assert.That(fall, Is.GreaterThan(.6f));
            Assert.That(body.Position.y, Is.LessThan(-18), body.Position.ToString());
            Assert.That(Mathf.Abs(body.Position.x - centre), Is.LessThan(20));
            Assert.That(sim.Active, Is.SameAs(ride));

            // Restore at the bottom of the gorge using the ordinary recovery
            // command. Leave the yard out of it and drive away under power.
            uint damaged = ride.Revision;
            world.Step(new DriveInput { Recovery = 3 });
            Assert.That(ride.Revision, Is.GreaterThan(damaged), sim.Message);
            Assert.That(ride.Parts.Count, Is.EqualTo(ride.FactoryParts.Count));
            Assert.That(body.Position.y, Is.LessThan(-18));
            Vector3 restored = body.Position;
            for (int i = 0; i < 90; i++)
                world.Step(new DriveInput { Throttle = 1, AirControl = Vector3.right });
            float distance = Vector3.ProjectOnPlane(body.Position - restored, Vector3.up).magnitude;
            TestContext.WriteLine($"Restored at {restored}, drove {distance:F1}m on the gorge floor.");
            Assert.That(distance, Is.GreaterThan(4));
            Assert.That(ride.Motion.Speed, Is.GreaterThan(4));
            Assert.That(sim.Active == ride && sim.Driver);
        }
    }
}
