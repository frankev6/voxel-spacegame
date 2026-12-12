using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 WLD-009. Exercise the actual seat authority on the ten independent yard grids.</summary>
    [Category("Drywake")]
    public sealed class DrywakeFleetTests
    {
        static void Enter(DriveSimulation sim, MotorPool ride, Fitting seat)
        {
            var request = new SeatRequest(sim.Tick, 1, new PersistentId(1), ride, seat);
            Assert.That(sim.TryBoard(request, ride, seat), Is.True, ride.Name);
            Assert.That(sim.Driver, Is.True, ride.Name);
            Assert.That(sim.Active, Is.SameAs(ride));
        }

        [Test]
        public void Seats_EachDriverMovesOneRide_ExitCoastsAndRevisitsTheSameBody()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            sim.Step(default);
            foreach (var ride in valley.Rides)
            {
                var driver = ride.Parts.Find(GarageDesigns.Driver);
                var start = ride.Body.Position;
                Enter(sim, ride, driver);
                for (int i = 0; i < 25; i++) sim.Step(new DriveInput { Throttle = 1 });
                Assert.That(ride.Motion.Speed, Is.GreaterThan(.5f), ride.Name);
                Assert.That((ride.Body.Position - start).magnitude, Is.GreaterThan(.07f), ride.Name);
                float speed = ride.Motion.Speed;
                var lastInput = ride.LastInput;
                Assert.That(sim.Exit(false), Is.True, ride.Name);
                for (int i = 0; i < 4; i++) sim.Step(default);
                Assert.That(ride.LastInput, Is.EqualTo(lastInput));
                Assert.That(ride.Motion.Speed, Is.GreaterThan(speed * .35f), ride.Name);
                Enter(sim, ride, driver);
                Assert.That(sim.Seat, Is.SameAs(driver));
                sim.Step(default);
                Assert.That(sim.Exit(false), Is.True, ride.Name);
                sim.Step(default);
            }
        }

        [Test]
        public void Keel_StraightRun_LandsOnItsWheelsAndClearsTheBore()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            var ride = valley.Rides[GarageDesigns.Keel];
            int parts = ride.Parts.Count;
            sim.Step(default);
            Enter(sim, ride, ride.Parts.Find(GarageDesigns.Driver));
            float flight = 0;
            for (int i = 0; i < 760 && ride.Body.Position.z < 308f; i++)
            {
                sim.Step(new DriveInput { Throttle = 1 });
                flight = Mathf.Max(flight, ride.Motion.AirTime);
            }
            Assert.That(flight, Is.GreaterThan(.35f));
            Assert.That(ride.Parts.Count, Is.EqualTo(parts));
            Assert.That(ride.Motion.Contacts.Count, Is.EqualTo(4));
            Assert.That(ride.Body.Position.z, Is.GreaterThanOrEqualTo(308f));
            Assert.That((ride.Body.Rotation * Vector3.up).y, Is.GreaterThan(.90f));
            Assert.That(sim.Active, Is.SameAs(ride));
        }

        [Test]
        public void Damage_RemovingAWorkingSupport_OnEachRideChangesContactThenAllowsRefit()
        {
            var plans = DrywakeFittingTests.ReadDesigns();
            var road = new DrywakeHandlingTests.Road();
            for (int i = 0; i < plans.Length; ++i)
            {
                using var ride = new MotorPool(i, plans[i]);
                ride.Place(new Pose(Vector3.zero, Quaternion.identity));
                var patches = ride.Motion.Contacts;
                int count = patches.Count;
                var missing = patches.Find(p => p.Powered).Part;
                Assert.That(ride.Change(ride.Revision, missing, null, null), Is.True, ride.Name);
                DrywakeHandlingTests.Advance(ride, road, 2, 1f);
                Assert.That(patches.Count, Is.EqualTo(count - 1), ride.Name);
                Assert.That(patches.Exists(p => p.Part == missing), Is.False);
                if (i == GarageDesigns.Undertow)
                    Assert.That(Mathf.Abs(ride.Body.AngularVelocity.z), Is.GreaterThan(.01f));
                if (i == GarageDesigns.Needle || i == GarageDesigns.Vandal)
                    Assert.That(patches.Exists(p => p.Powered), Is.False);
                var replacement = new Fitting(missing.Type, missing.Min, missing.Size) { Turn = missing.Turn };
                Assert.That(ride.Change(ride.Revision, null, replacement, null), Is.True, ride.Name);
                Assert.That(patches.Count, Is.EqualTo(count));
                Assert.That(replacement.Id, Is.Not.EqualTo(missing.Id));
            }
        }

        [Test]
        public void Kite_TwoBellsKickOnce_AOneSidedKickRollsAndLiftsLess()
        {
            using var whole = DrywakeHandlingTests.Create(GarageDesigns.Kite);
            using var torn = DrywakeHandlingTests.Create(GarageDesigns.Kite);
            var bell = torn.Parts.Find(part => part.Type == GarageDesigns.Bell);
            Assert.That(torn.Change(torn.Revision, bell, null, null), Is.True);
            var road = new DrywakeHandlingTests.Road();
            DrywakeHandlingTests.Advance(whole, road, 1, boost: true);
            DrywakeHandlingTests.Advance(torn, road, 1, boost: true);
            Assert.That(whole.Body.Velocity.y, Is.GreaterThan(8f));
            Assert.That(torn.Body.Velocity.y, Is.InRange(3f, whole.Body.Velocity.y * .75f));
            Assert.That(Mathf.Abs(torn.Body.AngularVelocity.z), Is.GreaterThan(1f));
            DrywakeHandlingTests.Advance(whole, road, 28, boost: true);
            Assert.That(whole.Motion.Jumping, Is.False);
            Assert.That(whole.Motion.Boost, Is.InRange(.01f, .2f));
            Assert.That(whole.Body.Position.y, Is.GreaterThan(1.5f));
        }

        [Test]
        public void Breakwater_LeavingAndLandingOnItsMovingDeck_InheritsMomentumWithoutRemoteInput()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            var ride = valley.Rides[GarageDesigns.Breakwater];
            sim.Step(default);
            Enter(sim, ride, ride.Parts.Find(GarageDesigns.Driver));
            for (int i = 0; i < 95; i++) sim.Step(new DriveInput { Throttle = 1 });
            Assert.That(sim.Exit(false), Is.True);
            uint lastInput = ride.LastInput;
            // Start the landing just above the aft deck in the deck's velocity frame.
            sim.Diver.Position = ride.Body.Transform(new Vector3(.25f, 4.39f, -2.25f));
            sim.Diver.Velocity = ride.VelocityAt(sim.Diver.Position) + Vector3.down * 2f;
            for (int i = 0; i < 12; i++) sim.Step(default);
            Assert.That(sim.Deck, Is.SameAs(ride));
            Vector3 local = ride.Body.Local(sim.Diver.Position);
            for (int i = 0; i < 18; i++) sim.Step(default);
            Assert.That((ride.Body.Local(sim.Diver.Position) - local).magnitude, Is.LessThan(.18f));
            sim.Step(new DriveInput { Jump = true, JumpEdge = true });
            Assert.That(sim.OnDeck, Is.False);
            Assert.That(sim.Diver.Velocity.z, Is.GreaterThan(2f));
            Assert.That(ride.LastInput, Is.EqualTo(lastInput));
        }
    }
}
