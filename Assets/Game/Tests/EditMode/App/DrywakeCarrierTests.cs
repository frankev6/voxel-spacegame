using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeCarrierTests
    {
        [Test]
        public void Needle_CoastsOnTheMovingDeckThenFallsWhenTheCarrierMovesAway()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var truck=valley.Rides[GarageDesigns.Breakwater];
            var bike=valley.Rides[GarageDesigns.Needle];
            var offset=new Vector3(.125f,4.28f,-4.25f);
            bike.Place(new Pose(truck.Body.Transform(offset),truck.Body.Rotation));
            truck.Body.Velocity=Vector3.forward*8;
            bike.Body.Velocity=truck.VelocityAt(bike.Centre);
            valley.Step(default);
            foreach (var c in bike.Motion.Contacts)
            {
                Assert.That(c.Grounded && c.OnVehicle,Is.True,c.Point.ToString());
                Assert.That(c.Support,Is.EqualTo(truck.Id.Value));
                Assert.That(c.Surface,Is.EqualTo(GroundSurface.Metal));
                Assert.That(c.Velocity.magnitude,Is.LessThan(.02f));
                Assert.That(c.Load,Is.Positive);
            }
            Assert.That(truck.Body.Velocity.y,Is.LessThan(-.0001f),"Carrier must feel the tyre loads");
            for (int i=0;i<34;i++) valley.Step(default);
            Assert.That(truck.Body.Position.z,Is.GreaterThan(13));
            Vector3 at=truck.Body.Local(bike.Body.Position);
            Assert.That(Mathf.Abs(at.z-offset.z),Is.LessThan(.6f),at.ToString());
            Assert.That(DeckSurface.Carried(bike,truck));
            Assert.That(truck.LastInput,Is.Zero);
            // Releasing the supporting deck must not leave a stale floor or
            // send the next spring impulse to the former carrier.
            truck.Place(new Pose(new Vector3(147,0,80),Quaternion.identity));
            for (int i=0;i<12;i++) valley.Step(default);
            Assert.That(DeckSurface.Carried(bike),Is.False);
            Assert.That(bike.Body.Velocity.y,Is.LessThan(-2f));
        }

        [Test]
        public void TurningDeck_SamplesTheCommittedPointVelocityAndSkipsItsOwnHull()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var truck=valley.Rides[GarageDesigns.Breakwater];
            var bike=valley.Rides[GarageDesigns.Needle];
            var p=truck.Body.Transform(new Vector3(.125f,4.25f,-6.25f));
            bike.Place(new Pose(p+Vector3.up*.05f,truck.Body.Rotation));
            truck.Body.Velocity=Vector3.forward*7;
            truck.Body.AngularVelocity=Vector3.up*.6f;
            var surface=new DeckSurface(valley,null);
            surface.Capture(valley.Rides);
            var v=truck.VelocityAt(p);
            truck.Body.Velocity=Vector3.zero;
            truck.Body.Position+=Vector3.right*4;
            Assert.That(surface.For(bike).Sample(p+Vector3.up,1.5f,out var hit));
            Assert.That(hit.Support,Is.EqualTo(truck.Id.Value));
            Assert.That(hit.Revision,Is.EqualTo(truck.Revision));
            Assert.That(Vector3.Distance(hit.Velocity,v),Is.LessThan(.02f));
            Assert.That(surface.For(truck).Sample(p+Vector3.up*.025f,.07f,out _),Is.False);
        }
    }
}
