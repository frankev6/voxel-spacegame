using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 WLD-006. Fixed-tick tests use the same baked parts and mass as a parked rig.</summary>
    [Category("Drywake")]
    public sealed class DrywakeHandlingTests
    {
        internal sealed class Road : IGroundWorld
        {
            internal bool Step, Gap;
            internal GroundSurface Material = GroundSurface.Hardpack;
            public bool Sample(Vector3 origin, float range, out GroundHit hit)
            {
                float y = Step && origin.x < -.6f && origin.z > 1.25f && origin.z < 2.3f ? .2f : 0f;
                hit = new GroundHit { Point = new Vector3(origin.x, y, origin.z), Normal = Vector3.up,
                    Clearance = origin.y - y, Surface = Material };
                return !Gap && hit.Clearance >= 0 && hit.Clearance <= range;
            }
        }

        internal static MotorPool Create(int design)
        {
            var ride = new MotorPool(design, DrywakeFittingTests.ReadDesigns()[design]);
            ride.Place(new Pose(Vector3.zero, Quaternion.identity));
            return ride;
        }

        internal static void Advance(MotorPool ride, Road road, int ticks, float throttle = 0, float steer = 0,
            bool brake = false, bool boost = false)
        {
            var input = new DriveInput { Throttle = throttle, Steer = steer, Brake = brake, Boost = boost };
            for (int i = 0; i < ticks; ++i) ride.Motion.Step(ride.Body, input, road);
        }

        [Test]
        public void Tyre_OneWheelStep_CompressesOnlyTheLeadingLeftSpring()
        {
            using var ride = Create(GarageDesigns.Keel);
            Advance(ride, new Road { Step = true }, 1);
            foreach (var c in ride.Motion.Contacts)
            {
                Assert.That(c.Grounded, Is.True);
                bool raised = c.Mount.Hub.x < 0 && c.Mount.Hub.z > 0;
                Assert.That(c.Travel, Is.EqualTo(raised ? .2f : 0f).Within(.001f));
                if (raised) Assert.That(c.Load, Is.GreaterThan(1f));
            }
        }

        [Test]
        public void Coasting_ReleasedControls_KeepsMomentumWithRollingResistance()
        {
            using var ride = Create(GarageDesigns.Keel);
            var road = new Road();
            Advance(ride, road, 105, 1f);
            float peak = ride.Motion.Speed;
            Advance(ride, road, 60);
            Assert.That(peak, Is.GreaterThan(12f));
            Assert.That(ride.Motion.Speed, Is.InRange(peak * .6f, peak - .1f));
        }

        [Test]
        public void Steering_Needle_LeansIntoCornerAndRecovers()
        {
            using var bike = Create(GarageDesigns.Needle);
            var road = new Road();
            Advance(bike, road, 75, 1);
            Advance(bike, road, 45, 1, .6f);
            Assert.That(bike.Body.Yaw, Is.GreaterThan(3));
            Assert.That((bike.Body.Rotation * Vector3.up).x, Is.GreaterThan(.08f));
            Advance(bike, road, 80);
            Assert.That((bike.Body.Rotation * Vector3.up).y, Is.GreaterThan(.97f));
        }

        [TestCase(GarageDesigns.Keel, 83)]
        [TestCase(GarageDesigns.Spar, 80)]
        [TestCase(GarageDesigns.Kite, 78)]
        [TestCase(GarageDesigns.Splinter, 65)]
        [TestCase(GarageDesigns.Needle, 80)]
        [TestCase(GarageDesigns.Vandal, 72)]
        public void Steering_HeldLockTurnsUnderPowerWithoutSpinningOrTipping(int design, int minimum)
        {
            using var ride = Create(design);
            var road = new Road();
            Advance(ride, road, 60, 1);
            float turn = 0;
            for (int tick = 0; tick < 90; tick++)
            {
                float before = ride.Body.Yaw;
                Advance(ride, road, 1, 1, 1);
                turn += Mathf.DeltaAngle(before, ride.Body.Yaw);
                Assert.That((ride.Body.Rotation * Vector3.up).y, Is.GreaterThan(.78f), ride.Name);
            }
            Assert.That(turn, Is.InRange((float)minimum, 130f), ride.Name);
            Assert.That(ride.Motion.Speed, Is.GreaterThan(10f), ride.Name);
        }

        [TestCase(GarageDesigns.Splinter, false)]
        [TestCase(GarageDesigns.Undertow, false)]
        [TestCase(GarageDesigns.Kite, true)]
        [TestCase(GarageDesigns.Splinter, true)]
        public void Steering_BankedBowlKeepsItsLineUntilCommandedToTurn(int design, bool turn)
        {
            using var ride = Create(design);
            using var sand = new Sand();
            using var road = new Badlands(sand: sand);
            ride.Place(new Pose(new Vector3(456, sand.Height(456, 64), 64), Quaternion.identity));
            float peak = 0;
            for (int tick = 0; tick < (turn ? 150 : 360); tick++)
            {
                float steer = turn && tick >= 60 ? 1 : 0;
                ride.Motion.Step(ride.Body, new DriveInput { Throttle = 1, Steer = steer,
                    AirControl = new Vector3(1, 0, -steer) }, road);
                peak = Mathf.Max(peak, Mathf.Abs(ride.Body.Yaw));
                Assert.That((ride.Body.Rotation * Vector3.up).y, Is.GreaterThan(.72f), ride.Name);
            }
            if (turn) Assert.That(ride.Body.Yaw, Is.InRange(25f, 120f), ride.Name);
            else Assert.That(peak, Is.LessThan(17f), ride.Name);
            Assert.That(ride.Motion.Speed, Is.GreaterThan(7f), ride.Name);
        }

        [TestCase(GarageDesigns.Keel, 1f, 30, false)]
        [TestCase(GarageDesigns.Spar, -1f, 30, false)]
        [TestCase(GarageDesigns.Kite, 1f, 30, false)]
        [TestCase(GarageDesigns.Spar, .7f, 60, true)]
        public void Steering_ReleasingReverseLockRecoversBeforeTheSlide(int design, float steer, int ticks, bool salt)
        {
            using var ride = Create(design);
            var road = new Road { Material = salt ? GroundSurface.Salt : GroundSurface.Hardpack };
            Advance(ride, road, 60, -1);
            Advance(ride, road, ticks, -1, steer);
            Assert.That(ride.Body.Yaw * Mathf.Sign(steer), Is.LessThan(-20f));
            float residual = 0;
            for (int tick = 0; tick < 90; tick++)
            {
                float before = ride.Body.Yaw;
                Advance(ride, road, 1, -1);
                residual += Mathf.Abs(Mathf.DeltaAngle(before, ride.Body.Yaw));
            }
            Assert.That(residual, Is.LessThan(25f), ride.Name);
            Assert.That(ride.Motion.Speed, Is.LessThan(-8f), ride.Name);
        }

        [TestCase(60, 48)]
        [TestCase(90, 90)]
        public void Steering_KeelCarriesMomentumFromReverseThroughTheSlideIntoForwardDrive(int approach, int lockTicks)
        {
            using var ride = Create(GarageDesigns.Keel);
            var road = new Road();
            Advance(ride, road, approach, -1);
            Assert.That(ride.Motion.Speed, Is.LessThan(-8f));
            float arc = 0;
            for (int tick = 0; tick < lockTicks + 90; tick++)
            {
                float before = ride.Body.Yaw;
                Advance(ride, road, 1, tick < lockTicks ? -1 : 1, tick < lockTicks ? 1 : 0);
                arc += Mathf.DeltaAngle(before, ride.Body.Yaw);
                Assert.That(ride.Body.Velocity.magnitude, Is.GreaterThan(4f));
            }
            Assert.That(arc, Is.InRange(-210f, -145f));
            Assert.That(ride.Motion.Speed, Is.GreaterThan(10f));
            Assert.That(ride.Body.Velocity.z, Is.LessThan(-8f));
        }

        [Test]
        public void Tyres_Airborne_DoNotDriveOrSteer()
        {
            using var ride = Create(GarageDesigns.Keel);
            var road = new Road { Gap = true };
            Advance(ride, road, 30, 1f, 1f);
            Assert.That(ride.Motion.Grounded, Is.False);
            Assert.That(ride.Body.Velocity.z, Is.Zero);
            Assert.That(ride.Body.AngularVelocity.sqrMagnitude, Is.Zero);
            Assert.That(ride.Body.Velocity.y, Is.LessThan(-4f));
        }

        [Test]
        public void Braking_HeldReverse_StopsBeforeBackingUp()
        {
            using var ride = Create(GarageDesigns.Keel);
            var road = new Road();
            Advance(ride, road, 90, 1);
            float start = ride.Motion.Speed;
            Advance(ride, road, 15, -1);
            Assert.That(ride.Motion.Speed, Is.InRange(1f, start - 1f));
            Advance(ride, road, 130, -1);
            Assert.That(ride.Motion.Speed, Is.LessThan(-2f));
        }

        [Test]
        public void Landing_BankedArrival_ImpactsOneSideAndSettles()
        {
            using var ride = Create(GarageDesigns.Keel);
            ride.Body.Position = Vector3.up * 1.2f;
            ride.Body.Rotation = Quaternion.Euler(0, 0, 8f);
            var road = new Road();
            int loaded = 0;
            for (int i = 0; i < 60 && loaded == 0; i++)
            {
                Advance(ride, road, 1);
                foreach (var c in ride.Motion.Contacts) if (c.Impact > 2) ++loaded;
            }
            Assert.That(loaded, Is.InRange(1, 2));
            Advance(ride, road, 110);
            Assert.That(ride.Motion.Grounded, Is.True);
            Assert.That(ride.Body.Position.y, Is.EqualTo(0).Within(.06f));
            Assert.That(ride.Body.Velocity.y, Is.EqualTo(0).Within(.1f));
        }

        [Test]
        public void Replay_IdenticalInputs_AgreeWhileEqualHighAndLowLoadsRollDifferently()
        {
            using var a = Create(GarageDesigns.Keel);
            using var b = Create(GarageDesigns.Keel);
            using var high = Create(GarageDesigns.Keel);
            var road = new Road();
            foreach (var ride in new[] { a, b, high })
            {
                ride.Parts.Add(new Fitting(5, new int3(-2, ride == high ? 10 : 1, -2), GarageDesigns.Size(5)));
                ride.Shape.Refit(ride.Parts);
                ride.Motion.Refit(ride.Parts, ride.Shape);
                Advance(ride, road, 90, 1);
                Advance(ride, road, 35, .7f, .55f);
            }
            Assert.That(a.Body.Position.z, Is.GreaterThan(8f));
            Assert.That(a.Body.Position, Is.EqualTo(b.Body.Position));
            Assert.That(a.Body.Rotation, Is.EqualTo(b.Body.Rotation));
            Assert.That(a.Shape.Mass, Is.EqualTo(high.Shape.Mass).Within(.01f));
            float roll = (a.Body.Rotation * Vector3.right).y;
            float raised = (high.Body.Rotation * Vector3.right).y;
            Assert.That(Mathf.Abs(roll - raised), Is.GreaterThan(.0001f));
        }
    }
}
