using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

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
            Assert.That(new Forge().Solid(Forge.Face+Vector3.forward*3),Is.True);
            Assert.That(Sounding.Flow(Sounding.Ledge,81).z,Is.LessThan(Sounding.Flow(Sounding.Ledge,243).z-3));
        }

        [Test]
        public void Forge_SleepsOpensSealsAndReleasesOnReturn()
        {
            var gate=new Forge();
            var empty=System.Array.Empty<MotorPool>();
            void WaitAt(float z,int ticks)
            {
                for(int i=0;i<ticks;i++) gate.Step(Forge.Spine(z),empty);
            }
            var centre=Forge.Spine(1338);
            WaitAt(1260,240);
            Assert.That(gate.Aperture,Is.Zero);
            WaitAt(1301,150);
            Assert.That(gate.Aperture,Is.InRange(.15f,.55f));
            WaitAt(1260,300);
            Assert.That(gate.Aperture,Is.Zero,"Retreat without entering");
            WaitAt(1301,380);
            Assert.That(gate.Solid(centre,3,3),Is.False);
            Assert.That(gate.Solid(centre+Vector3.up*14,1,1),Is.True);
            WaitAt(1360,174);
            Assert.That(gate.Sealed && gate.Solid(centre),Is.True);
            WaitAt(1343,9);
            Assert.That(gate.Sealed,Is.True,"Touching the inner lip cannot interrupt the seal");
            WaitAt(1390,240);
            Assert.That(gate.Sealed,Is.True);
            WaitAt(1350,200);
            Assert.That(gate.Returning && !gate.Solid(centre,3,3),Is.True);
            WaitAt(1260,300);
            Assert.That(gate.Swallowed || gate.Returning,Is.False);
            Assert.That(gate.Aperture,Is.Zero);
        }

        [Test]
        public void Forge_HullInTheTeethPreventsClosingOnTheDriver()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            var rig=s.Rides[GarageDesigns.Lantern];
            var centre=Forge.Spine(1338);
            Assert.That(w.Trace(Forge.Spine(1330),Vector3.forward,8,out _),Is.True);
            for(int i=0;i<400;i++) s.Maw.Step(Forge.Spine(1300),s.Rides);
            Assert.That(w.Trace(Forge.Spine(1330),Vector3.forward,8,out _),Is.False);
            rig.Place(new Pose(centre,Quaternion.identity));
            for(int i=0;i<240;i++) s.Maw.Step(Forge.Spine(1370),s.Rides);
            Assert.That(s.Maw.Aperture,Is.EqualTo(1));
            rig.Place(new Pose(Forge.Spine(1370),Quaternion.identity));
            for(int i=0;i<240;i++) s.Maw.Step(Forge.Spine(1370),s.Rides);
            Assert.That(s.Maw.Sealed,Is.True);
        }

        [Test]
        public void Forge_ImportedBiteFollowsTheSimulationAndCarriesTheLight()
        {
            var head=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/App/Drywake/Forge.dwmodel").transform;
            foreach(int side in new[]{-1,1})
            {
                Assert.That(head.Find("gill"+side),Is.Not.Null);
                for(int i=0;i<4;i++) Assert.That(head.Find("iris"+side+"_"+i),Is.Not.Null);
                var jaw=head.Find(side==1?"upper":"lower");
                Assert.That(jaw.localPosition,Is.EqualTo(Vector3.zero));
                var mesh=jaw.GetComponent<MeshFilter>().sharedMesh;
                var colors=mesh.colors32;
                Assert.That(System.Array.Exists(colors,c=>c.a==10),Is.True);
                Assert.That(System.Array.Exists(colors,c=>c.a==11),Is.True);
                // The recipe is facing -Y. The lake rotates its import 180 degrees.
                var tips=mesh.vertices;
                for(int j=-16;j<=16;j++)
                {
                    var tip=new Vector2(-j*Forge.Pitch,Forge.Seam(j)-Forge.Y-side*Forge.Bite(j));
                    Assert.That(System.Array.Exists(tips,v=>Mathf.Abs(v.x-tip.x)<1.7f &&
                        Mathf.Abs(v.y-tip.y)<.11f && v.z> -4),Is.True,"Missing tooth "+side+"/"+j);
                }
            }
            for(int i=0;i<13;i++) Assert.That(head.Find("carapace/vent"+i),Is.Not.Null);
        }

        [Test]
        public void Forge_LakeBedClearsTheBellyIncludingTheLastFold()
        {
            for(int r=0;r<Forge.Rows-1;r++)
                for(int j=-Forge.Half;j<=Forge.Half;j++)
                {
                    var c=Forge.At(r,j);
                    if(!c.Hollow) continue;
                    float x=Forge.X+j*Forge.Pitch;
                    float z=Forge.Throat+2*r;
                    for(int i=0;i<=2;i+=2)
                        if(Sand.Bed(x,z+i)>c.Floor-1)
                            Assert.Fail("Lake bed penetrates stomach at "+x+", "+(z+i));
                }
        }

        [Test]
        public void Forge_CanSwimUnderAndAroundEachSwallowedWreck()
        {
            var gate=new Forge();
            for(int i=0;i<Forge.Finds/3;i++)
            {
                Assert.That(gate.Solid(Forge.Wreck(i)),Is.True);
                Assert.That(gate.Solid(Forge.Wreck(i)-Vector3.up*3,.4f,.87f),Is.False);
                for(int j=-4;j<=4;j++)
                    Assert.That(gate.Solid(Forge.Drift(i)+new Vector3(j,-2,0),.4f,.87f),Is.False);
            }
        }

        [Test]
        public void Forge_FourSitesReachableEachRecoveryCountsOnlyOncePerSession()
        {
            using var w=new Valley(DrywakeFittingTests.ReadDesigns());
            var s=w.Sim;
            for(int z=1345;z<1443;z++) Assert.That(w.Free(Forge.Spine(z)),Is.True,"z="+z);
            for(int i=0;i<Forge.Finds;i++)
            {
                var p=Forge.Find(i);
                Assert.That(w.Free(p),Is.True,"find "+i);
                s.Diver.Position=p;
                s.Diver.Velocity=Vector3.zero;
                w.Step(default);
                Assert.That(s.Maw.Nearest,Is.EqualTo(i));
                w.Step(new DriveInput{Interact=true});
                Assert.That(s.Maw.Owned(i),Is.True);
                Assert.That(s.Maw.Count,Is.EqualTo(i+1));
            }
            Assert.That(s.Maw.Nearest,Is.EqualTo(-1));
            s.LakeVisit();
            Assert.That(s.Colours,Is.EqualTo(0xf0));
            Assert.That(s.Maw.Surge,Is.EqualTo(1.2f).Within(.001f));
            s.Diver.Position=Forge.Find(0);
            w.Step(default);
            Assert.That(s.Maw.Nearest,Is.EqualTo(-1));
            w.Step(new DriveInput{Interact=true});
            Assert.That(s.Maw.Count,Is.EqualTo(12));
            s.LakeVisit();
            var ride=s.Rides[GarageDesigns.Lantern];
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(s.TryBoard(new SeatRequest(s.Tick,s.Tick,new Game.Core.Components.PersistentId(1),ride,seat),ride,seat));
            for(int paint=4;paint<=7;paint++)
            {
                w.Step(new DriveInput{Paint=true});
                Assert.That(ride.Enamel,Is.EqualTo(paint));
            }
            w.Step(new DriveInput{Recovery=3});
            Assert.That(ride.Enamel,Is.EqualTo(7));
            w.Step(new DriveInput{Paint=true});
            Assert.That(ride.Enamel,Is.Zero);
            Assert.That(new Forge().Count,Is.Zero);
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
