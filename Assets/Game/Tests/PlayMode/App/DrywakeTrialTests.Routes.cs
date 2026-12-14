#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.PlayMode.App
{
    public sealed partial class DrywakeTrialTests
    {
        [Serializable]
        sealed class Lane
        {
            public string name="",actor="",frame="";
            public Vector3[] points=null;
        }

        sealed partial class Site
        {
            public Lane[] routes=null;
            public Lane pack=null;
            public int low=0;
        }

        sealed partial class SiteResult { public List<Trip> trips=new(); }

        [Serializable]
        sealed class Trip
        {
            public string name,state,status;
            public Vector3 launch,goal,finish;
            public uint start,end,contact;
            public bool staged,grounded;
            public float progress,burn;
        }

        IEnumerator Traverse(Valley world,Site site,SiteResult proof,Transform root,DiverView suit,ExpeditionView spray)
        {
            var sim=world.Sim;
            var rocks=world.Rocks;
            var origin=site.Origin;
            var car=world.Rides[GarageDesigns.Keel];
            var boots=Vector3.up*.009f;
            Trip Begin(string key,string state)
            {
                var lane=key=="pack"?site.pack:site.routes.Single(r=>r.name==key);
                bool back=state=="return";
                Assert.That(lane.frame,Is.EqualTo(key=="pack"?"world":"site"));
                Assert.That(lane.actor,Is.EqualTo(key=="pack" || key=="under"?"diver":"keel"));
                var offset=lane.frame=="world"?Vector3.zero:origin;
                var p=lane.points;
                return new Trip {name=key,state=state,staged=!back,start=sim.Tick,
                    launch=offset+(back?p[^1]:p[0]),goal=offset+(back?p[0]:p[^1])};
            }
            void Finish(Trip trip,Vector3 p,bool grounded,bool blocked=false)
            {
                trip.finish=p;
                trip.end=sim.Tick;
                trip.grounded=grounded;
                trip.progress=Vector3.Dot(p-trip.launch,(trip.goal-trip.launch).normalized);
                trip.status=blocked?"blocked":"traversed";
                Assert.That(trip.contact,Is.GreaterThan(trip.start),trip.name+" missing contact");
                Assert.That(grounded || blocked,trip.name+" unsupported finish");
                proof.trips.Add(trip);
            }
            void StartOnFoot(Vector3 p)
            {
                if(!sim.OnFoot) Assert.That(sim.Exit(true));
                sim.Diver.Position=p+boots;
                sim.Diver.Velocity=Vector3.zero;
                sim.Diver.Save();
                world.Step(default);
                Assert.That(sim.DiverGrounded,"Unstable start "+p);
            }
            IEnumerator Photo(string name,Vector3 eye,Vector3 aim)
            {
                car.Pose(1,0);
                suit.Present(false,false,.016f,0,90,1);
                spray.Present(world,1);
                yield return Capture(origin+eye,origin+aim,49,name+".png");
            }
            IEnumerator Walk(bool cut)
            {
                var t=Begin("under",cut?"cut":"intact");
                StartOnFoot(t.launch);
                bool low=!cut && site.low==1;
                // A ray from above the deck would pick the wrong support.
                var centre=origin+Vector3.right*.125f;
                Assert.That(world.Floor(centre+Vector3.up*.4f,.6f,out var floor,out _));
                Assert.That(floor.Point.y,Is.EqualTo(centre.y).Within(.01f));
                Assert.That(world.Free(centre+boots),Is.EqualTo(!low));
                Assert.That(world.Trace(centre+Vector3.up*.5f,Vector3.up,1.7f,out var hit,null,true),Is.EqualTo(!cut));
                if(!cut) Assert.That(hit.y,Is.EqualTo(low?1.75f:2f).Within(.09f));
                int stopped=0;
                for(int i=0;i<165;i++)
                {
                    var before=sim.Diver.Position;
                    world.Step(new DriveInput{Throttle=1,Yaw=90});
                    var p=sim.Diver.Position;
                    Assert.That(Mathf.Abs(p.y-origin.y)<.05f && Mathf.Abs(p.z-origin.z)<.05f,"off path "+p);
                    if(low && Mathf.Abs(p.x-origin.x+.25f)<.13f && p.x==before.x && !world.Free(p+Vector3.right*.14f))
                    {
                        if(stopped++==0) t.contact=sim.Tick;
                        if(stopped>=5)
                        {
                            Finish(t,p,sim.DiverGrounded,true);
                            yield return Photo("lintel",new Vector3(-2,.9f,-1.8f),new Vector3(0,1.2f,0));
                            yield break;
                        }
                    }
                    else stopped=0;
                    if(p.x>=origin.x && t.contact==0)
                    {
                        Assert.That(!low,"Crossed low lintel");
                        t.contact=sim.Tick;
                        if(!cut) yield return Photo("under",new Vector3(-4.6f,1.05f,-1.5f),new Vector3(0,1.1f,0));
                    }
                    if(p.x>=t.goal.x)
                    {
                        Finish(t,p,sim.DiverGrounded);
                        yield break;
                    }
                }
                Assert.Fail($"Underpass inconclusive at tick {sim.Tick}, {sim.Diver.Position}");
            }
            IEnumerator Drive(string lane,string state)
            {
                var t=Begin(lane,state);
                bool broken=lane=="upper" && state=="cut";
                float sign=Mathf.Sign(t.goal.z-t.launch.z);
                if(t.staged)
                {
                    if(!sim.OnFoot) Assert.That(sim.Exit(true));
                    if(car.Parts.Count!=car.FactoryParts.Count) car.Restore();
                    car.Place(new Pose(t.launch,Quaternion.identity));
                    world.Step(Board(world,car));
                }
                bool crest=false,photographed=false;
                for(int i=0;i<720;i++)
                {
                    Assert.That(sim.Driver && sim.Active==car,"No Keel driver");
                    float demand=(sign*6.5f-car.Body.Velocity.z)*.6f;
                    world.Step(new DriveInput{Throttle=Mathf.Clamp(demand,-1,1)});
                    var p=car.Body.Position;
                    float z=(p.z-origin.z)*sign;
                    Assert.That(Mathf.Abs(p.x-t.goal.x),Is.LessThan(.85f),$"{state} {lane} drift at {p}");
                    foreach(var wheel in car.Motion.Contacts)
                    {
                        if(!wheel.Grounded || wheel.Surface!=GroundSurface.Metal) continue;
                        if(t.contact==0) t.contact=sim.Tick;
                        if(Mathf.Abs(wheel.Point.z-origin.z)<3.9f && wheel.Point.y>2) crest=true;
                    }
                    if(broken && Mathf.Abs(z)<3.8f && p.y<1.5f)
                    {
                        Assert.That(rocks.Sample(new Vector3(p.x,2.5f,p.z),.6f,out _),Is.False);
                        Assert.That(crest,Is.False);
                        Finish(t,p,car.Motion.Grounded,true);
                        yield break;
                    }
                    if(z>=0 && !broken && !photographed)
                    {
                        photographed=true;
                        Assert.That(rocks.Sample(new Vector3(p.x,2.5f,p.z),.6f,out var deck));
                        Assert.That(deck.Point.y,Is.EqualTo(origin.y+2.25f).Within(.01f));
                        if(t.staged && state!="restored")
                            yield return Photo(lane,new Vector3(p.x-origin.x-6.3f,5.4f,5.9f),new Vector3(p.x-origin.x,2.6f,0));
                    }
                    if((p.z-t.goal.z)*sign>=0 && car.Motion.Grounded)
                    {
                        Assert.That(!broken && crest && Mathf.Abs(p.y)<.5f,$"{state} {lane} missed deck or landing {p}");
                        Finish(t,p,true);
                        yield break;
                    }
                }
                Assert.Fail($"{state} {lane} inconclusive at tick {sim.Tick}, {car.Body.Position}, {car.Body.Velocity}");
            }
            void Fly(string state)
            {
                var t=Begin("pack",state);
                if(t.staged) StartOnFoot(t.launch);
                float fuel=sim.Fuel;
                bool up=t.goal.y>t.launch.y;
                bool firing=true;
                for(int i=0;i<210;i++)
                {
                    var p=sim.Diver.Position;
                    if(p.y>(up?5.5f:6.4f)) firing=false;
                    float aim=up && p.y<3.8f?0:Mathf.Clamp((t.goal.z-p.z)*2,-4,4);
                    float gas=Mathf.Clamp((aim-sim.Diver.Velocity.z)*2,-1,1);
                    world.Step(new DriveInput{Throttle=gas,JumpEdge=i==0,Jump=firing});
                    t.burn=Mathf.Max(t.burn,fuel-sim.Fuel);
                    if(!sim.DiverGrounded) continue;
                    t.contact=sim.Tick;
                    Assert.That(t.burn,Is.GreaterThan(.005f),"No pack fuel used");
                    Assert.That(Vector3.Distance(sim.Diver.Position,t.goal),Is.LessThan(.65f),
                        $"Pack {state} landed {sim.Diver.Position} expected {t.goal}");
                    Finish(t,sim.Diver.Position,true);
                    return;
                }
                Assert.Fail($"Pack {state} inconclusive at tick {sim.Tick}, {sim.Diver.Position}");
            }

            yield return Walk(false);
            yield return Drive("upper","intact");
            Assert.That(rocks.Edit(site.Point(site.pipe),-1));
            Assert.That(rocks.Cut(site.Point(site.left),.09f),Is.EqualTo(1));
            Assert.That(rocks.Cut(site.Point(site.right),.09f),Is.EqualTo(proof.lost));
            site.Refresh(root,rocks);
            yield return Walk(true);
            yield return Drive("upper","cut");
            yield return Drive("alternate","cut");
            yield return Drive("alternate","return");
            world.ResetTrialDebris();
            Assert.That(site.Install(rocks,false),Is.EqualTo(proof.cells));
            site.Refresh(root,rocks);
            yield return Drive("upper","restored");
            var outward=proof.trips.Single(t=>t.name=="upper" && t.state=="intact");
            var repeat=proof.trips.Last();
            Assert.That(repeat.end-repeat.start,Is.EqualTo(outward.end-outward.start));
            Assert.That(Vector3.Distance(repeat.finish,outward.finish),Is.LessThan(.01f));
            Fly("stock");
            Fly("return");
        }
    }
}
#endif
