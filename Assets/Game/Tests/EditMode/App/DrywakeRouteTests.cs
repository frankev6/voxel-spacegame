using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeRouteTests
    {
        [Test]
        public void Rim_FourSides_AreContinuousAndClearAtHaulerHeight()
        {
            using var dunes = new Sand();
            using var world = new Badlands(sand:dunes);
            world.Populate();
            for (int side = -1; side <= 1; side += 2)
            for (int i = -790; i <= 790; i += 5)
            {
                Clear(i,790*side);
                Clear(790*side,i);
            }

            void Clear(int x,int z)
            {
                float y = dunes.Height(x,z);
                var top = new Vector3(x,y+9,z);
                if (!world.Sample(top,10,out var hit) || Mathf.Abs(hit.Point.y-y)>.03f || hit.Normal.y<.7f)
                    Assert.Fail($"Blocked outside lane at {top}");
                if (world.Solid(top)) Assert.Fail($"Low headroom at {top}");
            }
        }

        [Test]
        public void FreightGate_LeavesBothDirectionsClearUnderTheBrokenSoffit()
        {
            using var dunes = new Sand();
            using var world = new Badlands(sand:dunes);
            world.Populate();
            for (int i=-9;i<=9;i++)
            for (int j=-30;j<=30;j++)
            {
                var top=new Vector3(164.25f+.5f*i,7.75f,.25f+.5f*j);
                if (world.Solid(top) || !world.Sample(top,9,out var hit) || hit.Point.y>.15f)
                    Assert.Fail($"Hauler lane blocked at {top}");
            }
            Assert.That(world.Solid(new Vector3(164.25f,11,.25f)),Is.True);
        }

        [Test]
        public void Cut_HighRoadAndLowRoad_CrossWithoutFillingTheGap()
        {
            using var world = new Badlands();
            world.Populate();
            var above = new Vector3(Basin.Gorge(-380),50,-380);
            Assert.That(world.Sample(above,8,out var high));
            Assert.That(high.Point.y,Is.EqualTo(45));
            Assert.That(world.Sample(above-Vector3.up*22,80,out var low));
            Assert.That(low.Point.y,Is.LessThan(-20));
            Assert.That(world.Sample(new Vector3(Basin.Gorge(-277),0,-277),9,out _),Is.False);
            Assert.That(world.Sample(new Vector3(0,35,65),7,out var shelf));
            Assert.That(shelf.Point.y,Is.EqualTo(30));
            Assert.That(world.Sample(new Vector3(0,6,65),10,out var road));
            Assert.That(road.Point.y,Is.LessThan(3));
            Assert.That(world.Wind(new Vector3(0,1,260),3).magnitude,Is.LessThan(1.2f));
            Assert.That(world.Wind(new Vector3(0,1,46),3).magnitude,Is.GreaterThan(1.2f));
        }

        [Test]
        public void EasternMesa_LowerShelves_ReachTheDuneOnTheDownhillFace()
        {
            using var dunes = new Sand();
            using var world = new Badlands(sand:dunes);
            world.Populate();
            float ledge = Sand.Bed(348,261)+6;
            int columns = 0;
            for (float x = 325.25f; x < 342; x += .5f)
            for (float z = 220.25f; z < 302; z += .5f)
            {
                float bottom = dunes.Height(x,z);
                if (bottom+3 > ledge || !world.Solid(new Vector3(x,ledge,z))) continue;
                columns++;
                for (float y = bottom+.25f; y < ledge; y += .5f)
                    if (!world.Solid(new Vector3(x,y,z)))
                        Assert.Fail($"Disconnected mesa foot at ({x}, {y}, {z})");
            }
            Assert.That(columns,Is.GreaterThan(100));
        }

        [Test]
        public void StageBreak_LastStanchion_EmitsBoundedChunksAndPermitsRebuild()
        {
            using var world = new Badlands();
            for (int x = 0; x < 80; ++x)
            for (int z = 0; z < 4; ++z)
                world.Column(200+x,z,6,8);
            world.Column(200,0,0,6);
            int chunks = 0;
            world.Detached = (p,size) =>
            {
                Assert.That(size.x,Is.InRange(.5f,2));
                Assert.That(size.z,Is.InRange(.5f,2));
                chunks++;
            };
            var cut = new Vector3(100.25f,2.75f,.25f);
            Assert.That(world.Edit(cut,-1));
            Assert.That(chunks,Is.InRange(1,12));
            Assert.That(world.Solid(cut),Is.False);
            Assert.That(world.Edit(cut,0));
            Assert.That(world.Solid(cut));
            Assert.That(world.Sample(cut+Vector3.up,1,out var repaired));
            Assert.That(repaired.Point.y,Is.EqualTo(3));
        }

        [Test]
        public void Lighting_DaySunsetAndNight_UseOneContinuousCycle()
        {
            Assert.That(DayCycle.Weights(0).x,Is.Zero);
            Assert.That(DayCycle.Weights(.229f).y,Is.GreaterThan(.99f));
            Assert.That(DayCycle.Weights(.5f).x,Is.EqualTo(1));
            Assert.That(DayCycle.Weights(1),Is.EqualTo(DayCycle.Weights(0)));
        }
    }
}
