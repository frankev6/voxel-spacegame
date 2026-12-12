using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeAttitudeTests
    {
        [TestCase(10)]
        [TestCase(30)]
        [TestCase(120)]
        [TestCase(144)]
        public void FixedInputs_ProduceIdenticalMotionThroughMissedFramesAndCatchUp(int fps)
        {
            using var reference = DrywakeHandlingTests.Create(GarageDesigns.Vandal);
            using var actual = DrywakeHandlingTests.Create(GarageDesigns.Vandal);
            var road = new DrywakeHandlingTests.Road();
            Replay(reference, 60);
            Replay(actual, fps);
            Assert.That(actual.Body.Position, Is.EqualTo(reference.Body.Position));
            Assert.That(actual.Body.Rotation, Is.EqualTo(reference.Body.Rotation));
            Assert.That(actual.Body.Velocity, Is.EqualTo(reference.Body.Velocity));
            Assert.That(actual.Motion.Boost, Is.EqualTo(reference.Motion.Boost));

            void Replay(MotorPool ride, int hz)
            {
                double fraction = 0;
                int ticks = 0, edges = 0;
                var input = new DriveInput();
                for (int frame = 0; frame < 4 * hz; frame++)
                {
                    // Changes on half-second boundaries are representable at every rate.
                    int segment = 2 * frame / hz;
                    input.Throttle = segment < 7 ? 1 : 0;
                    input.Steer = segment == 2 ? 1 : segment == 3 ? -1 : 0;
                    input.AirControl = new Vector3(input.Throttle, 0, -input.Steer);
                    input.Boost = segment == 4;
                    input.Brake = segment == 7;
                    input.Interact |= frame == hz;
                    int steps = DrywakePlayer.AccumulateTicks(ref fraction, 1f / hz);
                    for (int i = 0; i < steps; i++)
                    {
                        if (input.Interact) ++edges;
                        ride.Motion.Step(ride.Body, input, road);
                        input.Consume();
                        ++ticks;
                    }
                }
                Assert.That(ticks, Is.EqualTo(240));
                Assert.That(edges, Is.EqualTo(1));
            }
        }

        [TestCase(GarageDesigns.Keel, 1)]
        [TestCase(GarageDesigns.Splinter, -1)]
        [TestCase(GarageDesigns.Vandal, 1)]
        public void SteeringAcrossLip_CannotStartARoll_UntilReleased(int design, int direction)
        {
            using var ride = DrywakeHandlingTests.Create(design);
            var body = ride.Body;
            var road = new DrywakeHandlingTests.Road();
            var held = new DriveInput { Steer = direction, Throttle = 1, AirControl = new Vector3(1, 0, -direction) };
            ride.Motion.Step(body, held, road);
            Assert.That(ride.Motion.Grounded);
            road.Gap = true;
            for (int i = 0; i < 60; ++i) ride.Motion.Step(body, held, road);
            Assert.That((body.Rotation * Vector3.up).y, Is.GreaterThan(.97f));
            ride.Motion.Step(body, default, road);
            for (int i = 0; i < 60; ++i) ride.Motion.Step(body, held, road);
            Assert.That(Quaternion.Angle(Quaternion.identity, body.Rotation), Is.InRange(30, 90));
            DrywakeHandlingTests.Advance(ride, road, 24);
            Assert.That(body.AngularVelocity.magnitude, Is.LessThan(.1f));
        }

        [TestCase(GarageDesigns.Vandal, 1)]
        [TestCase(GarageDesigns.Needle, -1)]
        [TestCase(GarageDesigns.Spar, 1)]
        [TestCase(GarageDesigns.Breakwater, -1)]
        public void RestingOnASide_SettlesWithoutRespawn(int design, int direction)
        {
            using var ride = DrywakeHandlingTests.Create(design);
            var body = ride.Body;
            float width = 0;
            foreach (var part in ride.Parts)
                width = Mathf.Max(width, (direction > 0 ? -part.Min.x : part.Min.x + part.Size.x) * VoxelShape.Cell);
            ride.Place(new Pose(Vector3.up * (width + .05f), Quaternion.Euler(0, 0, direction * 90)));
            var road = new DrywakeHandlingTests.Road();
            uint revision = ride.Revision;
            for (int i = 0; i < 210; ++i)
            {
                var before = body.Rotation;
                ride.Motion.Step(body, default, road);
                Assert.That(Quaternion.Angle(before, body.Rotation), Is.LessThan(12), $"Snap on tick {i}");
            }
            Assert.That(Mathf.Abs((body.Rotation * Vector3.up).y), Is.GreaterThan(.72f), ride.Name);
            Assert.That(ride.Revision, Is.EqualTo(revision));
        }

        [Test]
        public void SideAssist_DoesNotRotateAFallingBikeOrAStationaryEmptyOne()
        {
            using var ride = DrywakeHandlingTests.Create(GarageDesigns.Vandal);
            var road = new DrywakeHandlingTests.Road { Gap = true };
            var side = Quaternion.Euler(0, 0, 90);
            ride.Place(new Pose(Vector3.up * 30, side));
            DrywakeHandlingTests.Advance(ride, road, 75);
            Assert.That(Quaternion.Angle(side, ride.Body.Rotation), Is.LessThan(.1f));

            road.Gap = false;
            ride.Place(new Pose(Vector3.up * .85f, side));
            for (int i = 0; i < 180; ++i)
                ride.Motion.Step(ride.Body, default, road, false);
            Assert.That(Mathf.Abs((ride.Body.Rotation * Vector3.up).y), Is.LessThan(.35f));
        }
    }
}
