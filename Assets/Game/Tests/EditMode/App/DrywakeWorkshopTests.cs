using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeWorkshopTests
    {
        [Test]
        public void ExtendedAxles_DoNotOverwriteAnotherRidesTrackOrWake()
        {
            var traces=new ContactHistory<int>();
            traces.At(GarageDesigns.Spar,0)=3;
            traces.At(GarageDesigns.Keel,16)=4;
            traces.At(GarageDesigns.Breakwater,30)=9;
            Assert.That(traces.At(GarageDesigns.Spar,0),Is.EqualTo(3));
            Assert.That(traces.At(GarageDesigns.Keel,16),Is.EqualTo(4));
            Assert.That(traces.At(GarageDesigns.Breakwater,30),Is.EqualTo(9));
        }

        [Test]
        public void KeelWindow_RejectsSolidArmourButAcceptsOpenTrestle()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var keel=valley.Rides[GarageDesigns.Keel];
            var eye=new Vector3(2.6f,1.625f,.125f);
            valley.Sim.Diver.Position=eye-Vector3.up*1.56f;
            var ray=new Ray(eye,Vector3.left);
            var solid=valley.Pick(ray,0,0);
            Assert.That(solid.Ride,Is.SameAs(keel));
            Assert.That(solid.Issue,Is.EqualTo("Seat blocked"));
            solid.Issue="";
            valley.Edit(solid,1);
            Assert.That(keel.Revision,Is.EqualTo(solid.Revision));

            var frame=valley.Pick(ray,9,0);
            Assert.That(frame.Issue,Is.Empty);
            valley.Edit(frame,1);
            Assert.That(keel.Parts,Does.Contain(frame.Next));
            Assert.That(valley.Sim.FindSeat(ray,out var selected,out var seat));
            Assert.That(selected,Is.SameAs(keel));
            Assert.That(GarageDesigns.Driver(seat));
        }

        [TestCase(0)]
        [TestCase(9)]
        public void Saddle_ReservesTheRidersVolumeEvenForAnOpenFrame(int type)
        {
            using var bike=DrywakeHandlingTests.Create(GarageDesigns.Needle);
            var part=new Fitting(type,new int3(0,5,0),new int3(1));
            Assert.That(bike.Check(part),Is.EqualTo("Seat blocked"));
            Assert.That(bike.Change(bike.Revision,null,part,null),Is.False);
        }

        [TestCase(0)]
        [TestCase(9)]
        public void RemovedSaddle_CannotReturnThroughANewRail(int type)
        {
            using var bike=DrywakeHandlingTests.Create(GarageDesigns.Needle);
            var seat=bike.Parts.Find(GarageDesigns.Driver);
            Assert.That(bike.Change(bike.Revision,seat,null,null));
            var rail=new Fitting(type,new int3(0,5,0),new int3(1));
            Assert.That(bike.Change(bike.Revision,null,rail,null),Is.True,bike.Check(rail));
            Assert.That(bike.Check(seat),Is.EqualTo("Seat blocked"));
            Assert.That(bike.Change(bike.Revision,rail,null,null));
            Assert.That(bike.Change(bike.Revision,null,seat,null),Is.True,bike.Check(seat));
        }

        [Test]
        public void FrontWheel_RepairLossAndSocketRefitChangeTheTurningLine()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var car=world.Rides[GarageDesigns.Keel];
            var wheel=car.Parts.Find(q=>q.Type==GarageDesigns.Wheel && q.Center.x>0 && q.Center.z>0);
            var hub=car.Body.Transform(wheel.Center);
            var eye=hub+Vector3.right*2.5f;
            world.Sim.Diver.Position=new Vector3(eye.x,.02f,eye.z);
            var ray=new Ray(eye,Vector3.left);
            float mass=car.Shape.Mass;
            Assert.That(car.Strike(hub,20,world),Is.False);
            var repair=world.Pick(ray,GarageDesigns.Wheel,0);
            Assert.That(repair.Prior,Is.SameAs(wheel));
            Assert.That(wheel.Health,Is.LessThan(wheel.Strength));
            world.Edit(repair,2);
            Assert.That(wheel.Health,Is.EqualTo(wheel.Strength));
            Assert.That(car.Strike(hub,wheel.Health+1,world));
            var place=world.Pick(ray,GarageDesigns.Wheel,0);
            Assert.That(place.Ride,Is.SameAs(car));
            Assert.That(place.Issue,Is.Empty);
            Assert.That(place.Next.Min,Is.EqualTo(wheel.Min));

            var start=new Pose(car.Body.Position,car.Body.Rotation);
            Vector3 damaged=Corner();
            car.Place(start);
            world.Edit(place,1);
            Assert.That(car.Shape.Mass,Is.EqualTo(mass).Within(.02f));
            Assert.That(car.At(wheel.Min),Is.SameAs(place.Next));
            Vector3 repaired=Corner();
            Assert.That(Vector3.Distance(damaged,repaired),Is.GreaterThan(.35f));
            TestContext.WriteLine($"Same right turn on three wheels {damaged}, after socket refit {repaired}.");

            Vector3 Corner()
            {
                var road=new DrywakeHandlingTests.Road();
                DrywakeHandlingTests.Advance(car,road,60,1);
                DrywakeHandlingTests.Advance(car,road,90,1,1);
                return car.Body.Position;
            }
        }

        [Test]
        public void Plate_CornerOccupiedAfterPreviewBlocksTheWholeCommit()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var keel=valley.Rides[GarageDesigns.Keel];
            var away=new Vector3(-2.5f,.02f,0);
            valley.Sim.Diver.Position=away;
            var plate=valley.Pick(new Ray(new Vector3(.125f,4,.125f),Vector3.down),5,0);
            Assert.That(plate.Ride,Is.SameAs(keel));
            Assert.That(plate.Issue,Is.Empty);
            // The middle of this 4x4 plate is still clear of the pilot.
            valley.Sim.Diver.Position=plate.Free+new Vector3(.7f,-.88f,.7f);
            valley.Edit(plate,1);
            Assert.That(keel.Revision,Is.EqualTo(plate.Revision));
            valley.Sim.Diver.Position=away;
            valley.Edit(plate,1);
            Assert.That(keel.Parts,Does.Contain(plate.Next));
        }
    }
}
