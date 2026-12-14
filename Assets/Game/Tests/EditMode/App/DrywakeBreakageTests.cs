using System.Collections.Generic;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeBreakageTests
    {
        [Test]
        public void LossAndRefitInvalidateOneSupportAndRejectStalePlacement()
        {
            using var rig=DrywakeHandlingTests.Create(0);
            var wheel=rig.Parts.Find(p=>p.Type==6);
            float original=rig.Shape.Mass;
            uint before=rig.Revision;
            Assert.IsFalse(rig.Change(before,null,wheel,null));
            Assert.IsTrue(rig.Change(before,wheel,null,null));
            Assert.AreEqual(3,rig.Motion.Contacts.Count);
            Assert.That(rig.Shape.Mass,Is.LessThan(original));
            var replacement=rig.MissingSocket(6,wheel.Center);
            Assert.IsFalse(rig.Change(before,null,replacement,null));
            Assert.IsTrue(rig.Change(rig.Revision,null,replacement,null));
            Assert.AreEqual(4,rig.Motion.Contacts.Count);
            Assert.That(rig.Shape.Mass,Is.EqualTo(original).Within(.01f));
            Assert.AreNotEqual(wheel.Id,replacement.Id);
        }

        [Test]
        public void DisconnectedGuardAcrossBrickSeamNoLongerCollides()
        {
            var parts=new List<Fitting>();
            for (int i=11; i<=18; ++i) parts.Add(new Fitting(0,new int3(i,4,0),new int3(1)));
            using var rig=new MotorPool(0,parts);
            Assert.IsTrue(rig.Strike(rig.Body.Transform(rig.Parts[4].Center),80,null));
            Assert.AreEqual(4,rig.Parts.Count);
            Assert.IsNull(rig.At(new int3(16,4,0)));
            rig.Place(Switchyard.Pitch(1));
            rig.Place(Switchyard.Pitch(0));
            Assert.IsNull(rig.At(new int3(17,4,0)));
            rig.Restore();
            Assert.AreEqual(8,rig.Parts.Count);
        }

        [Test]
        public void WorkshopRechecksDiverAndAuthorityBeforeCommittingThePreview()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=valley.Sim;
            var ray=new Ray(s.Diver.Position+Vector3.up*1.6f,Vector3.down);
            var at=valley.Pick(ray,0,0);
            Assert.That(at.Found && at.Ride==null);
            Assert.That(at.Issue,Is.EqualTo("Blocked"));
            at.Issue="";
            valley.Edit(at,1);
            Assert.AreEqual(at.Revision,valley.Rocks.Revision);
            s.Diver.Position+=Vector3.right*1.4f;
            valley.Edit(at,1);
            Assert.That(valley.Rocks.Solid(at.Free));
            var revision=valley.Rocks.Revision;
            valley.Edit(at,-1);
            Assert.AreEqual(revision,valley.Rocks.Revision);
        }

        [TestCase(0,2.72f)]
        [TestCase(9,1.02f)]
        public void PullingHallStockSelectsTheSameCellForARealKeelRefit(int type,float kilograms)
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var deck=new Ray(new Vector3(1.125f,6,-12.125f),Vector3.down);
            var put=valley.Pick(deck,type,0);
            Assert.That(put.Found && put.Ride==null && put.Issue=="");
            Assert.That(valley.Edit(put,1),Is.Null);
            Assert.That(valley.Rocks.Solid(put.Free));

            // Pull from the side with a different item selected. A stale click
            // must neither change the active item nor remove the hall cell.
            var pull=valley.Pick(new Ray(put.Free+Vector3.right,Vector3.left),GarageDesigns.Wheel,0);
            var stale=pull;
            stale.Revision--;
            Assert.That(valley.Edit(stale,-1),Is.Null);
            Assert.That(valley.Rocks.Solid(put.Free));
            var selected=valley.Edit(pull,-1);
            Assert.That(selected,Is.EqualTo(type));
            Assert.That(valley.Rocks.Solid(put.Free),Is.False);
            Assert.That(PilotHud.Types,Does.Contain(selected.Value));

            var keel=valley.Rides[GarageDesigns.Keel];
            valley.Sim.Diver.Position=new Vector3(-2.5f,.02f,0);
            var roof=new Ray(new Vector3(.125f,4,.125f),Vector3.down);
            var add=valley.Pick(roof,selected.Value,0);
            Assert.That(add.Ride,Is.SameAs(keel));
            Assert.That(add.Issue,Is.Empty);
            float before=keel.Shape.Mass;
            Assert.That(valley.Edit(add,1),Is.Null);
            Assert.That(keel.At(add.Next.Min),Is.SameAs(add.Next));
            Assert.That(keel.Shape.Mass-before,Is.EqualTo(kilograms).Within(.01f));
        }

        [Test]
        public void DetachedSectionInheritsMotionAndLeavesTheCollisionShape()
        {
            var parts=new List<Fitting>();
            for (int i=11; i<=18; ++i) parts.Add(new Fitting(0,new int3(i,4,0),new int3(1)));
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            using var rig=new MotorPool(0,parts);
            rig.Body.Position=new Vector3(0,10,0);
            rig.Body.Velocity=Vector3.forward*6;
            Assert.IsTrue(rig.Change(rig.Revision,rig.Parts[4],null,valley));
            Assert.AreEqual(1,valley.DebrisCount);
            var before=valley.DebrisPosition(0);
            valley.Step(default);
            Assert.That(valley.DebrisPosition(0).z-before.z,Is.EqualTo(.1f).Within(.001f));
            Assert.IsNull(rig.At(new int3(16,4,0)));
        }

        [Test]
        public void ImpactSeparatesWeakerFrameFirst()
        {
            var parts=new List<Fitting> {
                new Fitting(0,int3.zero,new int3(1)), new Fitting(9,new int3(1,0,0),new int3(1)) };
            using var rig=new MotorPool(0,parts);
            Assert.IsFalse(rig.Strike(rig.Body.Transform(rig.Parts[0].Center),30,null));
            Assert.IsTrue(rig.Strike(rig.Body.Transform(rig.Parts[1].Center),30,null));
            Assert.AreEqual(0,rig.Parts[0].Type);
        }
    }
}
