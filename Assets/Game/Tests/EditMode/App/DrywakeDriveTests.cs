using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 §9. Fixed ticks against a small analytic road and a removable wall.</summary>
    [Category("Drywake")]
    public sealed class DrywakeDriveTests
    {
        sealed class Road : IDriveWorld
        {
            public float Mass { get; set; } = 1435.48f;
            public float Power { get; set; } = 1f;
            public int Wheels { get; set; } = 4;
            public bool Ramp;
            public bool Wall;

            public float Height(float x, float z)
            {
                if (!Ramp || Mathf.Abs(x) > 5f || z < 20f || z >= 45f) return 0f;
                return (z - 20f) * .39f;
            }

            public bool Contact(Vector3 origin, Quaternion rotation, bool onFoot, out Vector3 normal, out float depth)
            {
                normal = Vector3.back;
                depth = origin.z - 12f;
                return Wall && depth > 0f;
            }
        }

        static void Advance(DriveSimulation sim, int count, DriveInput command)
        {
            for (var i = 0; i < count; i++) sim.Step(command);
        }

        [Test]
        public void Drive_CliffLaunch_ReplaysAndLandsOnSuspension()
        {
            var road = new Road { Ramp = true };
            var sim = new DriveSimulation(road);
            var replay = new DriveSimulation(road);
            var throttle = new DriveInput { Throttle = 1f };
            var maxAir = 0f;
            var maxTravel = 0f;
            for (var i = 0; i < 420; i++)
            {
                sim.Step(throttle);
                maxAir = Mathf.Max(maxAir, sim.AirTime);
                maxTravel = Mathf.Max(maxTravel, Mathf.Abs(sim.WheelTravel[0] - sim.WheelTravel[1]));
            }
            Advance(replay, 420, throttle);
            Assert.That(sim.Car.Position, Is.EqualTo(replay.Car.Position));
            Assert.That(sim.Car.Rotation, Is.EqualTo(replay.Car.Rotation));
            Assert.That(maxAir, Is.GreaterThan(.45f));
            Assert.That(maxTravel, Is.GreaterThan(.1f));
            Assert.That(sim.Grounded, Is.True);
            Assert.That(sim.Car.Position.z, Is.GreaterThan(60f));
        }

        [Test]
        public void Drive_FittingAndControlChanges_AlterAccelerationAndGrip()
        {
            var road = new Road();
            var normal = new DriveSimulation(new Road());
            var lighter = new DriveSimulation(road);
            var boosted = new DriveSimulation(new Road());
            var stripped = new DriveSimulation(new Road { Wheels = 0, Power = 0f });
            road.Mass *= .8f;
            var gas = new DriveInput { Throttle = 1f };
            var boost = new DriveInput { Throttle = 1f, Boost = true };
            Advance(normal, 90, gas);
            Advance(lighter, 90, gas);
            Advance(boosted, 90, boost);
            Advance(stripped, 90, boost);
            Assert.That(lighter.Speed, Is.GreaterThan(normal.Speed));
            Assert.That(boosted.Speed, Is.GreaterThan(lighter.Speed));
            Assert.That(stripped.Speed, Is.Zero);
            Assert.That(stripped.Boosting, Is.False);
            Assert.That(boosted.Boost, Is.LessThan(1f));
            Advance(boosted, 30, new DriveInput { Brake = true, Steer = 1f });
            Assert.That(boosted.Slip, Is.GreaterThan(3f));
            Assert.That(boosted.Car.Yaw, Is.GreaterThan(5f));
        }

        [Test]
        public void Eject_MovingKeel_CarriesVelocityAndPermitsJetAndReboard()
        {
            var sim = new DriveSimulation(new Road());
            Advance(sim, 120, new DriveInput { Throttle = 1f });
            var before = sim.Car.Position.z;
            var speed = sim.Car.Velocity.z;
            sim.Step(new DriveInput { Interact = true, Jump = true });
            Assert.That(sim.OnFoot && sim.Flying, Is.True);
            Assert.That(sim.Diver.Velocity.z, Is.GreaterThan(speed * .9f));
            Assert.That(sim.Diver.Velocity.y, Is.Positive);
            Assert.That(sim.Fuel, Is.LessThan(1f));
            Assert.That(sim.Car.Position.z, Is.GreaterThan(before));
            sim.Step(new DriveInput { Interact = true });
            Assert.That(sim.OnFoot || sim.Flying, Is.False);
        }

        [Test]
        public void Crash_SolidContact_ReportsOutwardImpulseAndStopsPenetration()
        {
            var road = new Road { Wall = true };
            var sim = new DriveSimulation(road);
            var throttle = new DriveInput { Throttle = 1f };
            for (var i = 0; i < 150 && sim.Impact <= 0f; i++) sim.Step(throttle);
            Assert.That(sim.Impact, Is.GreaterThan(8f));
            Assert.That(sim.ImpactNormal, Is.EqualTo(Vector3.back));
            Assert.That(sim.Car.Position.z, Is.LessThanOrEqualTo(12.001f));
            Assert.That(sim.Car.Velocity.z, Is.Negative);
            road.Wall = false;
            Advance(sim, 90, throttle);
            Assert.That(sim.Car.Position.z, Is.GreaterThan(12f));
        }

        [Test]
        public void Salvage_MovingDeck_CarriesDiverAndInstallsPadOnlyAtGarage()
        {
            var sim = new DriveSimulation(new Road());
            sim.Step(new DriveInput { Interact = true });
            sim.Diver.Position = sim.Truck.Position + new Vector3(0f, 7.4f, -5f);
            sim.Diver.Velocity = sim.Truck.Velocity + Vector3.down * 3f;
            Advance(sim, 35, default);
            Assert.That(sim.OnDeck, Is.True);
            Assert.That(sim.Diver.Position.z - sim.Truck.Position.z, Is.EqualTo(-5f).Within(.35f));
            sim.Step(new DriveInput { Interact = true });
            Assert.That(sim.Carrying, Is.True);
            sim.Step(new DriveInput { Jump = true });
            Assert.That(sim.OnDeck, Is.False);
            Assert.That(sim.Diver.Velocity.z, Is.GreaterThan(10f));
            Assert.That(sim.Pads, Is.Zero);
            sim.Diver.Position = new Vector3(0f, 0f, -12f);
            sim.Diver.Velocity = Vector3.zero;
            sim.Step(default);
            Assert.That(sim.Pads, Is.EqualTo(1));
            Assert.That(sim.Carrying, Is.False);
        }
    }
}
