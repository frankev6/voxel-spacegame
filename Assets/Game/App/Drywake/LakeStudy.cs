using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    // -drywakeLake <folder> exercises ordinary simulation from the public slipway.
    internal sealed class LakeStudy
    {
        readonly string path;
        readonly bool film,teaser;
        int frame;
        bool good;
        internal bool Helmet => frame>1010 && frame<1180;
        internal LakeStudy(string folder,bool capture,bool shortRun)
        {
            path=folder;
            film=capture;
            teaser=shortRun;
            Directory.CreateDirectory(folder);
            Application.runInBackground=true;
        }

        internal void Advance(Valley w,ref float yaw,ref float pitch)
        {
            var s=w.Sim;
            if(frame==0) s.LakeVisit();
            int end=teaser?450:1240;
            if(frame>=end)
            {
                if(frame++==end+9) Application.Quit(good?0:2);
                return;
            }
            var rig=s.Rides[GarageDesigns.Lantern];
            var eye=s.Diver.Position+Vector3.up*1.56f;
            var aim=new Ray(eye,rig.Body.Transform(GarageDesigns.Seat(rig.Parts.Find(GarageDesigns.Driver)))+Vector3.up*.41f-eye);
            for(int i=0;i<2;i++)
            {
                var p=rig.Body.Position;
                bool go=p.z<1095;
                float course=Mathf.Clamp((110-p.x)*3,-16,16);
                float heading=Mathf.DeltaAngle(rig.Body.Yaw,course);
                bool enter=frame==30 && i==0;
                var drive=new DriveInput{Interact=enter,Aim=aim,Yaw=33};
                if(frame>35 && s.Driver)
                {
                    drive.Throttle=go?(p.z>1030?.72f:1):0;
                    drive.Boost=p.z>891 && p.z<1010;
                    drive.Brake=!go;
                    drive.Steer=Mathf.Clamp(heading*.056f,-1,1);
                    drive.AirControl=Vector3.down*(p.z>905 && p.y> -84?1:0);
                    if(frame>415 && !go && i==0) drive.Interact=true;
                }
                else if(frame>415 && s.OnFoot)
                {
                    var pt=s.Diver.Position;
                    var d=new Vector3(Sounding.Channel(pt.z+13),-90,1333)-pt;
                    drive.Throttle=d.z>0?1:0;
                    drive.Boost=true;
                    drive.Yaw=Mathf.Clamp(d.x*4.5f,-51,51);
                    yaw=drive.Yaw;
                    drive.Pitch=Mathf.Clamp(-d.y*3,-26,26);
                }
                w.Step(drive);
            }
            if(frame<=415) yaw=frame<=30?33:0;
            pitch=frame<31?11:frame<135?5:frame<360?13:frame<950?0:-6;
            if(frame%15==0)
                File.AppendAllText(Path.Combine(path,"state.txt"),$"{frame} {s.Diver.Position} {rig.Body.Position} {rig.Body.Yaw} {s.Swimming} {s.WakePhase}\n");
            if(film || frame%25==0 || frame==22) ScreenCapture.CaptureScreenshot(Path.Combine(path,$"lake{frame:D4}.png"));
            good|=teaser ? s.Driver && rig.Body.Position.z>1070 && rig.Body.Position.y< -72 : s.Swimming && s.WakePhase>3;
            frame++;
        }
    }
}
