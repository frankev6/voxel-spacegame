using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeParkingTests
    {
        sealed class Incline : IGroundWorld
        {
            readonly float grade;
            readonly Vector3 normal;
            internal bool Carrier;

            internal Incline(MotorPool ride, float degrees)
            {
                grade = Mathf.Tan(degrees * Mathf.Deg2Rad);
                normal = new Vector3(0, 1, -grade).normalized;
                ride.Place(new Pose(Vector3.zero, Quaternion.Euler(-degrees, 0, 0)));
                ride.Motion.Step(ride.Body, default, this);
                Assert.That(ride.Motion.Grounded, Is.True, ride.Name);
            }

            public bool Sample(Vector3 origin, float range, out GroundHit hit)
            {
                float y = origin.z * grade;
                hit = new GroundHit { Point = new Vector3(origin.x, y, origin.z), Normal = normal,
                    Clearance = origin.y - y, Surface = GroundSurface.Hardpack, Vehicle = Carrier };
                return hit.Clearance >= 0 && hit.Clearance <= range;
            }
        }

        [Test]
        public void AllStockRides_HoldOnAStaticGradeUntilBoarded()
        {
            var plans = DrywakeFittingTests.ReadDesigns();
            for (int i = 0; i < plans.Length; i++)
            {
                using var ride = new MotorPool(i, plans[i]);
                var road = new Incline(ride, 15);
                var body = ride.Body;
                var at = body.Position;
                var facing = body.Rotation;
                for (int n = 0; n < 120; n++) ride.Motion.Step(body, default, road, false);
                Assert.That(body.Position, Is.EqualTo(at), ride.Name);
                Assert.That(body.Rotation, Is.EqualTo(facing), ride.Name);
                Assert.That(body.Velocity, Is.EqualTo(Vector3.zero), ride.Name);
                ride.Motion.Step(body, default, road);
                Assert.That(body.Velocity.z, Is.Negative, ride.Name);
            }
        }

        [TestCase(49.9f, true)]
        [TestCase(50f, false)]
        [TestCase(51f, false)]
        public void FiftyDegreesIsNotParkable(float degrees, bool held)
        {
            using var ride = DrywakeHandlingTests.Create(GarageDesigns.Keel);
            var road = new Incline(ride, degrees);
            var at = ride.Body.Position;
            for (int n = 0; n < 30; n++) ride.Motion.Step(ride.Body, default, road, false);
            if (held) Assert.That(ride.Body.Position, Is.EqualTo(at));
            else Assert.That(ride.Body.Position.z, Is.LessThan(at.z - .1f));
        }

        [Test]
        public void RollingExit_CoastsThroughTheStopAndRollsBack()
        {
            using var ride = DrywakeHandlingTests.Create(GarageDesigns.Keel);
            var road = new Incline(ride, 15);
            var body = ride.Body;
            body.Velocity = body.Rotation * Vector3.forward * 5;
            ride.Motion.Step(body, default, road, false);
            Assert.That(body.Velocity.z, Is.GreaterThan(4));
            for (int n = 0; n < 120; n++) ride.Motion.Step(body, default, road, false);
            Assert.That(body.Velocity.z, Is.LessThan(-.5f));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CarrierOrImpact_ReleasesAnExistingHold(bool carrier)
        {
            using var ride = DrywakeHandlingTests.Create(GarageDesigns.Keel);
            var road = new Incline(ride, 15);
            ride.Motion.Step(ride.Body, default, road, false);
            Assert.That(ride.Body.Velocity, Is.EqualTo(Vector3.zero));
            if (carrier) road.Carrier = true;
            else ride.Body.Velocity = Vector3.back * .2f;
            ride.Motion.Step(ride.Body, default, road, false);
            Assert.That(ride.Body.Velocity.z, Is.Negative);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ExitOnWestStairs_HoldsUntilReboardOrExcavation(bool excavate)
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            var ride = sim.Rides[GarageDesigns.Keel];
            valley.Step(default);
            var rise = Mathf.Atan(.25f) * Mathf.Rad2Deg;
            ride.Place(new Pose(new Vector3(-117, 9.375f, 260), Quaternion.Euler(-rise, 90, 0)));
            var seat = ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick, 1, new PersistentId(1), ride, seat), ride, seat));
            valley.Step(default);
            var parked = ride.Body.Position;
            valley.Step(new DriveInput { Interact = true });
            Assert.That(sim.OnFoot);
            for (int i = 0; i < 100; i++) valley.Step(default);
            Assert.That(ride.Sleeping);
            Assert.That(ride.Body.Position, Is.EqualTo(parked));
            if (!excavate)
            {
                Assert.That(sim.TryBoard(new SeatRequest(sim.Tick, 2, new PersistentId(1), ride, seat), ride, seat));
                valley.Step(default);
                Assert.That(ride.Body.Velocity.x, Is.Negative);
                return;
            }
            Assert.That(valley.Rocks.Cut(parked, 3.75f), Is.Positive);
            for (int i = 0; i < 12; i++) valley.Step(default);
            Assert.That(ride.Motion.Grounded, Is.False);
            Assert.That(ride.Body.Velocity.y, Is.LessThan(-2));
        }
    }
}
