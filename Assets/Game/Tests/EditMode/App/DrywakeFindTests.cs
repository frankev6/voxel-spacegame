using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeFindTests
    {
        [Test]
        public void BearingsUseTheCameraAndIgnoreHeight()
        {
            var d=new Vector3(50,60,0);
            Assert.That(PilotHud.Bearing("Test",d,Vector3.forward),Does.Contain("50 m   Right 90°"));
            Assert.That(PilotHud.Bearing("Test",d,Vector3.back),Does.Contain("Left 90°"));
            Assert.That(PilotHud.Bearing("Test",d,Vector3.left),Does.Contain("Behind"));
            Assert.That(PilotHud.Bearing("Test",d,Vector3.right),Does.Contain("Ahead"));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Find_OpenOnFootThenPaintAndRestoreOnlyTheSelectedVehicle(int id)
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var seam=LostFreight.Seam(id);
            var from=LostFreight.Origin(id)+Vector3.back*3.15f;
            from.y=valley.Dunes.Height(from.x,from.z)+.02f;
            Assert.That(valley.Free(from),Is.True,from.ToString());
            sim.Diver.Position=from;
            valley.Step(default);
            Assert.That(sim.NearbyFind,Is.EqualTo(id));
            Assert.That(sim.Colours,Is.Zero);
            Assert.That(sim.Exposed,Is.False);
            var eye=from+Vector3.up*1.55f;
            var input=new DriveInput {Cut=true,Aim=new Ray(eye,seam-eye)};
            valley.Step(input);
            Assert.That(valley.RecentCut,Is.Positive);
            Assert.That(valley.Rocks.Solid(seam),Is.False,seam.ToString());
            for (int i=0;i<20 && sim.Colours==0;i++) valley.Step(new DriveInput {Throttle=1});
            Assert.That(sim.Colours,Is.EqualTo(1<<id),sim.Diver.Position.ToString());
            valley.Step(default);
            Assert.That(sim.NearbyFind,Is.Zero);
            var ride=valley.Rides[GarageDesigns.Keel];
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),ride,seat),ride,seat));
            input=new DriveInput {Paint=true};
            uint before=ride.Revision;
            valley.Step(input);
            input.Consume();
            valley.Step(input);
            Assert.That(ride.Enamel,Is.EqualTo(id));
            Assert.That(ride.Revision,Is.EqualTo(before));
            Assert.That(valley.Rides[GarageDesigns.Needle].Enamel,Is.Zero);
            valley.Step(new DriveInput {Recovery=3});
            Assert.That(ride.Enamel,Is.EqualTo(id));
            valley.Step(new DriveInput {Paint=true});
            Assert.That(ride.Enamel,Is.Zero);
        }

        [Test]
        public void Quarry_SortingPulseLiftsDiverAndRemovingMastStopsIt()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var at=LostFreight.Beacon+Vector3.right*4;
            at.y=valley.Dunes.Height(at.x,at.z)+.01f;
            sim.Diver.Position=at;
            Assert.That(valley.Rocks.Transmitter);
            for (int i=0;i<48;i++) valley.Step(default);
            Assert.That(sim.Diver.Velocity.y,Is.Positive);
            Assert.That(sim.Diver.Velocity.x,Is.Positive);
            valley.Rocks.Cut(LostFreight.Beacon,1.75f);
            valley.Step(default);
            Assert.That(valley.Rocks.Transmitter,Is.False);
            Assert.That(sim.Wave,Is.Zero);
        }
    }
}
