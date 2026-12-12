using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeCameraTests
    {
        const float Dt=1f/60;

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void BackingUpSweepsOnceEvenWhenTheTyresWanderEitherSideOf180(int fps)
        {
            var camera=new ChaseHeading();
            camera.Reset(0);
            float yaw=0, arc=0;
            for (int i=0;i<fps/2;i++)
            {
                var drift=new Vector3((i%2==0?.04f:-.04f),0,-8);
                float next=camera.Advance(0,drift,false,false,1f/fps);
                float turn=Mathf.Abs(Mathf.DeltaAngle(yaw,next));
                Assert.That(turn,Is.LessThan(700f/fps));
                arc+=turn;
                yaw=next;
            }
            Assert.That(Mathf.Abs(yaw),Is.GreaterThan(172));
            Assert.That(arc,Is.LessThan(183));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void JTurnKeepsTheSameRoadInSightWhileTheNoseComesAround(int side)
        {
            var camera=new ChaseHeading();
            camera.Reset(0);
            for (int i=0;i<60;i++) camera.Advance(0,Vector3.back*11,false,false,Dt);
            for (int i=0;i<=36;i++)
            {
                var velocity=i==18 ? Vector3.zero : Vector3.back*11;
                float yaw=camera.Advance(side*i*5,velocity,false,false,Dt);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw,180)),Is.LessThan(1));
            }
        }

        [Test]
        public void StopAndMomentaryReboundKeepTheLastCourseUntilDrivingForward()
        {
            var camera=new ChaseHeading();
            camera.Reset(0);
            for (int i=0;i<60;i++) camera.Advance(0,Vector3.back*6,false,false,Dt);
            float yaw=0;
            for (int i=0;i<45;i++)
            {
                float crawl=i%5<2 ? 2f : -.6f;
                yaw=camera.Advance(0,Vector3.forward*crawl,false,false,Dt);
                Assert.That(Mathf.Abs(yaw),Is.GreaterThan(179));
            }
            for (int i=0;i<30;i++) yaw=camera.Advance(0,Vector3.forward*6,false,false,Dt);
            Assert.That(Mathf.Abs(yaw),Is.LessThan(6));
        }

        [Test]
        public void ReducedMotionEasesLongerAndKeepsTheCabinFacingForward()
        {
            var camera=new ChaseHeading();
            camera.Reset(0);
            float yaw=0;
            for (int i=0;i<30;i++) yaw=camera.Advance(0,Vector3.back*9,false,true,Dt);
            Assert.That(Mathf.Abs(yaw),Is.InRange(100f,150f));
            for (int i=0;i<30;i++) yaw=camera.Advance(0,Vector3.back*9,false,true,Dt);
            Assert.That(Mathf.Abs(yaw),Is.GreaterThan(175));
            Assert.That(camera.Upright,Is.EqualTo(0));
            camera.Reset(-42);
            Assert.That(camera.Advance(-42,Vector3.zero,false,true,Dt),Is.EqualTo(-42).Within(.01));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void BridgeMiss_LooksIntoTheDropAndEasesOutOnTouchdown(int fps)
        {
            var camera=new ChaseHeading();
            camera.Reset(90);
            float dt=1f/fps;
            for (int i=0;i<fps;i++) camera.Advance(90,new Vector3(27,-12,0),true,false,dt);
            Assert.That(camera.Drop,Is.Zero,"Keep the horizon over ordinary jumps");
            for (int i=0;i<fps/2;i++) camera.Advance(90,new Vector3(4,-i*dt*19.1f,0),true,false,dt);
            Assert.That(camera.Drop,Is.GreaterThan(.86f));
            Assert.That(camera.Advance(90,Vector3.zero,false,false,dt),Is.EqualTo(90).Within(.01));
            Assert.That(camera.Drop,Is.GreaterThan(.65f));
            for (int i=0;i<fps;i++) camera.Advance(90,Vector3.right*3,false,false,dt);
            Assert.That(camera.Drop,Is.LessThan(.01f));
            camera.Reset(0);
            Assert.That(camera.Drop,Is.Zero);
        }

        [Test]
        public void AFlipOrVerticalApexDoesNotOrbitAwayFromTheLanding()
        {
            var camera=new ChaseHeading();
            camera.Reset(90);
            for (int i=0;i<60;i++)
            {
                var velocity=i<20 ? Vector3.right*25 : Vector3.down*12;
                float yaw=camera.Advance(i*6,velocity,true,false,Dt);
                Assert.That(yaw,Is.EqualTo(90).Within(.01));
            }
        }
    }
}
