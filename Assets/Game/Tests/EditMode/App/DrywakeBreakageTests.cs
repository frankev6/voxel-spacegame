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
            Assert.IsTrue(rig.Change(rig.Revision,rig.Parts[4],null,null));
            Assert.AreEqual(4,rig.Parts.Count);
            Assert.IsNull(rig.At(new int3(16,4,0)));
            rig.Place(Belfry.Pitch(1));
            rig.Place(Belfry.Pitch(0));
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
