using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeFerryTests
    {
        [Test]
        public void WestStop_DepartsWithParkedKeelAndDiver_WalkAndJumpKeepMomentum()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var car=valley.Rides[GarageDesigns.Keel];
            var street=valley.Rocks.Crossing;
            var sim=valley.Sim;
            var feet=street.Position+new Vector3(0,.02f,4.5f);
            sim.Diver.Position=feet;
            car.Place(new Pose(street.Position,Quaternion.Euler(0,90,0)));
            while (sim.Tick<LastCrossing.Dwell) valley.Step(default);
            Assert.That(street.Position.x,Is.EqualTo(LastCrossing.West));
            Assert.That(sim.OnStreet);
            var parked=car.Body.Position-street.Position;
            while (sim.Tick<1470) valley.Step(default);
            Assert.That(street.Position.x,Is.GreaterThan(LastCrossing.West+60));
            Assert.That(street.Velocity.x,Is.GreaterThan(7));
            Assert.That(DeckSurface.Carried(car));
            Assert.That(Vector3.Distance(car.Body.Position-street.Position,parked),Is.LessThan(.35f));
            Assert.That(sim.Diver.Position.x,Is.EqualTo(street.Position.x).Within(.05f));
            Assert.That(sim.Stride,Is.LessThan(.2f));
            for (int i=0;i<22;++i) valley.Step(new DriveInput { Throttle=1 });
            Assert.That(sim.Diver.Position.z,Is.GreaterThan(feet.z+1));
            Assert.That(sim.OnStreet);
            valley.Step(new DriveInput { Jump=true, JumpEdge=true });
            Assert.That(sim.OnDeck,Is.False);
            Assert.That(sim.Diver.Velocity.x,Is.EqualTo(street.Velocity.x).Within(.1f));
            Assert.That(sim.Diver.Velocity.y,Is.GreaterThan(5));
        }

        [Test]
        public void ChalkToSchoolRoof_MuralMeetsDockAndTheCatchRoadReturns()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var rocks=valley.Rocks;
            var street=rocks.Crossing;
            void FloorAt(Vector3 point,bool aboard)
            {
                Assert.That(rocks.Sample(point+Vector3.up*.15f,.25f,out var hit),Is.True,point.ToString());
                Assert.That(hit.Point.y,Is.EqualTo(point.y).Within(.01f));
                Assert.That(hit.Support==LastCrossing.Support,Is.EqualTo(aboard));
                Assert.That(valley.Free(point+.02f*Vector3.up),Is.True,point.ToString());
            }
            FloorAt(new Vector3(-660,50,-470),false);
            FloorAt(street.Position,true);
            FloorAt(street.Position+new Vector3(1,.25f,7),true);
            FloorAt(street.Position+new Vector3(1.5f,2.5f,7),true);
            FloorAt(street.Position+new Vector3(3,3.25f,7),true);
            var seam=new Vector3(-486,54.625f,-463);
            Vector3 left=seam+new Vector3(-.125f,0,.125f);
            Vector3 right=seam+new Vector3(.125f,0,-.125f);
            Assert.That(rocks.Solid(left),Is.False);
            Assert.That(rocks.Solid(right));
            street.Step(LastCrossing.Leg);
            Assert.That(street.Position.x,Is.EqualTo(LastCrossing.East));
            Assert.That(street.Tint(left),Is.EqualTo(Belfry.Oxide));
            Assert.That(rocks.Solid(right));
            FloorAt(new Vector3(-484,53.25f,-464),false);
            FloorAt(new Vector3(-464,56,-470),false);
            FloorAt(new Vector3(-628,38.5f,-470),false);
            FloorAt(new Vector3(-570,38.5f,-480),false);
            FloorAt(new Vector3(-657,50,-480),false);
            street.Step(LastCrossing.Leg*2);
            Assert.That(rocks.Solid(left),Is.False);
            FloorAt(street.Position,true);
        }

        [Test]
        public void EditInFlight_NewCellMovesAndDestructionPersistsOnTheReturn()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var rocks=valley.Rocks;
            var street=rocks.Crossing;
            var offset=new Vector3(1.125f,.125f,1.125f);
            street.Step(1377);
            valley.Sim.Diver.Position=street.Position;
            var pick=valley.Pick(new Ray(street.Position+offset+Vector3.up,Vector3.down),9,0);
            Assert.That(pick.StreetOrigin.HasValue);
            Assert.That(pick.Issue,Is.Empty);
            street.Step(1381);
            valley.Sim.Diver.Position=street.Position;
            valley.Edit(pick,1);
            Assert.That(street.Tint(street.Position+offset),Is.EqualTo(Belfry.Iron));
            street.Step(LastCrossing.Leg);
            Assert.That(rocks.Solid(street.Position+offset));
            Assert.That(rocks.Cut(street.Position+offset,.15f),Is.Positive);
            street.Step(LastCrossing.Leg*2);
            Assert.That(rocks.Solid(street.Position+offset),Is.False);
            Assert.That(rocks.Solid(street.Position+offset-Vector3.up*.25f));
        }
    }
}
