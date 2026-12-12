using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeAttitudeTests
    {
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
