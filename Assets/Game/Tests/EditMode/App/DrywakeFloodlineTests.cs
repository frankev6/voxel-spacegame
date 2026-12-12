using System.Collections.Generic;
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
            try
            {
                Vector3 here = new Vector3(-60,1,453);
                rushes.Update(rocks,here);
                rushes.Flush();
                var tuft=FindTuft(owner,here);
                var root=tuft.root;
                Assert.That(tuft.height,Is.GreaterThan(.85f));
                Assert.That(rushes.Bend(root,Vector3.zero,1,.05f),Is.False);
                Assert.That(rushes.Bend(root,Vector3.forward*14,1,.05f));
                rushes.Flush();
                Assert.That(FindTuft(owner,root,true).height,Is.InRange(.01f,.24f));
                rushes.Update(rocks,new Vector3(630,12,0));
                rushes.Flush();
                foreach (var tile in owner.GetComponentsInChildren<MeshFilter>())
                    Assert.That(tile.sharedMesh.vertexCount,Is.Zero);
                rushes.Update(rocks,here);
                rushes.Flush();
                Assert.That(FindTuft(owner,root,true).height,Is.InRange(.01f,.24f));
                Assert.That(rocks.Cut(root,1.75f),Is.Positive);
                rushes.Update(rocks,here);
                rushes.Flush();
                Assert.That(FindTuft(owner,root,true).height,Is.Zero);
            }
            finally { ClearRushes(owner); }
        }

        static (Vector3 root,float height) FindTuft(GameObject owner,Vector3 p,bool exact=false)
        {
            var uv=new List<Vector4>();
            foreach (var tile in owner.GetComponentsInChildren<MeshFilter>())
            {
                var mesh=tile.sharedMesh;
                if (mesh.vertexCount==0 || mesh.bounds.SqrDistance(p)>400) continue;
                mesh.GetUVs(0,uv);
                for (int j=0;j<uv.Count;j+=15)
                {
                    var root=new Vector3(uv[j].z,uv[j].y,uv[j].w);
                    if (exact ? root.x!=p.x || root.z!=p.z :
                        root.y<.05f || uv[j+14].x<.86f || Sand.Rushes(root.x,root.z)<.7f) continue;
                    return (root,uv[j+14].x);
                }
            }
            return default;
        }

        static void ClearRushes(GameObject owner)
        {
            foreach (var tile in owner.GetComponentsInChildren<MeshFilter>())
                Object.DestroyImmediate(tile.sharedMesh);
            Object.DestroyImmediate(owner);
        }

        [Test]
        public void BankApproach_StreamsOnlyBeyondTheFade_AndKeepsOneAnchorPerTuft()
        {
            using var sand=new Sand();
            using var rocks=new Badlands(sand:sand);
            var owner=new GameObject("Rushes on approach");
            var rushes=new FloodlineRushes(owner.transform,null);
            try
            {
                var uv=new List<Vector4>();
                var first=new Vector3(-60,1,453);
                rushes.Update(rocks,first);
                rushes.Flush();
                var anchor=FindTuft(owner,first).root;
                Assert.That(anchor,Is.Not.EqualTo(Vector3.zero));
                Assert.That(FloodlineRushes.FullRange,Is.GreaterThan(70));
                Assert.That(FloodlineRushes.FadeEnd-FloodlineRushes.FullRange,Is.GreaterThan(50));
                // Start on dry land. Every 3.9 m sample inside the entire fade
                // must already contain this exact tuft, even across tile changes.
                for (float d=215;d>=0;d-=3.9f)
                {
                    rushes.Update(rocks,anchor-Vector3.forward*d);
                    rushes.Flush();
                    var tuft=FindTuft(owner,anchor,true);
                    if (d>FloodlineRushes.FadeEnd+40) Assert.That(tuft.height,Is.Zero);
                    if (d<FloodlineRushes.FadeEnd) Assert.That(tuft.height,Is.GreaterThan(.85f),$"missing at {d} m");
                }
                foreach (var tile in owner.GetComponentsInChildren<MeshFilter>())
                {
                    if (tile.sharedMesh.vertexCount==0) continue;
                    tile.sharedMesh.GetUVs(0,uv);
                    for (int i=1;i<15;i++)
                        Assert.That(new Vector3(uv[i].y,uv[i].z,uv[i].w),
                            Is.EqualTo(new Vector3(uv[0].y,uv[0].z,uv[0].w)));
                }
            }
            finally { ClearRushes(owner); }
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
