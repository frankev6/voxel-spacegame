using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeExpeditionTests
    {
        [Test]
        public void TheAnswerNeedsAnOpenIntakeAndListenerAndCanRepeat()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var j=world.Journeys;
            var sim=world.Sim;
            var ear=BoneChoir.Shelf+Vector3.up*.04f;
            sim.Diver.Position=ear;
            for (int i=0;i<Expeditions.Measure;i++)
            {
                world.Step(default);
                Assert.That(j.Voice(2),Is.Zero);
            }
            Assert.That(j.Open,Is.False);
            Assert.That(j.Calls,Is.Zero);
            sim.Diver.Position=BoneChoir.Stage+Vector3.up*.04f;
            var eye=sim.Diver.Position+Vector3.up*1.5f;
            world.Step(new DriveInput {Cut=true,Aim=new Ray(eye,(BoneChoir.Plug-eye).normalized)});
            Assert.That(world.RecentCut,Is.Positive);
            Assert.That(j.Open,Is.True);
            float voice=0;
            for (int i=0;i<Expeditions.Measure;i++)
            {
                world.Step(default);
                voice=Mathf.Max(voice,j.Voice(2));
            }
            Assert.That(voice,Is.GreaterThan(.9f));
            Assert.That(j.Calls,Is.Zero);
            sim.Diver.Position=ear;
            for (int i=0;i<Expeditions.Measure && j.Calls==0;i++) world.Step(default);
            Assert.That(j.Answer,Is.Zero);
            Assert.That(j.Beat,Is.EqualTo(216));
            for (int i=0;i<Expeditions.Passage;i++) world.Step(default);
            Assert.That(j.Answer,Is.EqualTo(-1));
            Assert.That(j.Calls,Is.EqualTo(1));
            for (int i=0;i<Expeditions.Measure*2 && j.Calls==1;i++) world.Step(default);
            Assert.That(j.Calls,Is.EqualTo(2));
            // Drilling through the grille must silence the source and cancel later replies.
            world.Rocks.Cut(BoneChoir.Horn(1)+Vector3.forward*3.625f,1.6f);
            for (int i=0;i<Expeditions.Passage+2*Expeditions.Measure;i++)
            {
                world.Step(default);
                Assert.That(j.Voice(1),Is.Zero);
            }
            Assert.That(j.Calls,Is.EqualTo(2));
        }

        [Test]
        public void LeakFollowsActualCopperAndGoesQuietWhenCut()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            world.Step(default);
            Assert.That(world.Journeys.Water,Is.False);
            world.Sim.Diver.Position=new Vector3(-526,1.03f,469);
            world.Step(default);
            Assert.That(world.Journeys.Water,Is.True);
            world.Rocks.Cut(HighWaterMark.Leak,.75f);
            world.Step(default);
            Assert.That(world.Journeys.Water,Is.False);
        }

        [Test]
        public void RegisterNeedsTheActualRoomAndDisappearsWithItsFloor()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            Vector3 room=new Vector3(-464,56,-470);
            world.Sim.Diver.Position=room+Vector3.up*.04f;
            world.Step(default);
            Assert.That(world.Journeys.Inscription,Does.Contain("SCHOOL REGISTER"));
            world.Rocks.Cut(room,.7f);
            world.Step(default);
            Assert.That(world.Journeys.Inscription,Is.Null);
        }

        [Test]
        public void CalfFollowsAndBothPassBelowTheSand()
        {
            Assert.That(Expeditions.Progress(120,0),Is.Positive);
            Assert.That(Expeditions.Progress(120,1),Is.Zero);
            for (int i=0;i<2;i++)
            {
                Assert.That(Expeditions.Breach(.5f,i).y,Is.GreaterThan(34));
                Assert.That(Expeditions.Breach(0,i).y,Is.LessThan(24));
                Assert.That(Expeditions.Breach(1,i).y,Is.LessThan(24));
                Assert.That(Expeditions.Progress(Expeditions.Passage,i),Is.EqualTo(1));
            }
        }
    }
}
