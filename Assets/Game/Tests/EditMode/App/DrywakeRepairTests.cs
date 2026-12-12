using System.Collections.Generic;
using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    [Category("Drywake")]
    public sealed class DrywakeRepairTests
    {
        [Test]
        public void FitOnFoot_LoseIt_RepairBesideMe_ThenPullItForGood()
        {
            var designs=DrywakeFittingTests.ReadDesigns();
            using var valley=new Valley(designs);
            var sim=valley.Sim;
            var car=valley.Rides[GarageDesigns.Keel];
            int stock=car.Parts.Count;
            var eye=new Vector3(2.6f,1.625f,.125f);
            sim.Diver.Position=eye-Vector3.up*1.56f;
            var ray=new Ray(eye,Vector3.left);
            var blocked=valley.Pick(ray,0,0);
            valley.Edit(blocked,1);
            Assert.That(sim.Last,Is.Null);
            var fit=valley.Pick(ray,9,1);
            Assert.That(fit.Issue,Is.Empty);
            valley.Edit(fit,1);
            Assert.That(sim.Last,Is.SameAs(car));
            Assert.That(car.Parts.Count,Is.EqualTo(stock+1));
            var rail=fit.Next;
            float builtMass=car.Shape.Mass;
            car.Coat(1);
            Assert.That(car.Strike(car.Body.Transform(rail.Center),rail.Strength,valley));
            Assert.That(car.At(rail.Min),Is.Null);
            uint other=valley.Rides[1].Revision;
            sim.Diver.Position=new Vector3(-128,.03f,260);
            valley.Step(new DriveInput {Recovery=3});
            Assert.That(sim.OnFoot && car.Enamel==1);
            Assert.That(valley.Rides[1].Revision,Is.EqualTo(other));
            Assert.That(Vector3.Distance(car.Body.Position,sim.Diver.Position),Is.InRange(2,16));
            Assert.That(car.Shape.Mass,Is.EqualTo(builtMass).Within(.01f));
            var repaired=car.At(rail.Min);
            Assert.That(repaired,Is.Not.Null);
            Assert.That(repaired.Type,Is.EqualTo(9));
            Assert.That(repaired.Turn,Is.EqualTo(1));
            Assert.That(repaired.Id,Is.Not.EqualTo(rail.Id));
            Assert.That(repaired.Health,Is.EqualTo(repaired.Strength));

            // A new run using the same library does not inherit a previous driver's build.
            using var fresh=new MotorPool(GarageDesigns.Keel,designs[GarageDesigns.Keel]);
            Assert.That(fresh.Parts.Count,Is.EqualTo(stock));
            Assert.That(fresh.At(rail.Min),Is.Null);
            Assert.That(fresh.Enamel,Is.Zero);
            var pull=valley.Pick(new Ray(car.Body.Transform(eye),car.Body.Rotation*Vector3.left),0,0);
            Assert.That(pull.Prior,Is.SameAs(repaired));
            sim.Diver.Position=car.Body.Transform(eye)-Vector3.up*1.56f;
            valley.Edit(pull,-1);
            Assert.That(car.At(rail.Min),Is.Null);
            valley.Step(new DriveInput {Recovery=3});
            Assert.That(car.At(rail.Min),Is.Null);
            Assert.That(car.Parts.Count,Is.EqualTo(stock));
        }

        static MotorPool Beam()
        {
            var plan=new List<Fitting>();
            for (int x=-7;x<=-1;x+=2) plan.Add(new Fitting(1,new int3(x,4,0),GarageDesigns.Size(1)));
            return new MotorPool(GarageDesigns.Keel,plan);
        }

        static Fitting Fit(MotorPool ride,int x,int type=9,int turn=0)
        {
            var part=new Fitting(type,new int3(x,4,0),GarageDesigns.Size(type,turn)){Turn=turn,Paint=2};
            Assert.That(ride.Change(ride.Revision,null,part,null),Is.True,ride.Check(part));
            return part;
        }

        [Test]
        public void UnrelatedEditAfterCrash_PreservesLostBranchAndRotatedJet()
        {
            using var rig=Beam();
            var link=Fit(rig,1,0);
            var jet=Fit(rig,2,GarageDesigns.Jet,1);
            var stale=rig.Revision;
            Assert.That(rig.Strike(rig.Body.Transform(link.Center),80,null));
            Assert.That(rig.At(jet.Min),Is.Null);
            Assert.That(rig.Change(stale,null,link,null),Is.False);
            var port=Fit(rig,-8);
            Assert.That(rig.MissingSocket(jet.Type,jet.Center).Turn,Is.EqualTo(1));
            rig.Restore();
            var actual=rig.At(jet.Min);
            Assert.That(actual.Type,Is.EqualTo(jet.Type));
            Assert.That(actual.Size,Is.EqualTo(jet.Size));
            Assert.That(actual.Turn,Is.EqualTo(1));
            Assert.That(actual.Paint,Is.EqualTo(2));
            Assert.That(rig.Motion.HasThrust);
            Assert.That(rig.At(port.Min).Type,Is.EqualTo(9));
            Assert.That(rig.At(link.Min).Health,Is.EqualTo(link.Strength));
            Assert.That(rig.Parts.Count,Is.EqualTo(7));
        }

        [Test]
        public void ReplacingBrokenSocketAndPullingItsSupportCannotDuplicateOrFloatParts()
        {
            using var rig=Beam();
            var link=Fit(rig,1,0);
            var tip=Fit(rig,2);
            Assert.That(rig.Strike(rig.Body.Transform(link.Center),80,null));
            var replacement=Fit(rig,1,9);
            rig.Restore();
            Assert.That(rig.At(link.Min).Type,Is.EqualTo(9));
            Assert.That(rig.At(tip.Min),Is.Not.Null);
            Assert.That(rig.Parts.Count,Is.EqualTo(6));
            Assert.That(rig.Change(rig.Revision,replacement,null,null),Is.False,"Stale live instance");
            Assert.That(rig.Change(rig.Revision,rig.At(link.Min),null,null));
            rig.Restore();
            Assert.That(rig.Parts.Count,Is.EqualTo(4));
            Assert.That(rig.At(tip.Min),Is.Null);
        }

        [Test]
        public void MissingDriversSeatRetainsItsDoorClearanceUntilRefitted()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var keel=valley.Rides[GarageDesigns.Keel];
            var seat=keel.Parts.Find(GarageDesigns.Driver);
            Assert.That(keel.Strike(keel.Body.Transform(seat.Center),seat.Strength,null));
            var eye=new Vector3(2.6f,1.625f,.125f);
            valley.Sim.Diver.Position=eye-Vector3.up*1.56f;
            var guard=valley.Pick(new Ray(eye,Vector3.left),0,0);
            Assert.That(guard.Issue,Is.EqualTo("Seat blocked"));
            valley.Edit(guard,1);
            keel.Restore();
            Assert.That(keel.At(seat.Min).Type,Is.EqualTo(seat.Type));
        }

        [Test]
        public void RepairedPassengerKeepsTheSameSocketAndRole()
        {
            using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
            var sim=valley.Sim;
            valley.Step(default);
            var car=valley.Rides[GarageDesigns.Keel];
            var seat=car.Parts.Find(p=>GarageDesigns.IsSeat(p.Type) && !GarageDesigns.Driver(p));
            var position=seat.Min;
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),car,seat),car,seat));
            valley.Step(new DriveInput { Recovery=3 });
            Assert.That(sim.Driver,Is.False);
            Assert.That(sim.Seat,Is.Not.SameAs(seat));
            Assert.That(sim.Seat,Is.SameAs(car.At(position)));
            Assert.That(sim.Active,Is.SameAs(car));
        }
    }
}
