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
        public void Pack_SubmergedThrustFollowsGazeAndReleaseStopsTheJet()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            s.Diver.Position=new Vector3(110,-48,1050);
            for(int i=0;i<32;i++) w.Step(new DriveInput{Boost=true,Pitch=32});
            Assert.That(s.PackFlow.z,Is.GreaterThan(.8f));
            Assert.That(s.Diver.Velocity.y,Is.LessThan(-7));
            w.Step(default);
            Assert.That(s.PackFlow,Is.EqualTo(Vector3.zero));
            for(int i=0;i<24;i++) w.Step(new DriveInput{Jump=true});
            Assert.That(s.Diver.Velocity.y,Is.GreaterThan(8));
            Assert.That(s.PackFlow,Is.EqualTo(Vector3.up));
            s.LakeVisit();
            Assert.That(s.PackFlow,Is.EqualTo(Vector3.zero));
            Assert.That(s.Swimming,Is.False);
        }

        [Test]
        public void Screws_BoostFromRestBrakingAndRemovalAgreeWithTheOutlets()
        {
            var parts=Sounding.Tender();
            var screw=parts.Find(p=>p.Type==GarageDesigns.Screw);
            var water=new Hydrostat();
            water.Refit(parts);
            var body=new DriveBody{Position=new Vector3(110,-31,1000)};
            water.Sample(body);
            var input=new DriveInput{Boost=true};
            for(uint i=0;i<32;i++) water.Apply(body,1100,input,i,1f/60);
            Assert.That(water.Jetting,Is.True);
            Assert.That(body.Velocity.z,Is.GreaterThan(9));
            Assert.That(water.ScrewDrive(screw),Is.EqualTo(1));
            water.Apply(body,1100,new DriveInput{Boost=true,Brake=true},33,1f/60);
            Assert.That(water.Jetting,Is.False);
            Assert.That(water.ScrewDrive(screw),Is.Zero);
            foreach(var part in parts) if(part.Type==GarageDesigns.Screw) part.Health=0;
            water.Refit(parts);
            body.Velocity=Vector3.zero;
            water.Apply(body,1100,input,34,1f/60);
            Assert.That(water.Jetting || water.Powered,Is.False);
            Assert.That(Mathf.Abs(body.Velocity.z),Is.LessThan(.02f));
        }

        [Test]
        public void FittedJet_SubmergedBoostUsesChargeAndDoesNotFireWhileBraking()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=w.Sim.Rides[GarageDesigns.Keel];
            Assert.That(ride.Motion.HasThrust,Is.True);
            ride.Place(new Pose(new Vector3(110,-32,1043),Quaternion.identity));
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            w.Step(default);
            var s=w.Sim;
            Assert.That(s.TryBoard(new SeatRequest(s.Tick,s.Tick,new Game.Core.Components.PersistentId(1),ride,seat),ride,seat),Is.True);
            for(int i=0;i<23;i++) w.Step(new DriveInput{Boost=true});
            Assert.That(ride.Motion.Water.Wet && ride.Motion.Boosting,Is.True);
            Assert.That(ride.Motion.JetCharge,Is.LessThan(.94f));
            Assert.That(ride.Body.Velocity.z,Is.GreaterThan(2));
            w.Step(new DriveInput{Boost=true,Brake=true});
            Assert.That(ride.Motion.Boosting,Is.False);
        }

        [Test]
        public void Forge_RedLightAndCurrentStayInTheLowerVault()
        {
            Assert.That(Sounding.Proximity(Sounding.Mouth),Is.Zero);
            Assert.That(Sounding.Proximity(Sounding.Heart+Vector3.up*137),Is.Zero);
            Assert.That(Sounding.Proximity(Sounding.Ledge),Is.GreaterThan(.94f));
            var v=Vector3.forward*38;
            Sounding.Deflect(Sounding.Heart+Vector3.back*48,ref v);
            Assert.That(v.z,Is.LessThan(0));
            Assert.That(Sounding.Flow(Sounding.Ledge,81).z,Is.LessThan(Sounding.Flow(Sounding.Ledge,243).z-3));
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
