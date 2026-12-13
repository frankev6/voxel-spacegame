using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    // -drywakeLake <folder> exercises ordinary simulation from the public slipway.
    internal sealed class LakeStudy
    {
        readonly string path;
        readonly bool film,teaser;
        // An optional sample-accurate lake stem for the private route. The
        // capture player disables MotorAudio. Reuse its DSP at two ticks/frame.
        readonly LakeSound sound;
        readonly byte[] wave;
        uint noiseSeed=617;
        int frame;
        bool good;
        internal bool Helmet => frame>1010 && frame<1180;
        internal LakeStudy(string folder,bool capture,bool shortRun)
        {
            path=folder;
            film=capture;
            teaser=shortRun;
            Directory.CreateDirectory(folder);
            if(film && !teaser)
            {
                sound=new LakeSound();
                wave=new byte[44+1240*1600*2];
            }
            Application.runInBackground=true;
        }

        void RecordWater(DriveSimulation s)
        {
            sound.Follow(s,false);
            int index=44+frame*3200;
            for(int j=0;j<1600;j++)
            {
                noiseSeed=unchecked(noiseSeed*1664525+1013904223);
                float white=(noiseSeed>>8)*(2f/16777216f)-1;
                float sample=sound.Mix(0,white,1f/48000);
                int value=Mathf.RoundToInt(Mathf.Clamp(sample,-.94f,.94f)*32767);
                wave[index++]=(byte)value;
                wave[index++]=(byte)(value>>8);
            }
            if(index!=wave.Length) return;
            using(var file=new BinaryWriter(new MemoryStream(wave)))
            {
                file.Write(0x46464952); file.Write(wave.Length-8); file.Write(0x45564157);
                file.Write(0x20746d66); file.Write(16); file.Write((short)1); file.Write((short)1);
                file.Write(48000); file.Write(96000); file.Write((short)2); file.Write((short)16);
                file.Write(0x61746164); file.Write(wave.Length-44);
            }
            File.WriteAllBytes(Path.Combine(path,"water.wav"),wave);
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
                    float descent=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1200,1290,pt.z));
                    var d=new Vector3(Sounding.Channel(pt.z+13),Mathf.Lerp(-90,-145,descent),1312)-pt;
                    // Coast at the first clear view, then approach the jaw.
                    // The same controls are used for every shell comparison.
                    bool listen=pt.z>1287 && frame<995;
                    drive.Throttle=d.z>.2f && !listen?1:0;
                    drive.Boost=drive.Throttle>0;
                    drive.Yaw=Mathf.Clamp(d.x*4.5f,-51,51);
                    yaw=drive.Yaw;
                    drive.Pitch=Mathf.Clamp(-d.y*4,-49,49);
                    if(listen || d.z<=.2f) yaw=0;
                }
                w.Step(drive);
            }
            if(frame<=415) yaw=frame<=30?33:0;
            pitch=frame<31?11:frame<135?5:frame<360?13:frame<670?0:
                frame<815?Mathf.Lerp(0,32,Mathf.InverseLerp(670,773,frame)):
                frame<995?Mathf.Lerp(32,-4,Mathf.InverseLerp(815,890,frame)):
                Mathf.Lerp(-4,-14,Mathf.InverseLerp(995,1037,frame));
            if(sound!=null) RecordWater(s);
            if(frame%15==0)
                File.AppendAllText(Path.Combine(path,"state.txt"),$"{frame} {s.Diver.Position} {rig.Body.Position} {rig.Body.Yaw} {s.Swimming} {s.WakePhase}\n");
            if(film || frame%25==0 || frame==22) ScreenCapture.CaptureScreenshot(Path.Combine(path,$"lake{frame:D4}.png"));
            good|=teaser ? s.Driver && rig.Body.Position.z>1070 && rig.Body.Position.y< -72 : s.Swimming && s.WakePhase>3 && s.Diver.Position.y< -137 && s.Dread>.85f;
            frame++;
        }
    }
}
