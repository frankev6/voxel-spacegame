using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeWardenTests
    {
        static MotorPool Board(Valley v,int design)
        {
            var s=v.Sim;
            var ride=v.Rides[design];
            ride.Place(new Pose(new Vector3(-175,.08f,260),Quaternion.Euler(0,90,0)));
            v.Step(default);
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.IsTrue(s.TryBoard(new SeatRequest(s.Tick,1,new PersistentId(1),ride,seat),ride,seat));
            return ride;
        }

        static Ray Look(MotorPool ride,Vector3 target)
        {
            var eye=ride.Centre+Vector3.up*3-Vector3.right*7;
            return new Ray(eye,target-eye);
        }

        [TestCase(GarageDesigns.Ballast)]
        [TestCase(GarageDesigns.Kite)]
        [TestCase(GarageDesigns.Splinter)]
        public void Challenge_DriverCanDefeatMovingWardensAndRecall(int design)
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=Board(v,design);
            var f=v.Patrol;
            v.Step(new DriveInput {Aim=Look(ride,ride.Centre+Vector3.right*30+Vector3.up*5), Patrol=true});
            Assert.AreEqual(3,f.Alive);
            var first=f.Wing[0];
            var start=first.Position;
            for(int t=0;t<175;t++)
            {
                v.Step(new DriveInput {Aim=Look(ride,first.Position),Fire=t>=8 && (design!=GarageDesigns.Splinter || t==8)});
                if (design==GarageDesigns.Splinter && t==97)
                {
                    Assert.IsTrue(f.Charging);
                    Assert.AreEqual(100,first.Health);
                }
            }
            Assert.AreNotEqual(start,first.Position);
            Assert.AreEqual(0,first.Health);
            Assert.AreEqual(2,f.Alive);
            v.Step(new DriveInput {Patrol=true});
            Assert.AreEqual(0,f.Alive);
        }

        [Test]
        public void Lance_LagsFastLookAndLosesChargeWithFitting()
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=Board(v,GarageDesigns.Splinter);
            var f=v.Patrol;
            v.Step(new DriveInput {Trigger=true,Aim=new Ray(ride.Centre,Vector3.right)});
            var before=f.Direction;
            v.Step(new DriveInput {Aim=new Ray(ride.Centre,Vector3.forward)});
            Assert.That(Vector3.Angle(before,f.Direction),Is.InRange(.47f,.53f));
            Assert.IsTrue(ride.Strike(ride.Body.Transform(f.Mount.Center),100,v));
            v.Step(default);
            Assert.IsNull(f.Mount);
            Assert.IsFalse(f.Charging);
            v.Step(new DriveInput {Recovery=3});
            Assert.AreEqual(GarageDesigns.Rift,f.Mount.Type);
            Assert.AreEqual(0,f.Age);
        }

        [Test]
        public void Wardens_TelegraphThenDamageAndDisengageOnExit()
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=Board(v,GarageDesigns.Ballast);
            v.Step(new DriveInput {Patrol=true,Aim=new Ray(ride.Centre+Vector3.up*4,Vector3.right)});
            for (int i=0;i<110;i++) v.Step(default);
            Assert.AreEqual(0,v.Patrol.Strikes);
            Assert.That(v.Patrol.Wing[0].Delay,Is.InRange(1,45));
            for (int i=0;i<35;i++) v.Step(default);
            Assert.AreEqual(1,v.Patrol.Strikes);
            Assert.IsTrue(ride.Parts.Exists(p=>p.Health<p.Strength));
            v.Step(new DriveInput {Interact=true,Fire=true});
            Assert.AreEqual(0,v.Patrol.Alive);
            Assert.AreEqual(0,v.Patrol.Fired);
        }

        [Test]
        public void Cover_StopsAnEchoPulseBeforeItReachesTheWarden()
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=Board(v,GarageDesigns.Kite);
            var f=v.Patrol;
            v.Step(new DriveInput {Patrol=true,Aim=Look(ride,ride.Centre+Vector3.right*30+Vector3.up*5)});
            var d=f.Wing[0];
            Assert.AreEqual(100,d.Health);
            // Park a hauler across the sight line after the wing has arrived.
            var wall=v.Rides[GarageDesigns.Breakwater];
            for (int i=0;i<10;i++) v.Step(new DriveInput {Aim=Look(ride,d.Position)});
            var pos=Vector3.Lerp(f.Origin,d.Position,.45f);
            var bogie=wall.Parts.Find(p=>p.Type==GarageDesigns.Bogie);
            wall.Place(new Pose(pos-bogie.Center,Quaternion.identity));
            f.Step(v,new DriveInput {Aim=Look(ride,d.Position),Trigger=true});
            Assert.AreEqual(1,f.Fired);
            Assert.IsNotNull(wall.At(f.End));
            Assert.AreEqual(100,d.Health);
        }

        [Test]
        public void Cycle_DoesNotCancelCommitmentOrRefreshAMount()
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var ride=Board(v,GarageDesigns.Splinter);
            var fork=ride.Parts.Find(p=>p.Type==GarageDesigns.Rift);
            var extra=new Fitting(GarageDesigns.Echo,fork.Min+new Unity.Mathematics.int3(0,2,0),
                GarageDesigns.Size(GarageDesigns.Echo));
            Assert.IsTrue(ride.Change(ride.Revision,null,extra,null));
            v.Step(new DriveInput {Trigger=true});
            v.Step(new DriveInput {CycleMount=1});
            Assert.AreSame(fork,v.Patrol.Mount);
            for (int i=0;i<270;i++) v.Step(default);
            v.Step(new DriveInput {CycleMount=1});
            Assert.AreSame(extra,v.Patrol.Mount);
            v.Step(new DriveInput {CycleMount=-1,Trigger=true});
            Assert.AreSame(fork,v.Patrol.Mount);
            Assert.IsFalse(v.Patrol.Charging);
            Assert.That(v.Patrol.Age,Is.GreaterThan(270));
        }

        [Test]
        public void UnarmedAndOnFoot_InputCannotCallOrFire()
        {
            using var v=new Valley(DrywakeFittingTests.ReadDesigns());
            var input=new DriveInput {Fire=true,Trigger=true,Patrol=true,Aim=new Ray(Vector3.up*9,Vector3.forward)};
            v.Step(input);
            Assert.AreEqual(0,v.Patrol.Alive);
            Board(v,GarageDesigns.Keel);
            v.Step(input);
            Assert.AreEqual(0,v.Patrol.Alive);
            Assert.AreEqual(0,v.Patrol.Fired);
        }
    }
}
