using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    // -drywakeLake <folder> exercises ordinary simulation from the public slipway.
    internal sealed class LakeStudy
    {
        readonly string path;
        readonly bool film,teaser,swallow;
        const int LongDive=2775;
        // An optional sample-accurate lake stem for the private route. The
        // capture player disables MotorAudio. Reuse its DSP at two ticks/frame.
        readonly LakeSound sound;
        readonly byte[] wave;
        uint noiseSeed=617;
        int frame;
        bool good;
        internal bool Helmet => swallow ? frame>=1530 && frame<1660 || frame>=2140 && frame<2260 : frame>1010 && frame<1180;
        internal LakeStudy(string folder,bool capture,bool shortRun,bool inside=false)
        {
            path=folder;
            film=capture;
            teaser=shortRun;
            swallow=inside && !teaser;
            Directory.CreateDirectory(folder);
            if(film && !teaser)
            {
                sound=new LakeSound();
                wave=new byte[44+(swallow?LongDive:1240)*1600*2];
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

        // Fly the whole route with ordinary input. The camera turns back to
        // see the seal, visits the four wrecks, then follows the swimmer on the return.
        void Passage(DriveSimulation s,ref DriveInput drive,ref float yaw)
        {
            var p=s.Diver.Position;
            Vector3 Recovery(int i)=>Forge.Drift(i)+new Vector3(i%2==0?.68f:-.68f,.16f,-1.28f);
            Vector3 goal=frame<894 ? new Vector3(110,-116,1262):
                frame<946 ? new Vector3(110,-130,1285):
                frame<1130 ? new Vector3(110,-135,1300) :
                frame<1295 ? new Vector3(113,-134,1361) :
                frame<1420 ? new Vector3(116,-132,1362) :
                frame<1510 ? new Vector3(117,-126,1380) :
                frame<1665 ? Recovery(0) :
                frame<1710 ? new Vector3(103,-127,1394) :
                frame<1865 ? Recovery(1) :
                frame<1910 ? new Vector3(107,-123,1409) :
                frame<2065 ? Recovery(2) :
                frame<2110 ? new Vector3(112,-123,1424) :
                frame<2270 ? Recovery(3) :
                frame<2340 ? new Vector3(108,-126,1410) :
                frame<2420 ? new Vector3(117,-126,1380) :
                frame<2505 ? new Vector3(113,-132,1360) :
                frame<2625 ? new Vector3(110,-134,1349) :
                new Vector3(110,-134,1302);
            Vector3 aim=goal-p;
            float distance=aim.magnitude;
            float look=180*SmoothStep01(1210,1254)*(1-SmoothStep01(1375,1410));
            look-=28*SmoothStep01(1510,1550);
            look-=27*SmoothStep01(1650,1680);
            look+=75*SmoothStep01(1710,1760);
            look+=50*SmoothStep01(1850,1890);
            look-=90*SmoothStep01(1920,1975);
            look-=23*SmoothStep01(2050,2090);
            look+=65*SmoothStep01(2110,2165);
            look+=158*SmoothStep01(2260,2310);
            yaw=look;
            drive.Yaw=look;
            drive.Throttle=drive.Steer=0;
            drive.Boost=false;
            if(distance>.38f)
            {
                var motion=Quaternion.Euler(0,-look,0)*aim.normalized;
                float weight=Mathf.Clamp01(distance*.52f);
                drive.Pitch=Mathf.Clamp(-Mathf.Atan2(motion.y,Mathf.Abs(motion.z))*Mathf.Rad2Deg,-74,74)
                    *(motion.z<0?-1:1);
                drive.Throttle=(motion.z<0?-1:1)*new Vector2(motion.y,motion.z).magnitude*weight;
                drive.Steer=motion.x*weight;
                drive.Boost=distance>4.8f;
                drive.Dive=motion.y<-.87f;
                drive.Jump=motion.y>.87f;
            }
            int time=frame-1585;
            drive.Interact=time>=0 && time<670 && time%200 is 0 or 32 or 64 &&
                s.Maw.Nearest>=0 && (s.Tick&1)==0;
        }

        float SmoothStep01(int start,int stop)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,stop,frame));

        void RecordPassage(DriveSimulation s)
        {
            var p=s.Diver.Position;
            if(frame%10==0)
                File.AppendAllText(Path.Combine(path,"forge.tsv"),
                    $"{frame}\t{p.x:F2}\t{p.y:F2}\t{p.z:F2}\t{s.Maw.Aperture:F3}\t{s.Maw.Swallowed}\t{s.Maw.Sealed}\t{s.Maw.Returning}\t{s.Maw.Count}\n");
            good=s.Swimming && s.Maw.Count==Forge.Finds && p.z<Forge.Lip-4 && frame>2655;
        }

        internal void Advance(Valley w,ref float yaw,ref float pitch)
        {
            var s=w.Sim;
            if(frame==0) s.LakeVisit();
            int end=teaser?450:swallow?LongDive:1240;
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
                    // The short study stops in front of the teeth.
                    bool listen=pt.z>1287 && frame<995;
                    drive.Throttle=d.z>.2f && !listen?1:0;
                    drive.Boost=drive.Throttle>0;
                    drive.Yaw=Mathf.Clamp(d.x*4.5f,-51,51);
                    yaw=drive.Yaw;
                    drive.Pitch=Mathf.Clamp(-d.y*4,-49,49);
                    if(listen || d.z<=.2f) yaw=0;
                }
                if(swallow && frame>=780 && s.Swimming) Passage(s,ref drive,ref yaw);
                w.Step(drive);
            }
            if(frame<=415) yaw=frame<=30?33:0;
            pitch=frame<31?11:frame<135?5:frame<360?13:frame<670?0:
                frame<815?Mathf.Lerp(0,32,Mathf.InverseLerp(670,773,frame)):
                frame<995?Mathf.Lerp(32,-4,Mathf.InverseLerp(815,890,frame)):
                Mathf.Lerp(-4,-14,Mathf.InverseLerp(995,1037,frame));
            if(swallow && frame>=780)
            {
                pitch=Mathf.Lerp(32,-7,SmoothStep01(780,837))-3*SmoothStep01(894,959)+10*SmoothStep01(1100,1170);
                pitch-=8*SmoothStep01(1240,1270)*(1-SmoothStep01(1370,1410));
                pitch+=22*SmoothStep01(1480,1545)*(1-SmoothStep01(1640,1690));
                pitch+=24*SmoothStep01(1700,1750)*(1-SmoothStep01(1850,1890));
                pitch+=19*SmoothStep01(1920,1960)*(1-SmoothStep01(2050,2090));
                pitch+=23*SmoothStep01(2100,2150)*(1-SmoothStep01(2255,2290));
                if(frame>=2340) pitch=8*(1-SmoothStep01(2495,2545));
            }
            if(sound!=null) RecordWater(s);
            if(frame%15==0)
                File.AppendAllText(Path.Combine(path,"state.txt"),$"{frame} {s.Diver.Position} {rig.Body.Position} {rig.Body.Yaw} {s.Swimming} {s.WakePhase}\n");
            if(film || frame%25==0 || frame==22) ScreenCapture.CaptureScreenshot(Path.Combine(path,$"lake{frame:D4}.png"));
            good|=teaser ? s.Driver && rig.Body.Position.z>1070 && rig.Body.Position.y< -72 : s.Swimming && s.WakePhase>3 && s.Diver.Position.y< -137 && s.Dread>.85f;
            if(swallow) RecordPassage(s);
            frame++;
        }
    }
}
