using Game.App.Drywake;
using NUnit.Framework;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeExhaustTests
    {
        static Fitting Jet(int type=GarageDesigns.Sprint) => new Fitting(type,default,default);

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(144)]
        public void PackAndThrustersGrowAndCoolAtTheSameRealTimeRate(int fps)
        {
            var plumes=new TurbineTrail.Plumes();
            var part=Jet();
            float dt=1f/fps, prior=0;
            int frame=0;
            while (prior<1 && frame<fps)
            {
                plumes.Begin(dt,true);
                float next=plumes.Pressure(part,true);
                Assert.That(next,Is.EqualTo(plumes.Pack));
                Assert.That(next-prior,Is.InRange(.000001f,.5f));
                prior=next;
                frame++;
            }
            Assert.That(prior,Is.EqualTo(1));
            Assert.That(frame*dt,Is.InRange(.1f,.106f+dt));
            frame=0;
            while (prior>0 && frame<fps)
            {
                plumes.Begin(dt,false);
                float next=plumes.Pressure(part,false);
                Assert.That(next,Is.EqualTo(plumes.Pack));
                Assert.That(prior-next,Is.InRange(.000001f,.31f));
                prior=next;
                frame++;
            }
            Assert.That(prior,Is.Zero);
            Assert.That(frame*dt,Is.InRange(.16f,.166f+dt));
        }

        [Test]
        public void PackAfterglowDoesNotJumpBackToTheSwitchyard()
        {
            var plumes=new TurbineTrail.Plumes();
            var position=UnityEngine.Vector3.forward*160;
            for (int i=0;i<6;i++) plumes.Begin(1f/30,true,position);
            plumes.Begin(1f/30,false,position+UnityEngine.Vector3.forward*3);
            Assert.That(plumes.Pack,Is.GreaterThan(.8f));
            plumes.Begin(1f/30,false,Switchyard.Spawn);
            Assert.That(plumes.Pack,Is.Zero);
        }

        [Test]
        public void RetapReversesDecayWithoutAFlashEvenAfterAHitch()
        {
            var plumes=new TurbineTrail.Plumes();
            var part=Jet(GarageDesigns.Jet);
            plumes.Begin(.2f,true);
            var start=plumes.Pressure(part,true);
            Assert.That(start,Is.InRange(.15f,.5f));
            plumes.Begin(.016f,false);
            var falling=plumes.Pressure(part,false);
            Assert.That(falling,Is.InRange(.01f,start));
            plumes.Begin(0,false);
            Assert.That(plumes.Pressure(part,false),Is.EqualTo(falling));
            plumes.Begin(.016f,true);
            Assert.That(plumes.Pressure(part,true),Is.InRange(start,.75f));
        }

        [Test]
        public void JumpJetCanCoolBesideIgnitingJetAndDamagedOrReplacedPartsStayDark()
        {
            var plumes=new TurbineTrail.Plumes();
            var jumpJet=Jet(GarageDesigns.JumpJet);
            var rear=Jet();
            for (int i=0;i<8;i++)
            {
                plumes.Begin(1f/60,false);
                plumes.Pressure(jumpJet,true);
                Assert.That(plumes.Pressure(rear,false),Is.Zero);
            }
            plumes.Begin(1f/60,false);
            Assert.That(plumes.Pressure(rear,true),Is.InRange(.01f,.2f));
            Assert.That(plumes.Pressure(jumpJet,false),Is.InRange(.8f,.999f));
            Assert.That(plumes.Pack,Is.Zero);
            rear.Health=0;
            plumes.Begin(1f/60,false);
            Assert.That(plumes.Pressure(rear,true),Is.Zero);
            Assert.That(plumes.Pressure(Jet(GarageDesigns.JumpJet),false),Is.Zero);
            plumes.Begin(1f/60,false);
            Assert.That(plumes.Cooling,Is.False);
        }
    }
}
