using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeBrineCircuitTests
    {
        [Test]
        public void FromDeck_KeelJumpAndSwap_UndertowCrossesBothBanksAndReturns()
        {
            using var world = new Valley(DrywakeFittingTests.ReadDesigns());
            var circuit = new BrineCircuit();
            var s = world.Sim;
            var keel = world.Rides[GarageDesigns.Keel];
            var pads = world.Rides[GarageDesigns.Undertow];
            uint revision = world.Rocks.Revision, car = keel.Revision, hover = pads.Revision;
            Assert.That(s.OnFoot && (s.Diver.Position - Switchyard.Spawn).magnitude < .1f);
            int surfaces = 0, interactions = 0, sleepers = 0;
            float maxSpeed = 0, metres = 0;
            bool viaduct = false, bank = false;
            while (!circuit.Finished && s.Tick <= BrineCircuit.TickLimit)
            {
                var input = circuit.Next(world);
                if (circuit.Finished) break;
                if (input.Recover || input.Recovery != 0 || input.Cut) Assert.Fail(circuit.Stage);
                if (input.Interact) interactions++;
                world.Step(input);
                if (!s.Driver) continue;
                var ride = s.Active;
                var p = ride.Body.Position;
                float step = (p - ride.Body.Previous).magnitude;
                if (step > 1) Assert.Fail($"Discontinuous movement at {s.Tick}, {p}");
                metres += step;
                if (ride == keel && p.z > 23 && p.z < 37 && p.z > ride.Body.Previous.z)
                {
                    maxSpeed = Mathf.Max(maxSpeed, ride.Motion.Speed);
                    sleepers++;
                }
                if (ride == pads && p.x < -160 && Mathf.Abs(p.z - 150) < 2) viaduct = true;
                foreach (var patch in ride.Motion.Contacts)
                {
                    if (!patch.Grounded || patch.Load <= 0) continue;
                    surfaces |= 1 << (int)patch.Surface;
                    if (ride == pads && p.z > 550 && patch.Surface == GroundSurface.Salt) bank = true;
                }
            }
            Assert.That(circuit.Passed, Is.True, circuit.Summary);
            Assert.That(interactions, Is.EqualTo(4));
            Assert.That(s.OnFoot && s.Last == pads);
            Assert.That(sleepers, Is.GreaterThan(130));
            Assert.That(maxSpeed, Is.InRange(3f, 5.5f));
            Assert.That(metres, Is.GreaterThan(1800));
            Assert.That(viaduct && bank);
            foreach (var surface in new[] { GroundSurface.Metal, GroundSurface.Hardpack, GroundSurface.Sand,
                         GroundSurface.Salt, GroundSurface.Brine })
                Assert.That(surfaces & (1 << (int)surface), Is.Not.Zero, surface.ToString());
            Assert.That(world.Rocks.Revision, Is.EqualTo(revision));
            Assert.That(keel.Revision, Is.EqualTo(car));
            Assert.That(pads.Revision, Is.EqualTo(hover));
            Assert.That(keel.Body.Position.x, Is.LessThan(-20));
            TestContext.Out.WriteLine($"{circuit.Summary} Travel {metres:F1} m, sleepers ≤ {maxSpeed:F1} m/s.");
        }
    }
}
