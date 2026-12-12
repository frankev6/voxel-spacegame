using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeSurfaceTests
    {
        [Test]
        public void SaltRoad_StepSlopeBypassAndBore_ContactsFollowTheSelectedLayer()
        {
            using var sand = new Sand();
            using var world = new Badlands(sand:sand);
            world.Populate();
            Assert.That(world.Sample(new Vector3(-1,1,24.25f),2,out var left));
            Assert.That(left.Point.y,Is.EqualTo(.25f));
            Assert.That(world.Sample(new Vector3(1,1,24.25f),2,out var right));
            Assert.That(right.Point.y,Is.Zero);
            Assert.That(world.Sample(new Vector3(0,20,122),24,out var slope));
            Assert.That(slope.Normal.z,Is.LessThan(-.1f));
            Assert.That(world.Sample(new Vector3(0,20,129),24,out var lip));
            Assert.That(world.Sample(new Vector3(11,20,129),24,out var bypass));
            Assert.That(lip.Point.y-bypass.Point.y,Is.GreaterThan(7));
            Assert.That(world.Sample(new Vector3(0,3,260),4,out var lower));
            Assert.That(lower.Point.y,Is.Zero);
            Assert.That(world.Sample(new Vector3(0,30,260),6,out var upper));
            Assert.That(upper.Point.y,Is.EqualTo(26.5f));
            Assert.That(upper.Support,Is.Not.EqualTo(lower.Support));
            Assert.That(world.Sample(new Vector3(0,9,260),5,out _),Is.False);
            Assert.That(world.Solid(new Vector3(0,21,260)));
            Assert.That(world.Solid(new Vector3(0,8,260)),Is.False);
            Assert.That(world.Sample(new Vector3(0,5,402),10,out var crust));
            Assert.That(crust.Surface,Is.EqualTo(GroundSurface.Salt));
            Assert.That(world.Sample(new Vector3(0,5,505),10,out var brine));
            Assert.That(brine.Surface,Is.EqualTo(GroundSurface.Brine));
            Assert.That(world.Sample(new Vector3(460,88,70),130,out var dune));
            Assert.That(dune.Surface,Is.EqualTo(GroundSurface.Sand));
        }

        [Test]
        public void Sediment_CutBelowCap_LeavesARealCeilingAndRevisesSupport()
        {
            using var sand = new Sand();
            using var world = new Badlands(sand:sand);
            Vector3 hole = new Vector3(-64,-4,64);
            Assert.That(world.Solid(hole));
            Assert.That(world.Cut(hole,1.75f),Is.GreaterThan(0));
            Assert.That(world.Solid(hole),Is.False);
            Assert.That(world.Solid(hole+Vector3.up*3));
            Assert.That(world.Sample(hole,1,out _),Is.False);
            Assert.That(world.Sample(hole,4,out var floor));
            Assert.That(world.Sample(new Vector3(-64,1,64),2,out var cap));
            Assert.That(cap.Point.y-floor.Point.y,Is.GreaterThan(4));
            world.Cut(new Vector3(-64,-1,64),2.5f);
            Assert.That(world.Sample(new Vector3(-64,1,64),2,out _),Is.False);
            Assert.That(world.Revision,Is.GreaterThan(floor.Revision));
        }

        [TestCase(-64,64,(int)GroundSurface.Hardpack)]
        [TestCase(0,402,(int)GroundSurface.Salt)]
        [TestCase(0,505,(int)GroundSurface.Brine)]
        public void Sediment_ExcavationPreservesTheUnbrokenBorder(int x,int z,int surface)
        {
            using var sand = new Sand();
            using var world = new Badlands(sand:sand);
            float y = sand.Height(x,z);
            Vector3 drill = new Vector3(x,y,z);
            Vector3 border = drill+new Vector3(.75f,2,0);
            Assert.That(world.Sample(border,4,out var before));
            Assert.That(before.Surface,Is.EqualTo((GroundSurface)surface));
            Assert.That(world.Cut(drill,.64f),Is.GreaterThan(0));
            Assert.That(sand.Converted(border.x,border.z));
            Assert.That(world.Sample(border,4,out var after));
            Assert.That(after.Surface,Is.EqualTo(before.Surface));
            Assert.That(after.Support,Is.EqualTo(before.Support));
            Assert.That(world.Sample(drill+Vector3.up,4,out var hole));
            Assert.That(hole.Surface,Is.EqualTo(GroundSurface.Rock));
        }

        [Test]
        public void Span_SeverLastSupport_ReleasesFarEndBeyondCutAndBrick()
        {
            using var world = new Badlands();
            world.Column(0,0,0,9);
            for (int x = 1; x < 82; ++x) world.Column(x,0,8,9);
            var end = new Vector3(40.75f,4.25f,.25f);
            Assert.That(world.Solid(end));
            Assert.That(world.Cut(new Vector3(.25f,3.75f,.25f),.31f),Is.EqualTo(83));
            Assert.That(world.Solid(end),Is.False);
            Assert.That(world.Sample(end+Vector3.up,3,out _),Is.False);
        }
    }
}
