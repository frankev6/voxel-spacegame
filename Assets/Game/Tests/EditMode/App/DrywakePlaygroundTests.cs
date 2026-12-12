using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakePlaygroundTests
    {
        [Test]
        public void DifferentPresentationRatesPreserveInputAndAirborneMomentum()
        {
            var plans=DrywakeFittingTests.ReadDesigns();
            (Vector3,Vector3,Vector3,uint) Run(int rate)
            {
                using var world=new Valley(plans);
                var sim=world.Sim;
                var car=sim.Rides[0];
                sim.Diver.Position=new Vector3(2.3f,.04f,0);
                double carry=0;
                for (int frame=0;frame<rate*3;frame++)
                {
                    carry+=60d/rate;
                    while (carry>=1-1e-8)
                    {
                        carry-=1;
                        var input=new DriveInput { Throttle=sim.Tick<155?1:0,Interact=sim.Tick==0 || sim.Tick==155,
                            Aim=new Ray(sim.Diver.Position+Vector3.up*1.55f,Vector3.left) };
                        world.Step(input);
                        if (sim.Tick==1) Assert.That(sim.Active,Is.SameAs(car));
                        if (sim.Tick==156)
                        {
                            Assert.That(sim.OnFoot);
                            Assert.That(sim.Diver.Velocity.z,Is.GreaterThan(8));
                            Assert.That(sim.Diver.Velocity.y,Is.Positive);
                        }
                    }
                }
                Assert.That(sim.Tick,Is.EqualTo(180));
                Assert.That(car.LastInput,Is.EqualTo(155));
                return (car.Body.Position,car.Body.Velocity,sim.Diver.Position,sim.Tick);
            }
            Assert.AreEqual(Run(30),Run(144));
        }

        [Test]
        public void SeatLossEjectsOnceAndRejectsAStaleSameTickHandoff()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            var ride=sim.Rides[0];
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            sim.Step(default);
            var request=new SeatRequest(sim.Tick,1,new PersistentId(1),ride,seat);
            Assert.IsTrue(sim.TryBoard(request,ride,seat));
            Assert.IsTrue(ride.Change(ride.Revision,seat,null,world));
            world.Step(default);
            Assert.IsTrue(sim.OnFoot && world.Free(sim.Diver.Position));
            Assert.IsFalse(sim.TryBoard(request,ride,seat));
            var other=sim.Rides[1];
            var chair=other.Parts.Find(GarageDesigns.Driver);
            Assert.IsFalse(sim.TryBoard(new SeatRequest(sim.Tick,2,new PersistentId(1),other,chair),other,chair));
            sim.ReturnHome();
            Assert.IsFalse(ride.Parts.Contains(seat));
            Assert.IsTrue(other.Parts.Contains(chair));
        }

        [Test]
        public void PackBurnEndsAndSafeGroundRechargesWithoutResettingTheYard()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            sim.Diver.Position=new Vector3(0,.02f,32);
            for (int i=0;i<10;i++) world.Step(default);
            Assert.That(sim.DiverGrounded);
            for (int i=0;i<203;i++)
            {
                world.Step(new DriveInput { Jump=true,JumpEdge=i==0 });
                if (i==3) Assert.That(!sim.Flying && !sim.DiverGrounded);
                if (i==24) Assert.That(sim.Flying && sim.Fuel<1);
            }
            Assert.IsFalse(sim.Flying);
            Assert.That(sim.Fuel,Is.Zero);
            for (int i=0;i<310;i++) world.Step(default);
            Assert.That(sim.DiverGrounded);
            Assert.That(sim.Fuel,Is.EqualTo(1));
            Assert.That(sim.Diver.Position.z,Is.EqualTo(32).Within(.5f));
        }
    }
}
