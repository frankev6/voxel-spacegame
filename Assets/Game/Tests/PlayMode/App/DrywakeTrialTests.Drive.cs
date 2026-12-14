#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Game.App.Drywake;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Game.Tests.PlayMode.App
{
    public sealed partial class DrywakeTrialTests
    {
        // Work on a disposable instance. GarageView still owns the suspension, turn and lip.
        static Transform Attach(ModelLibrary art,MotorPool car,Transform source,TrialFit info)
        {
            var slot=info.Match(car,source);
            var mesh=art.Shape(GarageView.Model(car.Design,slot));
            var stock=car.Root.Cast<Transform>().Single(t=>
                Vector3.Distance(t.localPosition,slot.Center)<.001f &&
                t.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh==mesh);
            var original=stock.GetComponent<MeshRenderer>();
            original.enabled=false;
            if (!GarageDesigns.IsWheel(slot.Type))
            {
                var lip=stock.Find("guardLip");
                Assert.That(lip,Is.Not.Null);
                lip.GetComponent<MeshRenderer>().enabled=false;
            }
            var instance=Object.Instantiate(source.Find(info.node),stock,false);
            instance.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            var properties=new MaterialPropertyBlock();
            original.GetPropertyBlock(properties);
            instance.GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            return instance;
        }

        static DriveInput Board(Valley world,MotorPool car)
        {
            var seat=car.Parts.Single(GarageDesigns.Driver);
            var target=car.Body.Transform(GarageDesigns.Seat(seat))+Vector3.up*.41f;
            var origin=target+Vector3.right*2.5f;
            world.Sim.Diver.Position=origin-Vector3.up*1.56f;
            world.Sim.Diver.Save();
            return new DriveInput { Interact=true,Aim=new Ray(origin,Vector3.left) };
        }

        [Serializable]
        sealed class Run
        {
            public uint original,repaired,damageTick,repairTick;
            public float travel,steer,stockMass,restoredMass;
            public Vector3 firstTurn,secondTurn;
        }

        IEnumerator Keel(Transform root,Study entry,string stockSha)
        {
            root.gameObject.SetActive(false);
            using var art=new ModelLibrary(player.Art,player.Ochre);
            using var world=new Valley(art.Plans,art);
            Assert.That(world.Rides.Length,Is.EqualTo(11));
            var car=world.Rides[GarageDesigns.Keel];
            foreach(var ride in world.Rides) if(ride!=car) ride.Root.gameObject.SetActive(false);
            var start=new Pose(new Vector3(6,0,12),Quaternion.identity);
            car.Place(start);
            TrialFit.VerifyReservations(car);
            var wheel=entry.parts.Single(p=>p.profile==GarageDesigns.Wheel);
            var plate=entry.parts.Single(p=>p.profile==2);
            var result=new Run { stockMass=car.Shape.Mass };
            WheelContact Contact() => car.Motion.Contacts.Single(c=>c.Part.Min.Equals(new int3(4,0,4)));
            Transform tyre=null,guard=null;
            void Bind()
            {
                tyre=Attach(art,car,root,wheel);
                guard=Attach(art,car,root,plate);
                Assert.That(guard.Find("lip").localPosition.y,Is.EqualTo(entry.offset).Within(.0001f));
                Assert.That(car.Root.GetComponentsInChildren<Transform>().Count(t=>t==tyre || t.name==tyre.name),Is.EqualTo(1));
            }
            Bind();
            result.original=Contact().Part.Id;
            // One quarter-metre course, only on the right track. The live yard remains untouched.
            for(int x=0;x<4;x++)
            for(int z=0;z<4;z++)
            {
                var step=start.position+new Vector3(.875f+.25f*x,.125f,4.125f+.25f*z);
                Assert.That(world.Rocks.CellSize(step),Is.EqualTo(.25f));
                Assert.That(world.Rocks.Edit(step,0),Is.True,"Step occupied or unsupported at "+step);
            }
            world.Step(Board(world,car));
            Assert.That(world.Sim.Active,Is.SameAs(car),world.Sim.Message);
            Assert.That(world.Sim.Driver,Is.True);
            // Sample the real static lock before accelerating. Then drive over the course.
            for(int i=0;i<18;i++) world.Step(new DriveInput { Steer=1 });
            result.steer=Mathf.Abs(Contact().Steer);
            wheel.SnapshotAt(Path.Combine(folder,"snapshot.json"),Contact(),result.steer,car.Revision,stockSha);
            Vector3 Pass()
            {
                car.Place(start);
                float maxTravel=0;
                for(int i=0;i<72;i++)
                {
                    world.Step(new DriveInput{Throttle=1,Steer=i>=42 ? .55f : 0});
                    car.Pose(1,DriveSimulation.TickDelta);
                    var contact=Contact();
                    maxTravel=Mathf.Max(maxTravel,contact.Travel);
                    Assert.That(Mathf.Abs(tyre.parent.localPosition.y-contact.Mount.Hub.y-contact.Travel),Is.LessThan(.0001f));
                    Assert.That(guard.parent.localPosition.y,Is.EqualTo(1.875f+Mathf.Max(0,contact.Travel-.1f)).Within(.0001f));
                }
                Assert.That(maxTravel,Is.GreaterThan(.1f),"Right wheel missed the step");
                Assert.That(car.Body.Position.z,Is.GreaterThan(start.position.z+5));
                result.travel=maxTravel;
                return car.Body.Position;
            }
            result.firstTurn=Pass();
            var old=Contact().Part;
            Assert.That(car.Strike(car.Body.Transform(old.Center),old.Health+1,world),Is.True);
            result.damageTick=world.Sim.Tick;
            yield return null;
            Assert.That(tyre==null,Is.True);
            Assert.That(car.Motion.Contacts.Count,Is.EqualTo(3));
            Assert.That(car.Shape.Mass,Is.LessThan(result.stockMass));
            for(int i=0;i<5;i++) world.Step(default);
            car.Restore();
            yield return null;
            result.repairTick=world.Sim.Tick;
            Bind();
            result.repaired=Contact().Part.Id;
            Assert.That(result.repaired,Is.Not.EqualTo(result.original));
            result.restoredMass=car.Shape.Mass;
            Assert.That(result.restoredMass,Is.EqualTo(result.stockMass).Within(.02f));
            Assert.That(car.Motion.Contacts.Count,Is.EqualTo(4));
            car.Place(start);
            world.Step(default); // Restoring the rig replaced its occupied seat.
            if(world.Sim.OnFoot) world.Step(Board(world,car));
            Assert.That(world.Sim.Driver,Is.True,world.Sim.Message);
            result.secondTurn=Pass();
            Assert.That(Vector3.Distance(result.secondTurn,result.firstTurn),Is.LessThan(.01f),
                "Restoring the original mounting changed the repeated turn");
            File.WriteAllText(Path.Combine(folder,$"drive-{frame}.json"),JsonUtility.ToJson(result,true));
            car.Place(start);
            car.Pose(1,0);
            Assert.That(tyre.GetComponent<Renderer>().enabled,Is.True);
            yield return Capture(car.Body.Transform(new Vector3(4.9f,2.05f,4.6f)),
                                 car.Body.Transform(new Vector3(1,1.13f,1.5f)),34);
        }
    }
}
#endif
