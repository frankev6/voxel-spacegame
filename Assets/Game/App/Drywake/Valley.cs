using System;
using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class Valley : IDisposable
    {
        readonly VoxelShape suit = new VoxelShape();
        internal readonly Badlands Rocks;
        internal readonly Sand Dunes;
        internal readonly MotorPool[] Rides;
        internal readonly DriveSimulation Sim;
        internal int RecentCut;
        readonly ModelLibrary library;
        readonly GroundSession session = new GroundSession();
        int cooldown;

        internal Valley(List<Fitting>[] plans,ModelLibrary art=null,Transform root=null,Material surface=null)
        {
            library=art;
            Dunes = new Sand(root,surface);
            Rocks = new Badlands(root,surface,Dunes);
            Rocks.Populate();
            Rocks.Detached=Detached;
            suit.Refit(new List<Fitting> { new Fitting(1,new int3(-1,0,-1),new int3(2,7,2)) });
            Rides = new MotorPool[plans.Length];
            for (int i=0;i<plans.Length;i++) Rides[i] = new MotorPool(i,plans[i],art);
            Sim = new DriveSimulation(this,Rides,session);
        }

        internal bool Floor(Vector3 top,float range,out GroundHit ground,out MotorPool deck)
        {
            deck = null;
            bool found = Rocks.Sample(top,range,out ground);
            foreach (var rig in Rides)
            {
                if ((rig.Body.Position-top).sqrMagnitude > (rig.Radius+range)*(rig.Radius+range)) continue;
                var ray = new Unity.Physics.RaycastInput {
                    Start = rig.Body.Local(top), End = rig.Body.Local(top - Vector3.up*range),
                    Filter = Unity.Physics.CollisionFilter.Default };
                if (!rig.Shape.Blob.IsCreated || !rig.Shape.Blob.Value.CastRay(ray,out Unity.Physics.RaycastHit hit)) continue;
                float clearance = range * hit.Fraction;
                if (found && clearance >= ground.Clearance) continue;
                var point = top - clearance*Vector3.up;
                ground = new GroundHit { Point=point, Normal=rig.Body.Rotation*(Vector3)hit.SurfaceNormal,
                    Clearance=clearance, Velocity=rig.VelocityAt(point), Surface=GroundSurface.Metal,
                    Support=rig.Id.Value, Revision=rig.Revision };
                found=true;
                deck=rig;
            }
            return found;
        }

        internal bool Free(Vector3 p)
        {
            if (Rocks.Solid(p+Vector3.up*.06f)) return false;
            Vector3 n = default;
            float d = .005f;
            if (Rocks.Contact(p,Quaternion.identity,suit.Blob,2,ref n,ref d)) return false;
            foreach (var rig in Rides)
            {
                if ((rig.Body.Position-p).sqrMagnitude > (rig.Radius+2)*(rig.Radius+2)) continue;
                if (VoxelShape.Touch(rig.Shape.Blob,rig.Body.Local(p),Quaternion.Inverse(rig.Body.Rotation),
                    suit.Blob,ref n,ref d)) return false;
            }
            return Mathf.Abs(p.x)<1020 && Mathf.Abs(p.z)<1020;
        }

        internal void Slide(ref Vector3 point,ref Vector3 velocity,Vector3 from)
        {
            var next = from;
            for (int i=0;i<3;i++)
            {
                int axis = (i+1)%3;
                var test = next;
                test[axis] = point[axis];
                if (Free(test)) next=test;
                else velocity[axis] = 0;
            }
            point = next;
        }

        internal bool Trace(Vector3 p,Vector3 dir,float range,out Vector3 hit,MotorPool ignore=null,bool terrainOnly=false)
        {
            for (float t=.045f;t<=range;t+=.085f)
            {
                hit=p+t*dir;
                if (Rocks.Solid(hit)) return true;
                if (terrainOnly) continue;
                foreach (var rig in Rides)
                    if (rig!=ignore && (rig.Body.Position-hit).sqrMagnitude <= rig.Radius*rig.Radius &&
                        rig.At(hit)!=null) return true;
            }
            hit = p+dir*range;
            return false;
        }

        internal void Step(DriveInput input)
        {
            if (cooldown>0) cooldown--;
            Sim.Step(input);
            if (input.Cut && cooldown==0)
            {
                cooldown=12;
                if (Trace(input.Aim.origin,input.Aim.direction,44,out var point,Sim.Active,true))
                {
                    RecentCut = Rocks.Cut(point,2.35f);
                    Sim.Record(13,point,-input.Aim.direction);
                    Sim.Say(RecentCut+"   /   cells cut");
                }
                else Sim.Say("Aim at a nearby surface");
            }
            Sim.Explore(input.Paint);
            StepChunks();
        }

        internal void Resolve(MotorPool rig,GroundSession physics)
        {
            var body = rig.Body;
            Vector3 n = default;
            float depth = 0;
            var margin = new Vector3(Mathf.Clamp(body.Position.x,-1017,1017),body.Position.y,
                Mathf.Clamp(body.Position.z,-1017,1017))-body.Position;
            if (margin.sqrMagnitude > 0)
            {
                body.Position += margin;
                body.Velocity = Vector3.ProjectOnPlane(body.Velocity,margin.normalized);
            }
            if (!rig.Hull.Blob.IsCreated ||
                !Rocks.Contact(body.Position,body.Rotation,rig.Hull.Blob,rig.Radius,ref n,ref depth)) return;
            if (n.y > .61f && rig.Motion.Grounded) return;
            if (n.sqrMagnitude < .01f || depth<=0) return;
            n.Normalize();
            if (rig.Motion.Grounded && Mathf.Abs(n.y)<.2f && (body.Rotation*Vector3.up).y>.77f)
            {
                // A short riser may reach the skid plate between support ticks.
                // Require clearance for the entire chassis before stepping up.
                Vector3 clear=default;
                float overlap=.001f;
                if (!Rocks.Contact(body.Position+Vector3.up*.31f,body.Rotation,rig.Hull.Blob,rig.Radius,ref clear,ref overlap))
                {
                    body.Position+=Vector3.up*Mathf.Min(.14f,depth+.012f);
                    return;
                }
            }
            Vector3 point = rig.ContactPoint(n,Rocks);
            if (rig.Motion.Grounded && point.y<body.Position.y+.33f && Mathf.Abs(n.y)<.15f &&
                !Rocks.Solid(point+Vector3.up*.37f)) return;
            body.Position += n*(depth+.002f);
            float speed = -Vector3.Dot(rig.VelocityAt(point),n);
            if (speed<.08f) return;
            physics.Push(rig,n * (speed*1.12f*rig.EffectiveMass(point,n)),point);
            Sim.ImpactAt(rig,speed,point,n,false);
        }

        public void Dispose()
        {
            session.Dispose();
            foreach (var ride in Rides) ride.Dispose();
            ClearChunks();
            suit.Dispose();
            Rocks.Dispose();
            Dunes.Dispose();
        }
    }
}
