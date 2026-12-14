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
        public void PassengerAim_OnlyPromotesAClearLocalDriverOnTheSameRide()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            var keel = valley.Rides[GarageDesigns.Keel];
            var passenger = keel.Parts.Find(p => GarageDesigns.IsSeat(p.Type) && !GarageDesigns.Driver(p));
            var driver = keel.Parts.Find(GarageDesigns.Driver);

            Ray Check(Vector3 offset, Fitting expected)
            {
                var socket = keel.Body.Transform(GarageDesigns.Seat(passenger)) + Vector3.up*.41f;
                var eye = socket + offset;
                sim.Diver.Position = eye - Vector3.up*1.56f;
                var ray = new Ray(eye, socket-eye);
                Assert.That(sim.FindSeat(ray, out var selected, out var seat), Is.True);
                Assert.That(selected, Is.SameAs(keel));
                Assert.That(seat, Is.SameAs(expected), $"From {eye}");
                return ray;
            }

            // A rear row within reach of the Diver, but too far from the wheel.
            var rear = new Fitting(passenger.Type, passenger.Min + new Unity.Mathematics.int3(0,0,-12), passenger.Size);
            keel.Parts.Add(rear);
            var front = passenger;
            passenger = rear;
            Check(new Vector3(-1.6f,.25f,.2f), rear);
            passenger = front;
            keel.Parts.Remove(rear);
            // The two front seats are neighbours but only one is inside the reach sphere.
            Check(new Vector3(-3.9f,.2f,0), passenger);
            var aim = Check(new Vector3(-1.8f,.25f,-1.4f), driver);
            valley.Step(new DriveInput { Interact = true, Aim = aim });
            Assert.That(sim.Active, Is.SameAs(keel));
            Assert.That(sim.Seat, Is.SameAs(driver));
            Assert.That(sim.Driver, Is.True);
        }

        [Test]
        public void DryPace_ShiftHasNoEffectAndOrdinaryStairsStillWork()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            sim.Diver.Position = new Vector3(-2.5f,5.01f,-12);
            for (int i = 0; i < 72; i++)
            {
                valley.Step(new DriveInput { Throttle = -1, Boost = i >= 30 && i < 45 });
                if (i >= 22 && i < 50)
                    Assert.That(sim.Diver.Velocity.z, Is.EqualTo(-7.5f).Within(.01f), $"Tick {i}");
            }
            Assert.That(sim.Diver.Position.y, Is.GreaterThan(5.45f));
            Assert.That(sim.Flying, Is.False);
        }

        [Test]
        public void HeldPackBeforeIgnition_DoesNotPullBootsUpTheRaisedBay()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            // Approach the side of Vandal's first 75 cm riser at speed.
            sim.Diver.Position = new Vector3(14.45f,.01f,-31);
            sim.Diver.Velocity = Vector3.right*7.5f;
            sim.DiverGrounded = true;
            for (int i=0; i<7; i++) valley.Step(new DriveInput { Steer=1, Jump=true });
            Assert.That(sim.Flying, Is.False);
            Assert.That(sim.Diver.Position.y, Is.LessThan(.15f));
            Assert.That(sim.Diver.Position.x, Is.LessThan(15));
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
        public void Approach_EveryPitchHasAClearWalkUpAndCanBoardWithInteract()
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = valley.Sim;
            foreach (var ride in valley.Rides)
            {
                sim.ReturnHome();
                var driver = ride.Parts.Find(GarageDesigns.Driver);
                var socket = GarageDesigns.Seat(driver);
                bool truck = ride.Design == GarageDesigns.Breakwater;
                // Start on the driver's aisle at each home pitch. The hauler's
                // aisle runs along the open deck from aft of the cab.
                var aisle = truck ? Vector3.back : Vector3.right;
                var approach = socket + aisle * 3.1f;
                approach.y = (truck ? 4.25f : 0f) + .65f;
                var top = ride.Body.Transform(approach);
                Assert.That(valley.Floor(top, 1.25f, out var floor, out var deck), Is.True, ride.Name);
                Assert.That(deck, Is.SameAs(truck ? ride : null), ride.Name);
                sim.Diver.Position = floor.Point + Vector3.up * .02f;
                Assert.That(valley.Free(sim.Diver.Position), Is.True, ride.Name);
                Vector3 start = sim.Diver.Position;
                float yaw = ride.Body.Yaw + (truck ? 0 : -90);
                for (int i = 0; i < 10; ++i)
                    valley.Step(new DriveInput { Throttle = 1, Yaw = yaw });
                Assert.That(sim.DiverGrounded, Is.True, ride.Name);
                Assert.That(Vector3.Dot(start - sim.Diver.Position, ride.Body.Rotation * aisle),
                    Is.GreaterThan(.25f), ride.Name);
                Vector3 eye = sim.Diver.Position + Vector3.up * 1.56f;
                var aim = new Ray(eye, ride.Body.Transform(socket) + Vector3.up * .41f - eye);
                Assert.That(sim.FindSeat(aim, out var chosen, out var seat), Is.True, ride.Name);
                Assert.That(chosen, Is.SameAs(ride), ride.Name);
                Assert.That(seat, Is.SameAs(driver), ride.Name);
                valley.Step(new DriveInput { Interact = true, Aim = aim, Yaw = yaw });
                Assert.That(sim.Active, Is.SameAs(ride), ride.Name);
                Assert.That(sim.Driver, Is.True, ride.Name);
                valley.Step(new DriveInput { Interact = true });
                Assert.That(sim.OnFoot, Is.True, ride.Name);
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
        public void Kite_TwoJumpJetsKickOnce_AOneSidedKickRollsAndLiftsLess()
        {
            using var whole = DrywakeHandlingTests.Create(GarageDesigns.Kite);
            using var torn = DrywakeHandlingTests.Create(GarageDesigns.Kite);
            var jumpJet = torn.Parts.Find(part => part.Type == GarageDesigns.JumpJet);
            Assert.That(torn.Change(torn.Revision, jumpJet, null, null), Is.True);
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
