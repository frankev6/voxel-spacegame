using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public class DrywakePilotTests
    {
        [Test]
        public void SimultaneousRequestsHaveStableOrderAndStaleTargetsFail()
        {
            using var ride=DrywakeHandlingTests.Create(0);
            var seat=ride.Parts.Find(p=>GarageDesigns.IsSeat(p.Type) && GarageDesigns.Driver(p));
            var a=new SeatRequest(16,2,new PersistentId(1),ride,seat);
            var b=new SeatRequest(16,1,new PersistentId(2),ride,seat);
            Assert.IsTrue(SeatRequest.Earlier(a,b));
            Assert.IsFalse(SeatRequest.Earlier(b,a));
            Assert.IsTrue(a.Valid(16,ride,seat));
            Assert.IsFalse(a.Valid(17,ride,seat));
            ride.Restore();
            Assert.IsFalse(a.Valid(16,ride,seat));
        }

        [Test]
        public void MovingSeatIncludesAngularMotion()
        {
            using var ride=DrywakeHandlingTests.Create(9);
            ride.Body.Velocity=new Vector3(1,2,12);
            ride.Body.AngularVelocity=Vector3.up;
            Assert.That(ride.VelocityAt(ride.Centre+Vector3.right*3),Is.EqualTo(new Vector3(1,2,9)));
        }

        [Test]
        public void HeldControlsSurviveCatchUpWhileEdgesFireOnce()
        {
            var input=new DriveInput { Jump=true, JumpEdge=true, Interact=true, Throttle=.5f };
            input.Consume();
            Assert.That(input.Jump && !input.JumpEdge && !input.Interact && input.Throttle==.5f);
        }
    }
}
