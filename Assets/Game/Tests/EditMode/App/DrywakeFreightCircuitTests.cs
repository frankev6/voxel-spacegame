using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeFreightCircuitTests
    {
        [Test]
        public void Breakwater_DriveParkEjectAndFlyBack_WalkOffWhileRolling()
        {
            using var world = new Valley(DrywakeFittingTests.ReadDesigns());
            var sim = world.Sim;
            var rig = world.Rides[GarageDesigns.Breakwater];
            var run = new FreightCircuit();
            int interactions = 0, parked = 0, powered = 0;
            float carried = 0, walked = 0;
            Vector3 previous = default;
            bool aboard = false;
            uint driven = 0;
            while (!run.Finished && sim.Tick <= FreightCircuit.TickLimit)
            {
                var input = run.Next(world);
                if (run.Finished) break;
                if (input.Recover || input.Recovery != 0 || input.Cut) Assert.Fail(run.Stage);
                if (input.Interact) interactions++;
                world.Step(input);
                if (sim.Driver)
                {
                    if (rig.Body.Position.z > 20 && rig.Body.Velocity.magnitude < .1f) parked++;
                    driven = rig.LastInput;
                }
                if (interactions < 2) continue;
                if (rig.LastInput != driven) Assert.Fail("Driving continued after exit");
                if (sim.Flying) powered++;
                if (sim.Deck != rig) continue;
                var local = rig.Body.Local(sim.Diver.Position);
                if (aboard)
                {
                    carried += (rig.Body.Position - rig.Body.Previous).magnitude;
                    walked += (local - previous).magnitude;
                }
                previous = local;
                aboard = true;
            }
            Assert.That(run.Passed, Is.True, run.Summary);
            Assert.That(interactions, Is.EqualTo(2));
            Assert.That(parked, Is.GreaterThanOrEqualTo(36));
            Assert.That(powered, Is.GreaterThan(20));
            Assert.That(carried, Is.GreaterThan(4));
            Assert.That(walked, Is.GreaterThan(6));
            Assert.That(sim.DiverGrounded && sim.OnFoot && !sim.OnDeck);
            Assert.That(world.Free(sim.Diver.Position));
            TestContext.WriteLine($"{run.Summary} Deck travel {carried:F1}m, walked {walked:F1}m.");
        }
    }
}
