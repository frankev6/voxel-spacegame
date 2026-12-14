using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeYardTests
    {
        [Test]
        public void Yard_AllTenPitches_HaveGroundApproachesAndHeadroom()
        {
            using var world = new Badlands();
            world.Populate();
            for (int i = 0; i < 10; ++i)
            {
                Pose bay = Switchyard.Pitch(i);
                Assert.That(world.Sample(bay.position+Vector3.up,1.1f,out var floor),Is.True,$"Pitch {i}");
                Assert.That(floor.Point.y,Is.EqualTo(bay.position.y).Within(.01f),$"Pitch {i}");
                int length = i == 9 ? 12 : 4, width = i == 9 ? 4 : 2;
                for (int x = -width; x <= width; ++x)
                for (int z = -length; z <= length; ++z)
                for (float y = .2f; y < (i == 9 ? 8 : 4); y += .5f)
                {
                    Vector3 point = bay.position+bay.rotation*new Vector3(x,y,z);
                    if (world.Solid(point)) Assert.Fail($"Pitch {i} obstructed at {point}");
                }
            }
            for (int z = -42; z <= 66; ++z)
            for (int x = 50; x <= 58; ++x)
            for (float y = .25f; y <= 8; y += .5f)
                if (world.Solid(new Vector3(x,y,z))) Assert.Fail($"Breach in through-bay at {x},{y},{z}");
            Assert.That(world.Sample(new Vector3(49,6,10),2,out var dock));
            Assert.That(dock.Point.y,Is.EqualTo(4.25f));
        }

        [Test]
        public void Mezzanine_SpawnHasClearSightToBothRides_StairsReachRoofAndFloor()
        {
            using var world = new Badlands();
            world.Populate();
            Assert.That(world.Sample(Switchyard.Spawn+Vector3.up,1.1f,out var deck));
            Assert.That(deck.Point,Is.EqualTo(Switchyard.Spawn));
            foreach (int index in new[] { 0,6 })
            for (int i = 0; i <= 36; ++i)
            {
                var p = Vector3.Lerp(Switchyard.Spawn+Vector3.up*1.6f,Switchyard.Pitch(index).position+Vector3.up,i/36f);
                Assert.That(world.Solid(p),Is.False,$"Sight line blocked at {p}");
            }
            for (int i = 0; i < 28; ++i)
            {
                float y = 5.25f+.25f*i;
                var p = new Vector3(-2.5f,y,-19.25f-.5f*i);
                Assert.That(world.Sample(p+Vector3.up*2,2.5f,out var stair));
                Assert.That(stair.Point.y,Is.EqualTo(y),$"Upper stair {i}");
                for (int h = 1; h <= 7; ++h)
                    Assert.That(world.Solid(p+Vector3.up*(h*.25f)),Is.False,$"Upper stair {i}");
            }
            for (int i = 0; i < 20; ++i)
            {
                float y = 4.75f-.25f*i;
                var p = new Vector3(-5,y,-10.75f+.5f*i);
                Assert.That(world.Sample(p+Vector3.up*2,2.5f,out var stair));
                Assert.That(stair.Point.y,Is.EqualTo(y),$"Lower stair {i}");
            }
            Assert.That(world.Wind(Switchyard.Spawn+Vector3.up,1).magnitude,
                Is.LessThan(world.Wind(new Vector3(0,1,42),1).magnitude));
        }
    }
}
