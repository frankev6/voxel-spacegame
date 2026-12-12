using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeFloodlineTests
    {
        [Test]
        public void Ford_TwoDryBanksAndAContinuousGradedBed()
        {
            using var sand = new Sand();
            using var rocks = new Badlands(sand:sand);
            int submerged = 0, crossings = 0;
            bool wet = false;
            float depth = 0;
            for (int z = 470; z <= 540; z++)
            {
                Assert.That(rocks.Sample(new Vector3(0,2,z),4,out var hit));
                Assert.That(hit.Normal.y,Is.GreaterThan(.94f),$"lip at {z}");
                bool inChannel = hit.Surface == GroundSurface.Brine;
                if (inChannel != wet) crossings++;
                wet = inChannel;
                if (wet)
                {
                    submerged++;
                    depth = Mathf.Max(depth,Sand.WaterLevel-hit.Point.y);
                    Assert.That(hit.Point.y,Is.LessThan(Sand.WaterLevel+.026f));
                }
                else Assert.That(hit.Surface,Is.EqualTo(GroundSurface.Salt));
            }
            Assert.That(crossings,Is.EqualTo(2));
            Assert.That(submerged,Is.InRange(33,47));
            Assert.That(depth,Is.InRange(.32f,Sand.MaxDepth));
            Assert.That(sand.Height(0,470),Is.GreaterThan(Sand.WaterLevel+.08f));
            Assert.That(sand.Height(0,540),Is.GreaterThan(Sand.WaterLevel+.08f));
        }

        [Test]
        public void PadsRideTheWater_TyresFollowTheBed_AnExcavationRemovesSupport()
        {
            using var sand = new Sand();
            using var rocks = new Badlands(sand:sand);
            using var keel = DrywakeHandlingTests.Create(GarageDesigns.Keel);
            using var skiff = DrywakeHandlingTests.Create(GarageDesigns.Undertow);
            var p = new Vector3(0,Sand.WaterLevel,505);
            skiff.Place(new Pose(p,Quaternion.identity));
            var wheelPose = p;
            wheelPose.y = sand.Height(p.x,p.z);
            keel.Place(new Pose(wheelPose,Quaternion.identity));
            for (int i=0;i<30;i++)
            {
                skiff.Motion.Step(skiff.Body,default,rocks);
                keel.Motion.Step(keel.Body,default,rocks);
            }
            Assert.That(skiff.Motion.Grounded && keel.Motion.Grounded);
            foreach (var c in skiff.Motion.Contacts)
            {
                Assert.That(c.Grounded && c.Hover && c.Surface==GroundSurface.Brine);
                Assert.That(c.Point.y,Is.EqualTo(Sand.WaterLevel));
            }
            foreach (var c in keel.Motion.Contacts)
            {
                Assert.That(c.Grounded && !c.Hover && c.Surface==GroundSurface.Brine);
                Assert.That(c.Point.y,Is.LessThan(Sand.WaterLevel-.21f));
            }
            Assert.That(rocks.Cut(wheelPose,5.5f),Is.Positive);
            skiff.Motion.Step(skiff.Body,default,rocks);
            Assert.That(skiff.Motion.Grounded,Is.False,"lift persisted over the excavated bed");
        }

        [Test]
        public void ALoadedPassFlattensRushes_AfterLeavingAndReturningTheyStayPressed()
        {
            using var sand = new Sand();
            using var rocks = new Badlands(sand:sand);
            var owner = new GameObject("Shore test");
            var rushes = new FloodlineRushes(owner.transform,null);
            var mesh = owner.GetComponentInChildren<MeshFilter>().sharedMesh;
            try
            {
                Vector3 here = new Vector3(-60,1,453);
                rushes.Update(rocks,here);
                rushes.Flush();
                var vertices = mesh.vertices;
                // Each tuft has three tapered leaves. Find a tall one on dry soil.
                for (int j = 0; j < vertices.Length; j+=15)
                {
                    Vector3 root = (vertices[j]+vertices[j+1])*.5f;
                    if (root.y<.05f || vertices[j+14].y-root.y<.85f || Sand.Rushes(root.x,root.z)<.7f) continue;
                    var patch = root+Vector3.forward*.19f;
                    Assert.That(rushes.Bend(patch,Vector3.zero,1,.05f),Is.False);
                    Assert.That(rushes.Bend(patch,Vector3.forward*14,1,.05f));
                    rushes.Flush();
                    Assert.That(mesh.vertices[j+14].y-root.y,Is.LessThan(.24f));
                    rushes.Update(rocks,new Vector3(630,12,0));
                    rushes.Flush();
                    Assert.That(mesh.vertexCount,Is.Zero);
                    rushes.Update(rocks,here);
                    rushes.Flush();
                    Assert.That(mesh.vertices[j+14].y-root.y,Is.LessThan(.24f));
                    Assert.That(rocks.Cut(root,1.75f),Is.Positive);
                    rushes.Update(rocks,here);
                    rushes.Flush();
                    Assert.That(mesh.vertexCount,Is.LessThan(vertices.Length));
                    return;
                }
                Assert.Fail("No tall saltgrass on the southern bank");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void CoastingOnBrine_TheSkiffRetainsSpeedAsTyresPloughWater()
        {
            using var keel = DrywakeHandlingTests.Create(GarageDesigns.Keel);
            using var skiff = DrywakeHandlingTests.Create(GarageDesigns.Undertow);
            var bed = new DrywakeHandlingTests.Road { Material = GroundSurface.Brine };
            keel.Body.Velocity = skiff.Body.Velocity = Vector3.forward*20;
            DrywakeHandlingTests.Advance(keel,bed,60);
            DrywakeHandlingTests.Advance(skiff,bed,60);
            Assert.That(keel.Motion.Speed,Is.GreaterThan(5));
            Assert.That(skiff.Motion.Speed,Is.GreaterThan(keel.Motion.Speed+2));
        }
    }
}
