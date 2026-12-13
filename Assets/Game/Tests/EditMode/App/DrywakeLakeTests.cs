using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeLakeTests
    {
        [Test]
        public void Lake_SwimmerCanEnterAndLeaveTheVault()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            Assert.That(Sand.Bed(110,1350),Is.LessThan(-150));
            Assert.That(w.Rocks.Solid(new Vector3(Sounding.Channel(1120),-50,1120)),Is.True);
            for(int z=1060;z<1330;z++) Assert.That(w.Free(new Vector3(Sounding.Channel(z),-90,z)),Is.True,"z="+z);
            s.Diver.Position=new Vector3(110,-90,1244);
            for(int i=0;i<340;i++) w.Step(new DriveInput{Throttle=1,Boost=true});
            Assert.That(s.Swimming && s.WakePhase>0,Is.True,s.Diver.Position.ToString());
            var start=s.Diver.Position;
            for(int i=0;i<330;i++) w.Step(new DriveInput{Throttle=-1,Boost=true});
            Assert.That(s.Diver.Position.z,Is.LessThan(start.z-34));
            s.Diver.Position=new Vector3(110,-60,1052);
            for(int i=0;i<400;i++) w.Step(new DriveInput{Jump=true,Boost=true});
            Assert.That(s.Diver.Position.y,Is.GreaterThan(-2));
            Assert.That(Sounding.Flow(start,0),Is.Not.EqualTo(Sounding.Flow(start,150)));
        }

        [Test]
        public void Lake_ExcavationChangesTheCeilingAndDeepBed()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var ceiling=new Vector3(Sounding.Channel(1120),-50,1120);
            var floor=new Vector3(110,w.Dunes.Height(110,1350)-1,1350);
            Assert.That(floor.y,Is.LessThan(-150));
            foreach(var point in new[]{ceiling,floor})
            {
                Assert.That(w.Rocks.Solid(point),Is.True,point.ToString());
                Assert.That(w.Rocks.Cut(point,1.2f),Is.Positive);
                Assert.That(w.Rocks.Solid(point),Is.False,point.ToString());
                Assert.That(w.Rocks.Cut(point,1.2f),Is.Zero);
            }
        }

        [Test]
        public void Lake_AudioEntersAndSettlesBackToDry()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            var sound=new LakeSound();
            const float dt=1f/48000;
            sound.Follow(s,false);
            Assert.That(sound.Mix(.25f,0,dt),Is.EqualTo(.25f));
            s.Diver.Position=Sounding.Heart;
            for(int i=0;i<170;i++) w.Step(default);
            sound.Follow(s,false);
            float peak=0;
            for(int i=0;i<48000;i++)
            {
                float sample=sound.Mix(0,0,dt);
                if(float.IsNaN(sample) || float.IsInfinity(sample)) Assert.Fail("Invalid sample");
                peak=Mathf.Max(peak,Mathf.Abs(sample));
            }
            Assert.That(peak,Is.InRange(.04f,1f));
            sound.Follow(s,true);
            for(int i=0;i<60000;i++) sound.Mix(0,0,dt);
            Assert.That(sound.Mix(0,0,dt),Is.EqualTo(0).Within(.0001f));
        }

        [Test]
        public void Lantern_ReturnsFromDepthAndDrivesOutOnWheels()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            var boat=s.Rides[GarageDesigns.Lantern];
            var seat=boat.Parts.Find(GarageDesigns.Driver);
            boat.Place(new Pose(new Vector3(110,-12,930),Quaternion.Euler(0,180,0)));
            w.Step(default);
            var request=new SeatRequest(s.Tick,s.Tick,new Game.Core.Components.PersistentId(1),boat,seat);
            Assert.That(s.TryBoard(request,boat,seat),Is.True);
            for(int i=0;i<320;i++) w.Step(new DriveInput{AirControl=Vector3.up});
            Assert.That(boat.Body.Position.y,Is.GreaterThan(-2),boat.Body.Position.ToString());
            for(int i=0;i<560 && boat.Body.Position.z>842;i++) w.Step(new DriveInput{Throttle=1});
            Assert.That(boat.Body.Position.z,Is.LessThan(844),boat.Body.Position.ToString());
            Assert.That(boat.Motion.Water.Wet,Is.False);
            Assert.That(boat.Motion.Grounded,Is.True);
        }

        [Test]
        public void Refit_UsesSurvivingTanksAndScrews()
        {
            var water=new Hydrostat();
            var parts=Sounding.Tender();
            water.Refit(parts);
            Assert.That(water.Powered && water.Floating(1199),Is.True);
            Assert.That(water.Floating(1201),Is.False);
            parts.Remove(parts.Find(p=>p.Type==GarageDesigns.Trim));
            parts.RemoveAll(p=>p.Type==GarageDesigns.Screw);
            water.Refit(parts);
            Assert.That(water.Powered,Is.False);
            Assert.That(water.Floating(901),Is.False);
            Assert.That(water.Floating(899),Is.True);
        }

        [Test]
        public void Lantern_LaunchDiveHoldAndExit()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            var boat=s.Rides[GarageDesigns.Lantern];
            for(int i=0;i<90;i++) w.Step(default);
            s.LakeVisit();
            var eye=s.Diver.Position+1.56f*Vector3.up;
            var seat=boat.Parts.Find(GarageDesigns.Driver);
            var aim=new Ray(eye,boat.Body.Transform(GarageDesigns.Seat(seat))+Vector3.up*.41f-eye);
            w.Step(new DriveInput{Interact=true,Aim=aim});
            Assert.That(s.Active,Is.SameAs(boat),s.Diver.Position.ToString());
            for(int i=0;i<420 && boat.Body.Position.z<945;i++) w.Step(new DriveInput{Throttle=1});
            Assert.That(boat.Body.Position.z,Is.GreaterThan(907),boat.Body.Position.ToString());
            Assert.That(boat.Motion.Water.Wet,Is.True);
            for(int i=0;i<95;i++) w.Step(new DriveInput{AirControl=Vector3.down,Brake=true});
            Assert.That(boat.Body.Position.y,Is.LessThan(-12),boat.Body.Position.ToString());
            for(int i=0;i<240;i++) w.Step(new DriveInput{Brake=true});
            Assert.That(boat.Body.Velocity.magnitude,Is.LessThan(.85f),boat.Body.Position.ToString());
            w.Step(new DriveInput{Interact=true});
            Assert.That(s.Swimming && s.OnFoot,Is.True);
            Assert.That(w.Free(s.Diver.Position),Is.True);
        }
    }
}
