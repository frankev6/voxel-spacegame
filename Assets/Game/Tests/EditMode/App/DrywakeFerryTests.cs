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
            // Sample local pose and support velocity before the next fixed tick.
            var local=sim.Diver.Position-street.Position;
            Assert.That(valley.Floor(street.Position+local+Vector3.up*.1f,.25f,out var hit,out _));
            Assert.That(hit.Support,Is.EqualTo(LastCrossing.Support));
            Assert.That(hit.Velocity,Is.EqualTo(street.Velocity));
            Assert.That(local.z,Is.EqualTo(4.5f).Within(.05f));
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
            Assert.That(street.Tint(left),Is.EqualTo(Switchyard.Oxide));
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
        public void BoardFromTheSpur_FlyTheTwoGaps_VisitTheRoomAndWalkBackBelow()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var street=valley.Rocks.Crossing;
            // Only the starting boots are staged. No clock, support, velocity or
            // fuel edits between the red bumpers and the end of the return road.
            sim.Diver.Position=new Vector3(-660,50.02f,-470);
            void Walk(float x,float z)
            {
                for (int i=0;i<2400;++i)
                {
                    Vector3 p=sim.Diver.Position;
                    Vector3 d=new Vector3(x-p.x,0,z-p.z);
                    if (d.magnitude<.06f && sim.DiverGrounded)
                    {
                        for (int k=0;k<12;++k) valley.Step(default);
                        return;
                    }
                    valley.Step(new DriveInput { Throttle=Mathf.Min(1,d.magnitude*1.5f),
                        Yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg });
                }
                Assert.Fail($"Stopped at {sim.Diver.Position} on the way to {x}, {z}");
            }

            void FlyEast(float speed)
            {
                float launch=sim.Diver.Position.y;
                bool released=false;
                for (int i=0;i<180;++i)
                {
                    float rise=sim.Diver.Position.y-launch;
                    if (rise>4.35f) released=true;
                    valley.Step(new DriveInput { Yaw=90, JumpEdge=i==0, Jump=!released,
                        Throttle=rise>3 && sim.Diver.Velocity.x<speed ? 1 : 0 });
                    if (released && sim.DiverGrounded) return;
                }
                Assert.Fail($"Failed landing at {sim.Diver.Position}");
            }

            Walk(-649,-470);
            Walk(-649,-463);
            Assert.That(sim.OnStreet);
            FlyEast(2.8f);
            Assert.That(sim.Diver.Position.y,Is.EqualTo(53.25f).Within(.04f),"school");
            Walk(-646,-463);
            while (sim.Tick<LastCrossing.Leg) valley.Step(default);
            Assert.That(sim.Diver.Position.x,Is.EqualTo(street.Position.x+3).Within(.15f));
            Assert.That(sim.OnStreet);
            FlyEast(5.5f);
            Assert.That(sim.OnDeck,Is.False,"far quay");
            Assert.That(sim.Diver.Position.y,Is.EqualTo(53.25f).Within(.04f));
            Walk(-482,-459.5f);
            Walk(-473.5f,-459.5f);
            Walk(-473.5f,-470);
            Walk(-464,-470);
            Assert.That(sim.Diver.Position.y,Is.EqualTo(56).Within(.04f),"lit room");
            Walk(-473.5f,-470);
            Walk(-473.5f,-480);
            Walk(-570,-480);
            Assert.That(sim.Diver.Position.y,Is.EqualTo(38.5f).Within(.04f),"maintenance road");
            Walk(-660,-480);
            Assert.That(sim.Diver.Position.y,Is.EqualTo(50).Within(.04f),"west quay");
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
            Assert.That(street.Tint(street.Position+offset),Is.EqualTo(Switchyard.Iron));
            street.Step(LastCrossing.Leg);
            Assert.That(rocks.Solid(street.Position+offset));
            Assert.That(rocks.Cut(street.Position+offset,.15f),Is.Positive);
            street.Step(LastCrossing.Leg*2);
            Assert.That(rocks.Solid(street.Position+offset),Is.False);
            Assert.That(rocks.Solid(street.Position+offset-Vector3.up*.25f));
        }
    }
}
