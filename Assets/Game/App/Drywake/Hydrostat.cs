using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    // Solo controller. Trim changes effective buoyancy. No additional physics world.
    internal sealed class Hydrostat
    {
        readonly List<Fitting> tanks=new List<Fitting>();
        readonly List<Fitting> screws=new List<Fitting>();
        internal bool Wet { get; private set; }
        float throttle,steering;
        internal bool Jetting { get; private set; }
        internal float ScrewDrive(Fitting part) =>
            Clamp(throttle+Clamp(-part.Center.x,-1,1)*steering*.62f,-1,1);
        internal bool Powered => screws.Count!=0;
        internal bool Floating(float kg) => tanks.Count*300>kg;
        internal float Target { get; private set; }
        bool released,changing;
        internal void Refit(List<Fitting> parts)
        {
            tanks.Clear();
            screws.Clear();
            foreach(var p in parts)
            {
                if(p.Health<=0) continue;
                if(p.Type==GarageDesigns.Trim) tanks.Add(p);
                if(p.Type==GarageDesigns.Screw) screws.Add(p);
            }
        }

        internal void Reset()
        {
            Wet=Jetting=released=changing=false;
            Target=throttle=steering=0;
        }

        internal void Sample(DriveBody body)
        {
            float h=body.Position.y;
            bool next=h<(Wet?.15f:0) && Sounding.Inside(body.Position);
            if(!next) { Reset(); return; }
            if(!Wet) Target=h< -3 ? -h : 0;
            Wet=true;
        }

        internal void Apply(DriveBody body,float mass,DriveInput input,uint tick,float dt)
        {
            var p=body.Position;
            float depth=-p.y;
            var v=body.Velocity;
            var fwd=Vector3.ProjectOnPlane(body.Rotation*Vector3.forward,Vector3.up).normalized;
            var flow=Sounding.Flow(p,tick);
            float travel=Clamp01((depth+.15f)/1.25f);
            float axis=input.AirControl.y;
            if(Abs(axis)<.2f) released=true;
            if(released && axis!=0)
            {
                changing=true;
                Target=Clamp(-p.y-axis*(input.Boost?15:9),0,166);
                if(axis>0 && depth<5) Target=0;
            }
            else if(changing)
            {
                if(Target>0) Target=Clamp(depth-v.y*.29f,0,166);
                changing=false;
            }
            float lift=0, imbalance=0, pitch=0;
            foreach(var tank in tanks)
            {
                var hp=body.Transform(tank.Center);
                float kg=300*Clamp01(.5f-2*hp.y);
                lift+=kg;
                imbalance+=kg*tank.Center.x;
                pitch+=kg*tank.Center.z;
            }
            // Saturate to the lift the surviving tanks can actually supply. Near
            // the surface the immersed fraction is the restoring spring.
            float up=Clamp((depth-Target)*3.1f-v.y*2.55f,-18,18);
            if(Target<=0 && depth<2) up=10-v.y*4;
            float limit=19.1f*(lift/mass-1);
            float accel=Min(limit,up);
            v.y+=(accel+19.1f)*dt;
            v.y=Lerp(v.y,flow.y,Clamp01(dt*travel*(.33f+.026f*Abs(v.y))));
            float yaw=0;
            Vector3 push=Vector3.zero;
            // A squeeze of Shift alone starts the screws from rest. Keep
            // trim-only manoeuvres vertical and the handbrake authoritative.
            bool high=input.Boost && !input.Brake;
            throttle=input.Brake?0:input.Throttle;
            steering=input.Brake?0:input.Steer;
            if(high && throttle==0 && Abs(axis)<.2f) throttle=1;
            Jetting=false;
            foreach(var screw in screws)
            {
                float wet=Clamp01(.5f-2*body.Transform(screw.Center).y);
                var jet=GarageDesigns.ThrustAxis(screw);
                float sign=Clamp(-screw.Center.x,-1,1);
                float drive=ScrewDrive(screw);
                Jetting|=high && wet>0 && drive!=0;
                push+=body.Rotation*jet*(drive*wet);
                yaw+=sign*jet.z*wet*drive;
            }
            var rel=Vector3.ProjectOnPlane(v-flow,Vector3.up);
            float drag=input.Brake?5.2f:.48f+.022f*rel.magnitude;
            v-=Vector3.ClampMagnitude((rel*drag+Vector3.ProjectOnPlane(rel,fwd)*1.4f)*(dt*travel),rel.magnitude);
            if(!input.Brake) v+=Vector3.ProjectOnPlane(push,Vector3.up)*(dt*(high?13700:4840)/mass);
            Sounding.Deflect(body.Position,ref v);
            body.Velocity=v;
            var right=body.Rotation*Vector3.right;
            var tilt=Vector3.Cross(body.Rotation*Vector3.up,Vector3.up);
            var bias=(right*pitch-fwd*imbalance)/mass;
            var wanted=Vector3.up*Clamp(yaw,-1.55f,1.55f)+tilt*4.1f+Vector3.ClampMagnitude(bias,1.3f)*.6f;
            body.AngularVelocity=Vector3.Lerp(body.AngularVelocity,wanted,1-Exp(-dt*5.8f*travel));
        }
    }

    internal sealed partial class DriveSimulation
    {
        internal bool Swimming { get; private set; }
        internal Vector3 PackFlow { get; private set; }
        internal float Dread { get; private set; }
        internal float WakePhase { get; private set; }
        internal void LakeVisit()
        {
            if(!OnFoot && !Exit(false)) return;
            for(int i=0;i<12;i++)
            {
                var p=Sounding.Ramp+new Vector3((i%2==0?-1:1)*(1.9f+i*.19f),.06f,-2.6f-i*.16f);
                if(!world.Free(p)) continue;
                Deck=null;
                OnStreet=Flying=Swimming=false;
                PackFlow=Vector3.zero;
                DiverGrounded=true;
                Diver.Position=p;
                Diver.Yaw=33;
                Diver.Rotation=Quaternion.Euler(0,33,0);
                Diver.Velocity=supportVelocity=Vector3.zero;
                Diver.Save();
                Fuel=1;
                Last=Rides[GarageDesigns.Lantern];
                Say("Sounding   /   F   Board Lantern     ·     Tab   Bearings");
                return;
            }
            Say("Slipway obstructed");
        }

        void Swim(DriveInput input)
        {
            float dt=TickDelta;
            var p=Diver.Position;
            var dir=Quaternion.Euler(input.Pitch,input.Yaw,0)*Vector3.forward;
            float level=(input.Jump?1:0)-(input.Dive?1:0);
            if(level!=0) dir.y=0;
            var side=Quaternion.Euler(0,input.Yaw,0)*Vector3.right;
            var motion=Vector3.ClampMagnitude(dir*input.Throttle+side*input.Steer+Vector3.up*level,1);
            // Intake jets run on water. Space is the same lift control as on
            // land. Shift vectors into the swim command or follows the mask.
            if(input.Boost && motion.sqrMagnitude<.001f && !input.Dive && !input.Jump)
                motion=dir;
            if(input.Boost || level>0) PackFlow=motion;
            var wish=motion*5.8f+PackFlow*(input.Boost?11.2f:6.4f)+Sounding.Flow(p,Tick);
            if(p.y> -1.82f && motion.y>=0 && !input.Jump) wish.y=(-1.36f-p.y)*4;
            float response=PackFlow.sqrMagnitude>0?6.4f:3.8f;
            var v=Vector3.Lerp(Diver.Velocity,wish,1-Mathf.Exp(-dt*response));
            if(v.y< -17) v.y=Mathf.MoveTowards(v.y,-17,70*dt);
            Sounding.Deflect(p,ref v);
            int count=Mathf.Max(1,Mathf.CeilToInt(v.magnitude*dt/.14f));
            for(int i=0;i<count;i++)
            {
                var next=p+v*(dt/count);
                if(!world.Free(next))
                {
                    var raised=next+Vector3.up*.16f;
                    if(motion.y>=0 && motion.sqrMagnitude>.1f && world.Free(raised) && world.Free(p+Vector3.up*.16f)) next=raised;
                    else world.Slide(ref next,ref v,p);
                }
                p=next;
            }
            Diver.Position=p;
            Diver.Velocity=v;
            Diver.Yaw=input.Yaw;
            Diver.Rotation=Quaternion.Euler(0,input.Yaw,0);
            DiverGrounded=Flying=OnStreet=false;
            Deck=null;
            supportVelocity=Vector3.zero;
            grace=jumpBuffer=ignition=Brace=0;
            Stride+=dt*(2+motion.magnitude*3.6f);
            Fuel=Mathf.Min(1,Fuel+dt*.35f);
        }

        void Listen()
        {
            var p=Diver.Position;
            float range=(Sounding.Heart-p).magnitude;
            Dread=Mathf.MoveTowards(Dread,Sounding.Proximity(p),TickDelta*.6f);
            if(range<113 && p.y< -47 && WakePhase==0) WakePhase=TickDelta;
            if(range>175) WakePhase=0;
            if(WakePhase>0) WakePhase=Mathf.Min(60,WakePhase+TickDelta);
        }
    }
}
