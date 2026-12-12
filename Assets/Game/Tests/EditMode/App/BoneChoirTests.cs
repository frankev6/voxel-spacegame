using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class BoneChoirTests
    {
        [Test]
        public void Skull_ApproachThroughSnout_HasLaneAndSupportedLandings()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            for (int i=-2;i<=2;i++)
            for (int z=320;z<=455;z++)
            {
                float x=480+i;
                float floor=world.Dunes.Height(x,z);
                var top=new Vector3(x,floor+4,z);
                if (world.Rocks.Solid(top) || !world.Rocks.Sample(top,5,out var hit) ||
                    Mathf.Abs(hit.Point.y-floor)>.02f || hit.Normal.y<.85f)
                    Assert.Fail($"Obstructed drive through the ribs at {top}");
            }
            for (int i=0;i<9;i++) Assert.That(world.Rocks.Solid(BoneChoir.Post(i)));
            foreach (var p in new[]{new Vector3(475,27,409),BoneChoir.Stage,new Vector3(475.5f,33,434),BoneChoir.Shelf})
            {
                Assert.That(world.Free(p+Vector3.up*.04f),Is.True,$"No room for the Diver at {p}");
                Assert.That(world.Rocks.Sample(p+Vector3.up*.1f,.2f,out var hit),Is.True);
                Assert.That(hit.Point.y,Is.EqualTo(p.y).Within(.01f));
                Assert.That(hit.Surface,Is.EqualTo(GroundSurface.Metal));
            }
        }

        [Test]
        public void Intake_StandingOnStage_CutterClearsTheThreeSamples()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var eye=BoneChoir.Stage+1.5f*Vector3.up;
            var plug=BoneChoir.Plug;
            var direction=(plug-eye).normalized;
            for (int i=-1;i<=1;i++)
                Assert.That(world.Rocks.Solid(plug+i*.75f*Vector3.up),Is.True);
            Assert.That(world.Trace(eye,direction,44,out var contact,terrainOnly:true));
            Assert.That(Vector3.Distance(contact,plug),Is.LessThan(1.4f));
            Assert.That(world.Rocks.Cut(contact,2.35f),Is.GreaterThan(0));
            for (int i=-1;i<=1;i++)
                Assert.That(world.Rocks.Solid(plug+i*.75f*Vector3.up),Is.False);
            Assert.That(world.Rocks.Solid(BoneChoir.Shelf-.25f*Vector3.up),Is.True);
        }

        [Test]
        public void Saltback_Adult_SpansTheChannelWithBothKindsOfSignal()
        {
            var mesh=Saltback.Build();
            try
            {
                Assert.That(mesh.bounds.size.x,Is.InRange(63f,70f));
                Assert.That(mesh.bounds.size.z,Is.GreaterThan(34f));
                Assert.That(mesh.bounds.size.y,Is.GreaterThan(18f));
                bool blue=false, warm=false;
                foreach (var c in mesh.colors32)
                {
                    if (c.a!=1) continue;
                    blue|=c.b>c.r;
                    warm|=c.r>c.b;
                }
                Assert.That(blue && warm);
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
