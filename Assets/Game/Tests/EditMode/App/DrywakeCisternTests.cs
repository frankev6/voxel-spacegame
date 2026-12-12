using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeCisternTests
    {
        [Test]
        public void Cistern_WalkFromTheLowerRoadToTheLookoutAndBackWithoutThrust()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=world.Sim;
            s.Diver.Position=new Vector3(-320,.275f,485);
            var path=new[] {new Vector2(-320,485),new Vector2(-320,470),
                new Vector2(-346,470),new Vector2(-346,485),new Vector2(-308,485)};
            for (int i=1;i<path.Length;i++) WalkTo(path[i]);
            Assert.That(s.Diver.Position.y,Is.InRange(24.2f,24.6f));
            for (int i=path.Length-2;i>=0;i--) WalkTo(path[i]);
            Assert.That(s.Diver.Position.y,Is.InRange(.24f,.35f));

            void WalkTo(Vector2 target)
            {
                for (int t=0;t<630;t++)
                {
                    var delta=target-new Vector2(s.Diver.Position.x,s.Diver.Position.z);
                    if (delta.magnitude<.16f) return;
                    var move=Vector2.ClampMagnitude(delta*1.5f,1);
                    world.Step(new DriveInput {Throttle=move.y,Steer=move.x});
                }
                Assert.Fail($"Walk toward {target} stopped at {s.Diver.Position}");
            }
        }
    }
}
