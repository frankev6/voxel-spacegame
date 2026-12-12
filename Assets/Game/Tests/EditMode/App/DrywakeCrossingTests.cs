using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeCrossingTests
    {
        [Test]
        public void HallPartition_TwoDifferentDriversLinesUseTheSameCutThenRefit()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            var keel=world.Rides[GarageDesigns.Keel];
            var needle=world.Rides[GarageDesigns.Needle];
            // Transfer a piece of the actual slatted shed to the roof.
            sim.Diver.Position=new Vector3(-19.6f,.02f,-16.5f);
            var stock=world.Pick(new Ray(new Vector3(-19.6f,1.4f,-16.5f),Vector3.back),0,0);
            var type=world.Edit(stock,-1);
            Assert.That(type,Is.EqualTo(0));
            sim.Diver.Position=new Vector3(-2.5f,.02f,0);
            var roof=world.Pick(new Ray(new Vector3(.125f,4,.125f),Vector3.down),type.Value,0);
            float mass=keel.Shape.Mass;
            world.Edit(roof,1);
            Assert.That(keel.Shape.Mass,Is.GreaterThan(mass));

            // Cut above the ground, leaving the roadbed intact. The two
            // starts are staged. Neither crossing gets a fresh world.
            var gate=new Vector3(-35,1.55f,43);
            Assert.That(world.Rocks.Solid(gate));
            sim.Diver.Position=new Vector3(-35,.02f,38);
            world.Step(new DriveInput {Cut=true,Aim=new Ray(gate-Vector3.forward*5,Vector3.forward)});
            Assert.That(world.RecentCut,Is.Positive);
            Assert.That(world.Rocks.Solid(gate),Is.False);
            uint revision=world.Rocks.Revision;
            Cross(keel,1);
            var tyre=keel.Parts.Find(p=>GarageDesigns.IsWheel(p.Type));
            Assert.That(keel.Strike(keel.Body.Transform(tyre.Center),tyre.Health+1,world));
            Assert.That(keel.Motion.Contacts.Count,Is.EqualTo(3));
            Cross(needle,-1);
            Assert.That(world.Rocks.Revision,Is.EqualTo(revision));
            Assert.That(keel.At(tyre.Min),Is.Null);
            Assert.That(keel.Parts,Does.Contain(roof.Next));
            var replacement=keel.MissingSocket(tyre.Type,tyre.Center);
            Assert.That(keel.Change(keel.Revision,null,replacement,world));
            Assert.That(keel.Motion.Contacts.Count,Is.EqualTo(4));
            Assert.That(keel.Shape.Mass,Is.EqualTo(mass+2.72f).Within(.05f));

            void Cross(MotorPool ride,int direction)
            {
                ride.Place(new Pose(new Vector3(-35,.08f,43-10*direction),Quaternion.Euler(0,direction>0?0:180,0)));
                var seat=ride.Parts.Find(GarageDesigns.Driver);
                var request=new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),ride,seat);
                Assert.That(sim.TryBoard(request,ride,seat));
                uint before=ride.Revision;
                for (int i=0;i<180 && (ride.Body.Position.z-43)*direction<6;i++)
                    world.Step(new DriveInput {Throttle=1});
                Assert.That((ride.Body.Position.z-43)*direction,Is.GreaterThanOrEqualTo(6),ride.Body.Position.ToString());
                Assert.That(ride.Revision,Is.EqualTo(before));
                for (int i=0;i<90;i++) world.Step(new DriveInput {Brake=true});
                Assert.That(sim.Exit(false));
                world.Step(default);
            }
        }
    }
}
