using System;
using System.IO;
using Game.Core.Components;
using UnityEngine;

namespace Game.App.Drywake
{
    // Staged travel between locations. The actual crossing, road, cuts and call
    // run in one live world. Optional film output keeps every rendered frame.
    internal sealed class ExpeditionStudy
    {
        readonly string folder;
        readonly bool film;
        Vector3 eye, target;
        int shot, frame;
        float fov;
        internal bool Helmet => shot==5 || shot==7;
        bool ok=true;
        string Log => Path.Combine(folder,"journeys.tsv");
        internal static ExpeditionStudy Begin(string[] args)
        {
            int i=Array.IndexOf(args,"-drywakeExpeditions");
            return i>=0 && i+1<args.Length ? new ExpeditionStudy(args[i+1],Array.IndexOf(args,"-drywakeFilm")>=0) : null;
        }

        ExpeditionStudy(string path,bool movie)
        {
            folder=path;
            film=movie;
            Directory.CreateDirectory(path);
            File.WriteAllText(Log,"shot\tframe\ttick\tfeet\tferry\tcarried\tcut\topen\tanswer\tpassed\n");
            Application.runInBackground=true;
        }

        internal void Lens(Camera camera)
        {
            if (fov==0) return;
            camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            camera.fieldOfView=fov;
        }

        void Lens(Vector3 from,Vector3 look,float angle)
        {
            eye=from;
            target=look;
            fov=angle;
        }

        internal void Advance(Valley world,DayCycle sky,ref float yaw,ref float pitch)
        {
            var sim=world.Sim;
            var ferry=world.Rocks.Crossing;
            var j=world.Journeys;
            var keel=world.Rides[GarageDesigns.Keel];
            if (shot==12)
            {
                if (++frame==8)
                {
                    File.WriteAllText(Path.Combine(folder,"result.txt"),ok?"PASS":"FAIL");
                    Application.Quit(ok?0:1);
                }
                return;
            }
            int length=shot==11?290:shot==9?136:shot==5?150:84;
            if (frame==0)
            {
                if (shot!=1) sim.ReturnHome();
                if (shot==0)
                {
                    sim.Diver.Position=ferry.Position+new Vector3(0,.08f,-1);
                    while (sim.Tick<970) world.Step(default);
                }
                if (shot==2)
                {
                    while (sim.Tick<LastCrossing.Leg-280) world.Step(default);
                    sim.Diver.Position=ferry.Position+new Vector3(2.75f,3.3f,7);
                    sim.Diver.Velocity=ferry.Velocity;
                }
                if (shot==3)
                {
                    keel.Place(new Pose(new Vector3(-528,61.08f,425),Quaternion.identity));
                    sim.Diver.Position=new Vector3(-524,61.06f,425);
                }
                if (shot==4) sim.Diver.Position=new Vector3(-526,1.03f,469);
                if (shot==5) sim.Diver.Position=new Vector3(-585,1.03f,481);
                if (shot==6) sim.Diver.Position=new Vector3(-602,1.04f,481);
                if (shot==7) sim.Diver.Position=new Vector3(-632,13.04f,481);
                if (shot==8)
                {
                    keel.Place(new Pose(new Vector3(480,24.5f,320),Quaternion.identity));
                    var seat=keel.Parts.Find(GarageDesigns.Driver);
                    ok &= sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),keel,seat),keel,seat);
                }
                if (shot==9 || shot==10) sim.Diver.Position=BoneChoir.Stage+.04f*Vector3.up;
                if (shot==11)
                {
                    sim.Diver.Position=BoneChoir.Shelf+.04f*Vector3.up;
                    for (int k=0;k<365 && j.Answer<0;k++) world.Step(default);
                    ok &= j.Answer>=0;
                }
                sky.SetTime(shot<3?.192f:shot<8?.04f:shot==8?.16f:shot==11?.38f:.2f);
            }
            float t=(float)frame/length;
            Vector3 mark=shot==5?HighWaterMark.Seal:shot==7?HighWaterMark.Exit:BoneChoir.Plug;
            bool cutting=shot==5 || shot==7 || shot==9;
            bool fire=cutting && frame==length/3;
            if (fire) ok &= world.Rocks.Solid(mark);
            yaw=shot==2?90:shot>=4 && shot<=7?-90:0;
            pitch=Helmet ? Mathf.Atan2(sim.Diver.Position.y+1.649f-mark.y,Mathf.Max(1,sim.Diver.Position.x-mark.x))*Mathf.Rad2Deg : 0;
            if (frame>length/3) pitch=0;
            if (shot==8) pitch=-6;
            for (int k=0;k<(shot==0?8:shot==2?5:2);k++)
            {
                var origin=sim.Diver.Position+Vector3.up*(Helmet?1.649f:1.5f);
                world.Step(new DriveInput { Cut=fire && k==0,Aim=new Ray(origin,(mark-origin).normalized),
                    Throttle=shot==8?1:shot==1 && frame<60?.48f:shot==5 && t>.44f && t<.88f ? 1:0,Yaw=yaw });
            }
            if (fire) ok &= world.RecentCut>0 && !world.Rocks.Solid(mark);
            if (shot<=1) ok &= sim.OnStreet;
            if (shot==2 && frame==length-1) ok &= sim.OnStreet && ferry.Position.x==LastCrossing.East;
            if (shot==5 && frame==length-1) ok &= sim.Diver.Position.x<HighWaterMark.Seal.x-1;
            if (shot==8 && frame==length-1) ok &= sim.Driver && keel.Body.Position.z>324;
            if (shot==11 && frame==140) ok &= j.Answer>0;
            Vector3 p=ferry.Position;
            fov=0;
            switch (shot)
            {
                case 0: Lens(new Vector3(-676,57+3*t,-479),p+Vector3.up*4,38); break;
                case 1: Lens(new Vector3(p.x-.9f,52.1f,sim.Diver.Position.z-3.3f),p+new Vector3(0,2.3f,9),62); break;
                case 2: Lens(p+new Vector3(-.35f,5.83f,6+t),p+new Vector3(8,5,7),59); break;
                case 3: Lens(new Vector3(-525,76+4*t,417+t*3),new Vector3(-525,37-4*t,475),74); break;
                case 4: Lens(new Vector3(-534,4.3f,467+t*3),HighWaterMark.Leak+Vector3.up*.1f,72); break;
                case 6: Lens(new Vector3(-597.5f-t,2.95f,481.5f),new Vector3(-622,3.7f,481),69); break;
                case 9: Lens(new Vector3(478,33,418+2*t),new Vector3(480,35,431),67); break;
                case 10: Lens(new Vector3(478,34,421),BoneChoir.Plug,55); break;
                case 11: Lens(BoneChoir.Shelf+new Vector3(0,2.35f,-5f),new Vector3(486,37,499),56); break;
            }
            if (frame%10==0 || frame==length-1 || fire)
                File.AppendAllText(Log,$"{shot}\t{frame}\t{sim.Tick}\t{sim.Diver.Position}\t{p}\t{sim.OnStreet}\t{world.RecentCut}\t{j.Open}\t{j.Answer}\t{ok}\n");
            if (film || frame==18 || frame==length-6 || frame==length/2 || shot==11 && frame%24==0)
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"route{shot:D2}-{frame:D3}.png"));
            if (++frame==length) { shot++; frame=0; }
        }
    }
}
