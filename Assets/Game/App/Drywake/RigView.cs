using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed class RigView
    {
        readonly DiverView suit;
        readonly Valley valley;
        readonly Camera camera;
        readonly Light lamps;
        float follow, arm, bump, recoil;
        MotorPool previous;
        uint impactTick;
        internal Transform Pack => suit.Pack;
        internal bool Reduced;

        internal RigView(Valley world, ModelLibrary art, Camera eye)
        {
            valley = world;
            camera = eye;
            suit = new DiverView(world,art,eye.transform.parent);
            lamps = new GameObject("Work light").AddComponent<Light>();
            lamps.transform.SetParent(eye.transform.parent,false);
            lamps.type=LightType.Spot;
            lamps.range=64;
            lamps.spotAngle=79;
            lamps.intensity=52;
            lamps.color=new Color(1,.835f,.63f);
        }

        internal void Present(bool first,bool build,float yaw,float pitch,float dt,float blend)
        {
            var s = valley.Sim;
            foreach (var rig in s.Rides)
            {
                rig.Cockpit=first && s.Active==rig;
                rig.Pose(blend,dt);
            }
            var ride = s.Active;
            bool foot = ride==null;
            var body = foot ? s.Diver : ride.Body;
            var pos=body.RenderPosition(blend);
            var rotation=body.RenderRotation(blend);
            var speed = Mathf.Clamp01(body.Velocity.magnitude/48);
            Shader.SetGlobalVector("_Hauler",s.Rides[9].Body.Position);
            suit.Present(first,build,dt,pitch,yaw,blend);
            bool bike=!foot && GarageDesigns.Saddle(s.Seat);
            bool truck=!foot && ride.Design==9;
            // Keep the landing in frame through a loop or a barrel roll. Heading
            // follows the flight path when the nose crosses vertical.
            bool flying=!foot && ride.Motion.AirTime>.055f;
            var flat=Vector3.ProjectOnPlane(body.Velocity,Vector3.up);
            float heading=!flying ? body.Yaw : flat.sqrMagnitude<16 ? follow :
                Mathf.Atan2(flat.x,flat.z)*Mathf.Rad2Deg;
            if (previous!=ride)
            {
                follow=body.Yaw;
                arm=0;
                previous=ride;
            }
            follow=Mathf.LerpAngle(follow,heading,1-Mathf.Exp(-(flying?4f:9f)*dt));
            if (s.Tick!=impactTick && s.Impact>5)
            {
                recoil=Mathf.Min(2.7f,s.Impact*.105f);
                impactTick=s.Tick;
            }
            recoil+=(-145*bump-15*recoil)*dt;
            bump+=recoil*dt;
            if (Reduced) bump=recoil=0;
            var seatRotation=foot ? Quaternion.identity : GarageDesigns.Orientation(s.Seat);
            Quaternion look=Quaternion.Euler(pitch,(foot?0:follow)+yaw,0);
            Vector3 eye;
            var pilot = foot ? pos+Vector3.up*1.649f :
                pos+rotation*(GarageDesigns.Seat(s.Seat)+seatRotation*new Vector3(0,bike?.695f:.765f,bike?.38f:.035f));
            if (first)
            {
                eye=pilot;
                if (!foot && !Reduced) look=rotation*seatRotation*Quaternion.Euler(pitch+(bike?0:4),yaw,0);
                else if (!foot) look=look*seatRotation;
            }
            else
            {
                var pivot=foot ? pos+Vector3.up*1.45f : pos+Vector3.up*(truck?5.8f:bike?1.44f:1.94f);
                if (foot)
                {
                    var shoulder=look*Vector3.right;
                    valley.Trace(pivot,shoulder,1.47f,out var stopRight);
                    pivot+=shoulder*Mathf.Max(0,(stopRight-pivot).magnitude-.23f);
                }
                float distance=foot?3.86f: (truck?19:bike?5.9f:8.15f)+(Reduced?0:speed*1.18f);
                if (!foot && !Reduced) pivot.y-=speed*(truck?.72f:bike?.29f:.39f);
                Vector3 back=look*Quaternion.Euler(foot?10:14,0,0)*Vector3.back;
                valley.Trace(pivot,back,distance,out var stop,ride);
                float safe=Mathf.Max(.08f,(stop-pivot).magnitude-.23f);
                arm=arm==0 ? safe : Mathf.Min(safe,Mathf.Lerp(arm,safe,1-Mathf.Exp(-7*dt)));
                eye=pivot+back*arm;
                look*=Quaternion.Euler((foot?6:9)*Mathf.Min(1,arm/2),0,0);
            }
            float pressure=foot||Reduced ? 0 : speed*(first?10:14)+(ride.Motion.Boosting?5:0);
            camera.fieldOfView=Mathf.Lerp(camera.fieldOfView,(first?76:64)+pressure,1-Mathf.Exp(-5*dt));
            camera.transform.SetPositionAndRotation(eye-Vector3.up*bump,look);
            lamps.transform.SetPositionAndRotation(pilot+rotation*Vector3.forward*(foot?.36f:1.7f),
                foot?look:rotation*Quaternion.Euler(7,0,0));
        }
    }
}
