using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed class RigView
    {
        readonly DiverView suit;
        readonly Valley valley;
        readonly Camera camera;
        readonly Light lamps;
        ChaseHeading chase;
        float arm, bump, recoil;
        MotorPool previous;
        // Hold the helmet view across the narrow gap between the wheel and
        // truss. A momentary clear sightline must not flip the camera twice.
        const float ShoulderRelease = .24f;
        bool tucked;
        float shoulder=1.24f, clearTime;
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
            var pulse=LostFreight.Beacon;
            Shader.SetGlobalVector("_SortingPulse",new Vector4(pulse.x,pulse.z,s.Wave,0));
            Shader.SetGlobalVector("_LockerLight",valley.Rocks.LockerLight(s.Diver.Position));
            Shader.SetGlobalVector("_Hauler",s.Rides[9].Body.Position);
            if (first || !foot) tucked=false;
            bool bike=!foot && GarageDesigns.Saddle(s.Seat);
            bool truck=!foot && ride.Design==9;
            bool flying=!foot && ride.Motion.AirTime>.055f;
            if (previous!=ride)
            {
                chase.Reset(body.Yaw);
                arm=0;
                shoulder=1.24f;
                previous=ride;
            }
            float heading=0;
            if (!foot)
            {
                heading=chase.Advance(body.Yaw,body.Velocity,flying,Reduced,dt);
                if (first) heading=chase.Upright;
            }
            if (s.Tick!=impactTick && s.Impact>5)
            {
                recoil=Mathf.Min(2.7f,s.Impact*.105f);
                impactTick=s.Tick;
            }
            recoil+=(-145*bump-15*recoil)*dt;
            bump+=recoil*dt;
            if (Reduced) bump=recoil=0;
            var seatRotation=foot ? Quaternion.identity : GarageDesigns.Orientation(s.Seat);
            Quaternion look=Quaternion.Euler(pitch,heading+yaw,0);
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
                float distance=foot?3.86f: (truck?19:bike?5.9f:8.15f)+(Reduced?0:speed*1.18f);
                if (!foot && !Reduced) pivot.y-=speed*(truck?.72f:bike?.29f:.39f);
                if (!foot && chase.Drop>0)
                {
                    float dive=chase.Drop*(1-Mathf.SmoothStep(0,1,Mathf.Abs(pitch)/42));
                    float tilt=Mathf.Min(Reduced ? 38 : 52,55-pitch);
                    look*=Quaternion.Euler(dive*tilt,0,0);
                    pivot=Vector3.Lerp(pivot,pos+rotation*ride.Shape.Centre,dive*.64f);
                }
                Vector3 back=look*Quaternion.Euler(foot?10:14,0,0)*Vector3.back;
                float safe;
                if (foot)
                {
                    // Try the preferred shoulder, then the centre, then the
                    // opposite shoulder. A departing vehicle stays solid.
                    var right=look*Vector3.right;
                    float reach=arm>0 ? Mathf.Clamp01(arm/2.2f) : 1;
                    float desired=Mathf.Lerp(shoulder,1.24f*reach,1-Mathf.Exp(-8*dt));
                    safe=ShoulderRoom(pivot,right,back,distance,desired,out shoulder);
                    if (safe<1.55f)
                    {
                        float centre=Room(pivot,back,distance,null);
                        if (centre>safe) { shoulder=0; safe=centre; }
                        if (safe<1.55f)
                        {
                            float other=ShoulderRoom(pivot,right,back,distance,-.86f,out var across);
                            if (other>safe+.25f) { shoulder=across; safe=other; }
                        }
                    }
                    pivot+=right*shoulder;
                }
                else safe=Room(pivot,back,distance,ride);
                arm=arm==0 ? safe : Mathf.Min(safe,Mathf.Lerp(arm,safe,1-Mathf.Exp(-7*dt)));
                eye=pivot+back*arm;
                // In a true pinch use the helmet view until the arm is
                // clear again. Leave the player's V preference untouched.
                if (foot)
                {
                    // Clear both the shoulder path and the direct sightline.
                    // A single thin ray can pass through a Trestle gap and
                    // leave the lens lodged behind the departing front guard.
                    Vector3 offset=look*Vector3.right*.185f;
                    float limit=tucked ? 1.52f : 1.06f;
                    bool pinched=arm<limit || Occluded(pilot,eye,offset);
                    // A lip behind the Diver can interrupt one edge of the
                    // shoulder view. Try a closer third-person view first.
                    for (float shorter=arm-.41f;pinched && shorter>=limit;shorter-=.41f)
                    {
                        Vector3 candidate=pivot+back*shorter;
                        if (Occluded(pilot,candidate,offset)) continue;
                        float clear=shorter,blocked=shorter+.41f;
                        for (int probe=0;probe<4;probe++)
                        {
                            float mid=(clear+blocked)*.5f;
                            if (Occluded(pilot,pivot+back*mid,offset)) blocked=mid;
                            else clear=mid;
                        }
                        arm=clear;
                        eye=pivot+back*arm;
                        pinched=false;
                    }
                    clearTime=pinched ? 0 : Mathf.Min(ShoulderRelease,clearTime+dt);
                    tucked=pinched || tucked && clearTime<ShoulderRelease;
                }
                if (tucked) eye=pilot;
                else look*=Quaternion.Euler((foot?6:valley.Patrol.Mount!=null?2:9)*Mathf.Min(1,arm/2),0,0);
            }
            suit.Present(first || tucked,build,dt,pitch,yaw,blend);
            float pressure=foot||Reduced ? 0 : speed*(first?10:14)+(ride.Motion.Boosting?5:0);
            camera.fieldOfView=Mathf.Lerp(camera.fieldOfView,(first?76:64)+pressure,1-Mathf.Exp(-5*dt));
            if (!tucked) eye.y-=bump;
            if (!first && !foot) eye=ClearCrest(valley.Rocks,eye);
            camera.transform.SetPositionAndRotation(eye,look);
            lamps.transform.SetPositionAndRotation(pilot+rotation*Vector3.forward*(foot?.36f:1.7f),
                foot?look:rotation*Quaternion.Euler(7,0,0));
        }

        // The arm can graze a crest almost parallel to the slope. Pulling it
        // forward then gives almost no clearance under the lower lens corners.
        // Use the final eye after recoil and the current surface after any cuts.
        internal static Vector3 ClearCrest(Badlands ground,Vector3 eye)
        {
            const float margin=.36f;
            if (!ground.Sample(eye+Vector3.up*.2f,.9f,out var bed) ||
                bed.Surface==GroundSurface.Rock || bed.Surface==GroundSurface.Metal) return eye;
            float height=bed.Point.y+margin/Mathf.Max(.55f,bed.Normal.y);
            if (height<=eye.y) return eye;
            // Do not push the lens through the underside of a bridge or tunnel.
            var check=eye;
            for (check.y=bed.Point.y+.1f;check.y<=height+.15f;check.y+=.1f)
                if (ground.Solid(check)) return eye;
            eye.y=height;
            return eye;
        }

        bool Occluded(Vector3 pilot,Vector3 eye,Vector3 offset) =>
            Blocked(pilot,eye) || Blocked(pilot+offset,eye+offset) ||
            Blocked(pilot-offset,eye-offset) ||
            Blocked(pilot-Vector3.up*.31f,eye-Vector3.up*.16f);

        bool Blocked(Vector3 pilot,Vector3 lens)
        {
            Vector3 ray=lens-pilot;
            return valley.Trace(pilot,ray.normalized,ray.magnitude,out _);
        }

        float ShoulderRoom(Vector3 pivot,Vector3 right,Vector3 back,float range,float side,out float offset)
        {
            valley.Trace(pivot,right*Mathf.Sign(side),Mathf.Abs(side)+.23f,out var hit);
            offset=Mathf.Sign(side)*Mathf.Max(0,(hit-pivot).magnitude-.23f);
            return Room(pivot+right*offset,back,range,null);
        }

        float Room(Vector3 pivot,Vector3 back,float range,MotorPool ignore)
        {
            valley.Trace(pivot,back,range,out var hit,ignore);
            return Mathf.Max(.08f,(hit-pivot).magnitude-.23f);
        }
    }
}
