using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakePlaygroundTests
    {
        [Test]
        public void Kite_HoldingBoostAfterTheJumpStartsTheRearEngines()
        {
            using var kite=DrywakeHandlingTests.Create(GarageDesigns.Kite);
            var air=new DrywakeHandlingTests.Road {Gap=true};
            DrywakeHandlingTests.Advance(kite,air,1,boost:true);
            Assert.That(kite.Motion.Jumping);
            DrywakeHandlingTests.Advance(kite,air,32,boost:true);
            Assert.That(kite.Motion.Boosting && !kite.Motion.Jumping);
            Assert.That(kite.Motion.JetCharge,Is.LessThan(.98f));
            Assert.That(kite.Body.Velocity.z,Is.GreaterThan(3f));
            Assert.That(kite.Motion.Boost,Is.InRange(.05f,.25f));
        }

        [Test]
        public void RightingKite_CancelsThePulseWithoutRefuellingOrRetriggeringLift()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var kite=valley.Rides[GarageDesigns.Kite];
            valley.Step(default);
            var seat=kite.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),kite,seat),kite,seat));
            valley.Step(new DriveInput {Boost=true});
            Assert.That(kite.Motion.Jumping);
            valley.Step(new DriveInput {Recover=true,Boost=true});
            Assert.That(sim.Message,Does.Contain("Recovered"));
            Assert.That(kite.Motion.Jumping,Is.False);
            Assert.That(kite.Motion.Boost,Is.InRange(.001f,.01f));
        }

        [Test]
        public void Vandal_LocalRestoreOnStepsAndFailedRestoreWithoutGround()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var bike=valley.Rides[GarageDesigns.Vandal];
            var start=new Vector3(27,15.4f,129);
            bike.Place(new Pose(start,Quaternion.Euler(0,180,0)));
            valley.Step(default);
            var driver=bike.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),bike,driver),bike,driver));
            valley.Step(new DriveInput { Recovery=3 });
            Assert.That(sim.Seat,Is.Not.SameAs(driver));
            Assert.That((bike.Body.Position-start).magnitude,Is.LessThan(1.5f));
            for (int i=0;i<60;i++) valley.Step(new DriveInput {Brake=true});
            Assert.That(bike.Motion.Grounded);
            Assert.That(bike.Body.Position.y,Is.GreaterThan(14));
            Assert.That(sim.Exit(false));
            sim.Diver.Position=new Vector3(50,478,50);
            uint before=bike.Revision;
            valley.Step(new DriveInput { Recovery=3 });
            Assert.That(bike.Revision,Is.EqualTo(before));
            Assert.That(sim.Message,Does.Contain("blocked"));
        }

        [Test]
        public void Restore_ObstructionInMissingJetSocket_PreservesDamagedRideAndOccupiedSeat()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var bike=valley.Rides[GarageDesigns.Vandal];
            // A short isolated pad with room for both wheels but no alternate
            // recovery spots. A post occupies only the missing right jet's tip.
            for (int x=-2;x<=2;x++)
            for (int z=-5;z<=5;z++) valley.Rocks.Column(x,z,199,200);
            var pose=new Pose(new Vector3(.125f,100.03f,.375f),Quaternion.identity);
            bike.Place(pose);
            var jet=bike.Parts.Find(p=>p.Type==GarageDesigns.Sprint && p.Center.x>0);
            Assert.That(bike.Strike(bike.Body.Transform(jet.Center),jet.Strength,valley));
            valley.Step(default);
            var seat=bike.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),bike,seat),bike,seat));
            using var stock=new VoxelShape();
            bike.PreviewRepair(stock);
            Assert.That(valley.SafePitch(bike,pose,false,out _,stock),"Stock bike fits before the post");
            valley.Rocks.Column(1,-4,200,203);
            Assert.That(valley.SafePitch(bike,pose,false,out _),"Damaged bike still fits beside the post");
            uint before=bike.Revision;
            valley.Step(new DriveInput {Recovery=3});
            Assert.That(sim.Message,Does.Contain("blocked"));
            Assert.That(sim.Active,Is.SameAs(bike));
            Assert.That(sim.Seat,Is.SameAs(seat));
            Assert.That(bike.Revision,Is.EqualTo(before));
            Assert.That(bike.Parts.FindAll(p=>p.Type==GarageDesigns.Sprint).Count,Is.EqualTo(1));
            Assert.That((bike.Body.Position-pose.position).magnitude,Is.LessThan(.1f));
        }

        [TestCase(GarageDesigns.Vandal)]
        [TestCase(GarageDesigns.Keel)]
        public void Jets_FireInFreeFallWithoutThrottle_AndStopWhenReleased(int design)
        {
            using var ride=DrywakeHandlingTests.Create(design);
            var gap=new DrywakeHandlingTests.Road {Gap=true};
            ride.Body.Rotation=Quaternion.Euler(-28f,0,0);
            DrywakeHandlingTests.Advance(ride,gap,30,boost:true);
            Assert.That(ride.Motion.Boosting && !ride.Motion.Grounded);
            Assert.That(ride.Body.Velocity.z,Is.GreaterThan(6));
            Assert.That(ride.Body.Velocity.y,Is.GreaterThan(-7));
            Assert.That(ride.Body.AngularVelocity.magnitude,Is.LessThan(.05f));
            float charge=ride.Motion.Boost;
            DrywakeHandlingTests.Advance(ride,gap,8);
            Assert.That(ride.Motion.Boosting,Is.False);
            Assert.That(ride.Motion.Boost,Is.GreaterThan(charge));
        }

        [TestCase(1)]
        [TestCase(30)]
        public void AirControl_ReleasingAndReapplyingLaunchThrottle_PitchesNoseDown(int heldTicks)
        {
            using var bike=DrywakeHandlingTests.Create(GarageDesigns.Vandal);
            var road=new DrywakeHandlingTests.Road();
            var forward=new DriveInput {Throttle=1,AirControl=Vector3.right};
            bike.Motion.Step(bike.Body,forward,road);
            Assert.That(bike.Motion.Grounded);
            road.Gap=true;
            for (int i=0;i<heldTicks;i++) bike.Motion.Step(bike.Body,forward,road);
            Assert.That(Mathf.Abs(bike.Body.AngularVelocity.x),Is.LessThan(.3f));
            // A one-tick release must arm pitch even inside the takeoff grace period.
            bike.Motion.Step(bike.Body,default,road);
            float initial=(bike.Body.Rotation*Vector3.forward).y;
            for (int i=0;i<14;i++) bike.Motion.Step(bike.Body,forward,road);
            Assert.That(Vector3.Dot(bike.Body.AngularVelocity,bike.Body.Rotation*Vector3.right),Is.GreaterThan(.8f));
            Assert.That((bike.Body.Rotation*Vector3.forward).y,Is.LessThan(initial-.1f));
        }

        [Test]
        public void AirControl_CarriesHeldThrottleThenAllowsAllAxesAndCatchesSpin()
        {
            using var bike=DrywakeHandlingTests.Create(GarageDesigns.Vandal);
            var road=new DrywakeHandlingTests.Road();
            var input=new DriveInput {Throttle=1,AirControl=Vector3.right};
            bike.Motion.Step(bike.Body,input,road);
            road.Gap=true;
            for (int i=0;i<30;i++) bike.Motion.Step(bike.Body,input,road);
            Assert.That(Mathf.Abs(bike.Body.AngularVelocity.x),Is.LessThan(.3f));
            foreach (var axis in new[]{Vector3.left,Vector3.up,Vector3.forward})
            {
                for (int i=0;i<14;i++) bike.Motion.Step(bike.Body,new DriveInput {AirControl=axis},road);
                Assert.That(Vector3.Dot(bike.Body.AngularVelocity,bike.Body.Rotation*axis),Is.GreaterThan(.8f));
                DrywakeHandlingTests.Advance(bike,road,30,brake:true);
                Assert.That(bike.Body.AngularVelocity.magnitude,Is.LessThan(.1f));
            }
            Assert.That(bike.Body.Velocity.y,Is.LessThan(-24));
        }

        [Test]
        public void RestoreHere_RebuildsOnlyMyRide_StaysSeatedOrReturnsBesideMyBoots()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            var bike=valley.Rides[GarageDesigns.Vandal];
            var start=new Vector3(122,0,260);
            bike.Place(new Pose(start,Quaternion.identity));
            valley.Step(default);
            var driver=bike.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),bike,driver),bike,driver));
            var engine=bike.Parts.Find(p=>GarageDesigns.IsJet(p.Type));
            Assert.That(bike.Strike(bike.Body.Transform(engine.Center),engine.Strength,valley));
            uint other=valley.Rides[0].Revision;
            valley.Step(new DriveInput { Recovery=3 });
            Assert.That(sim.Active,Is.SameAs(bike));
            Assert.That(sim.Driver && sim.Seat!=driver && bike.Parts.Contains(sim.Seat));
            Assert.That(bike.Parts.FindAll(p=>GarageDesigns.IsJet(p.Type)).Count,Is.EqualTo(2));
            Assert.That((bike.Body.Position-start).magnitude,Is.LessThan(1));
            Assert.That(sim.Exit(false));
            var boots=sim.Diver.Position=new Vector3(-128,.03f,260);
            valley.Step(new DriveInput {Recovery=3});
            Assert.That(sim.OnFoot);
            Assert.That((boots-sim.Diver.Position).magnitude,Is.LessThan(.5f));
            Assert.That((bike.Body.Position-boots).magnitude,Is.InRange(2,15));
            Assert.That(valley.Rides[0].Revision,Is.EqualTo(other));
        }

        [TestCase(GarageDesigns.Vandal)]
        [TestCase(GarageDesigns.Needle)]
        [TestCase(GarageDesigns.Keel)]
        public void Climbs_BothBoreStairsAndBothArchRamps_ReachTheDeckWithNoLostParts(int design)
        {
            using var valley = new Valley(DrywakeFittingTests.ReadDesigns());
            var rig = valley.Rides[design];
            var sim = valley.Sim;
            var failures = new System.Collections.Generic.List<string>();
            Climb(-170,260,90,26.5f,126,22);
            Climb(170,260,-90,26.5f,126,34);
            Climb(-164,65,90,30,139,19);
            Climb(27,201,180,30,135,28);
            Assert.That(failures,Is.Empty,string.Join(" / ",failures));

            void Climb(float x,float z,float yaw,float height,float distance,float speed)
            {
                sim.ReturnHome();
                rig.Restore();
                var start = new Vector3(x,valley.Dunes.Height(x,z)+.08f,z);
                var facing = Quaternion.Euler(0,yaw,0);
                var direction = facing*Vector3.forward;
                rig.Place(new Pose(start,facing));
                rig.Body.Velocity = direction*speed;
                var seat = rig.Parts.Find(GarageDesigns.Driver);
                valley.Step(default);
                var request = new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),rig,seat);
                Assert.That(sim.TryBoard(request,rig,seat));
                uint version=rig.Revision;
                float peak=0;
                for (int i=0;i<900;i++)
                {
                    valley.Step(new DriveInput { Throttle=1 });
                    peak=Mathf.Max(peak,sim.Impact);
                    if (rig.Revision!=version || sim.Active!=rig) break;
                    if (Vector3.Dot(rig.Body.Position-start,direction)>distance &&
                        rig.Body.Position.y>=height-.3f && (rig.Body.Rotation*Vector3.up).y>.7f) return;
                }
                failures.Add($"{start} to {rig.Body.Position}, hit {peak:F1} m/s, yaw {rig.Body.Yaw:F1}, damage {rig.Revision!=version}");
            }
        }

        [TestCase(GarageDesigns.Vandal)]
        [TestCase(GarageDesigns.Needle)]
        public void Braking_BikeBleedsSpeedWithoutSwingingRound(int design)
        {
            using var rig=DrywakeHandlingTests.Create(design);
            var road=new DrywakeHandlingTests.Road();
            rig.Body.Velocity=new Vector3(1.3f,0,36);
            DrywakeHandlingTests.Advance(rig,road,20,1,.7f);
            float start=rig.Body.Yaw;
            float swing=0;
            for (int i=0;i<210;i++)
            {
                DrywakeHandlingTests.Advance(rig,road,1,brake:true);
                swing=Mathf.Max(swing,Mathf.Abs(Mathf.DeltaAngle(start,rig.Body.Yaw)));
            }
            Assert.That(swing,Is.LessThan(31f),$"{rig.Name} turned {swing:F1}, speed {rig.Motion.Speed:F1}");
            Assert.That(rig.Body.Velocity.magnitude,Is.LessThan(1.1f));
            Assert.That((rig.Body.Rotation*Vector3.up).y,Is.GreaterThan(.92f));
        }

        [Test]
        public void OpenTheArchFoot_KeelAndNeedleUseTheSameHoleInOppositeDirections()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            const float line=-13;
            // A level series of cuts from the apron, at the actual tool radius and cooldown.
            // The stock route runs to the east of this pillar.
            var origin=new Vector3(line,1.94f,46);
            Assert.That(valley.Trace(origin,Vector3.forward,38,out _,terrainOnly:true));
            int cuts=0;
            for (int side=-2;side<=2;side++)
            {
                var at=origin+Vector3.right*side*1.14f;
                for (int slice=0;slice<25 && valley.Trace(at,Vector3.forward,38,out _,terrainOnly:true);slice++)
                {
                    valley.Step(new DriveInput {Cut=true,Aim=new Ray(at,Vector3.forward)});
                    Assert.That(valley.RecentCut,Is.Positive);
                    for (int k=1;k<12;k++) valley.Step(default);
                    cuts++;
                }
                Assert.That(valley.Trace(at,Vector3.forward,38,out _,terrainOnly:true),Is.False);
            }
            Assert.That(cuts,Is.Positive);
            Assert.That(valley.Rocks.Solid(new Vector3(line,10,65)), "lost the arch overhead");
            Cross(GarageDesigns.Keel,1,42,85);
            Cross(GarageDesigns.Needle,-1,89,46);

            void Cross(int design, int direction, float start, float end)
            {
                sim.ReturnHome();
                var ride=sim.Rides[design];
                var pose=new Vector3(line,valley.Dunes.Height(line,start)+.05f,start);
                ride.Place(new Pose(pose,Quaternion.Euler(0,direction>0?0:180,0)));
                valley.Step(default);
                var driver=ride.Parts.Find(GarageDesigns.Driver);
                Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),ride,driver),ride,driver));
                for (int i=0;i<360 && (end-ride.Body.Position.z)*direction>0;i++)
                {
                    var heading=Mathf.DeltaAngle(ride.Body.Yaw,direction>0?0:180);
                    var steer=.055f*heading-.24f*direction*(ride.Body.Position.x-line);
                    valley.Step(new DriveInput {Throttle=.76f,Steer=Mathf.Clamp(steer,-1,1)});
                    Assert.That(sim.Active,Is.SameAs(ride));
                    if (ride.Body.Position.z>55 && ride.Body.Position.z<76)
                        Assert.That(Mathf.Abs(ride.Body.Position.x-line),Is.LessThan(2.5f),ride.Name);
                }
                Assert.That((ride.Body.Position.z-end)*direction,Is.GreaterThanOrEqualTo(0),
                    $"{ride.Name} stopped at {ride.Body.Position} after {cuts} cuts");
                // Clear the far apron for the second approach. Keep all terrain edits.
                for (int i=0;i<26;i++) valley.Step(new DriveInput {Throttle=.6f});
                Assert.That(sim.Exit(false));
            }
        }

        [Test]
        public void DifferentPresentationRatesPreserveInputAndAirborneMomentum()
        {
            var plans=DrywakeFittingTests.ReadDesigns();
            (Vector3,Vector3,Vector3,uint) Run(int rate)
            {
                using var world=new Valley(plans);
                var sim=world.Sim;
                var car=sim.Rides[0];
                sim.Diver.Position=new Vector3(2.3f,.04f,0);
                double carry=0;
                for (int frame=0;frame<rate*3;frame++)
                {
                    carry+=60d/rate;
                    while (carry>=1-1e-8)
                    {
                        carry-=1;
                        var input=new DriveInput { Throttle=sim.Tick<155?1:0,Interact=sim.Tick==0 || sim.Tick==155,
                            Aim=new Ray(sim.Diver.Position+Vector3.up*1.55f,Vector3.left) };
                        world.Step(input);
                        if (sim.Tick==1) Assert.That(sim.Active,Is.SameAs(car));
                        if (sim.Tick==156)
                        {
                            Assert.That(sim.OnFoot);
                            Assert.That(sim.Diver.Velocity.z,Is.GreaterThan(8));
                            Assert.That(sim.Diver.Velocity.y,Is.Positive);
                        }
                    }
                }
                Assert.That(sim.Tick,Is.EqualTo(180));
                Assert.That(car.LastInput,Is.EqualTo(155));
                return (car.Body.Position,car.Body.Velocity,sim.Diver.Position,sim.Tick);
            }
            Assert.AreEqual(Run(30),Run(144));
        }

        [Test]
        public void RollingKeel_ExitClearsTheTyreAsItCoastsPastTheDiver()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            var ride=sim.Rides[GarageDesigns.Keel];
            world.Step(default);
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,1,new PersistentId(1),ride,seat),ride,seat));
            ride.Body.Velocity=Vector3.forward*5;
            world.Step(new DriveInput {Interact=true});
            Assert.That(sim.OnFoot);
            Assert.That(ride.Body.Local(sim.Diver.Position).x,Is.GreaterThan(1.75f));
            for (int i=0;i<60;i++)
            {
                Assert.That(world.Free(sim.Diver.Position),Is.True,$"Wheel overlap at tick {sim.Tick}");
                world.Step(default);
            }
            Assert.That(ride.Body.Local(sim.Diver.Position).z,Is.LessThan(-2.5f));
        }

        [Test]
        public void FastKeel_WithRightExitBlocked_KicksAwayFromTheLeftSide()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            var ride=sim.Rides[GarageDesigns.Keel];
            world.Step(default);
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,1,new PersistentId(1),ride,seat),ride,seat));
            for (int z=-1;z<=1;z++) world.Rocks.Column(4,z,0,7);
            ride.Body.Velocity=Vector3.forward*12;
            Assert.That(sim.Exit(false));
            Assert.That(ride.Body.Local(sim.Diver.Position).x,Is.LessThan(-1.75f));
            Assert.That(sim.Diver.Velocity.x,Is.LessThan(-1));
            Assert.That(sim.Diver.Velocity.y,Is.Positive);
            Assert.That(world.Free(sim.Diver.Position));
        }

        [Test]
        public void SeatLossEjectsOnceAndRejectsAStaleSameTickHandoff()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            var ride=sim.Rides[0];
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            sim.Step(default);
            var request=new SeatRequest(sim.Tick,1,new PersistentId(1),ride,seat);
            Assert.IsTrue(sim.TryBoard(request,ride,seat));
            Assert.IsTrue(ride.Change(ride.Revision,seat,null,world));
            world.Step(default);
            Assert.IsTrue(sim.OnFoot && world.Free(sim.Diver.Position));
            Assert.IsFalse(sim.TryBoard(request,ride,seat));
            var other=sim.Rides[1];
            var chair=other.Parts.Find(GarageDesigns.Driver);
            Assert.IsFalse(sim.TryBoard(new SeatRequest(sim.Tick,2,new PersistentId(1),other,chair),other,chair));
            sim.ReturnHome();
            Assert.IsFalse(ride.Parts.Contains(seat));
            Assert.IsTrue(other.Parts.Contains(chair));
        }

        [Test]
        public void PackBurnEndsAndSafeGroundRechargesWithoutResettingTheYard()
        {
            using var world=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=world.Sim;
            sim.Diver.Position=new Vector3(0,.02f,32);
            for (int i=0;i<10;i++) world.Step(default);
            Assert.That(sim.DiverGrounded);
            for (int i=0;i<203;i++)
            {
                world.Step(new DriveInput { Jump=true,JumpEdge=i==0 });
                if (i==3) Assert.That(!sim.Flying && !sim.DiverGrounded);
                if (i==24) Assert.That(sim.Flying && sim.Fuel<1);
            }
            Assert.IsFalse(sim.Flying);
            Assert.That(sim.Fuel,Is.Zero);
            for (int i=0;i<310;i++) world.Step(default);
            Assert.That(sim.DiverGrounded);
            Assert.That(sim.Fuel,Is.EqualTo(1));
            Assert.That(sim.Diver.Position.z,Is.EqualTo(32).Within(.5f));
        }
    }
}
