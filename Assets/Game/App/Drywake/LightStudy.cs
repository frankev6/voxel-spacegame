using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    // Local comparison cameras use the approved Blender lens and camera bases. Live materials,
    // wheel gear, terrain, pilot and time-of-day response all come from the ordinary player.
    internal sealed class LightStudy
    {
        readonly string folder;
        readonly bool movie;
        internal bool Movie => movie;
        int frame;
        bool chase;
        Vector3 mark;
        internal LightStudy(string path,bool record)
        {
            folder=path;
            Directory.CreateDirectory(path);
            movie=record;
            // The first launch on macOS can still be at the saved desktop size.
            Screen.SetResolution(record?1280:2048,record?720:1200,FullScreenMode.Windowed);
            Application.runInBackground=true;
        }

        internal static LightStudy Begin(string[] args)
        {
            int i=Array.IndexOf(args,"-drywakeStudy");
            return i>=0 && i+1<args.Length ? new LightStudy(args[i+1],Array.IndexOf(args,"-drywakeFilm")>=0) : null;
        }

        internal void Advance(Valley world,DayCycle cycle)
        {
            var sim=world.Sim;
            var keel=sim.Rides[0];
            frame++;
            int span=movie ? 180 : 24;
            if (frame>span*2)
            {
                if (frame>span*2+2)
                {
                    File.WriteAllText(Path.Combine(folder,"ink.txt"),cycle.InkFrames.ToString());
                    Application.Quit(cycle.InkFrames>=span*2 ? 0 : 1);
                }
                return;
            }
            int n=(frame-1)%span;
            chase=frame>span;
            if (chase && movie)
            {
                // Drive the real jump line with the ordinary chase camera. Accelerate only the sky clock.
                if (n==0)
                {
                    sim.ReturnHome();
                    keel.Place(Switchyard.Pitch(0));
                    sim.Diver.Position=new Vector3(2.3f,.04f,0);
                    world.Step(new DriveInput { Interact=true,Aim=new Ray(sim.Diver.Position+Vector3.up*1.55f,Vector3.left) });
                    if (sim.Active!=keel || !sim.Driver) throw new InvalidOperationException("Driver must occupy Keel");
                }
                cycle.SetTime(n/(float)(span-1));
                for (int k=0;k<2;k++) world.Step(new DriveInput {Throttle=1,Boost=n>60 && n<88});
                Snap("drive"+n.ToString("D4"));
                return;
            }
            mark=chase ? new Vector3(160,0,41) : new Vector3(153,0,70);
            if (n==0)
            {
                var pos=mark+(chase?new Vector3(-.17f,.03f,1.33f):new Vector3(-1.036f,.03f,-.13f));
                keel.Place(new Pose(pos,Quaternion.Euler(0,chase?-168.2f:46.41f,0)));
                sim.Diver.Position=mark+(chase?new Vector3(-.182f,3.25f,-1.148f):new Vector3(2.26f,.04f,1.675f));
                sim.Diver.Yaw=chase?-225f:-34.95f;
                sim.Diver.Rotation=Quaternion.Euler(0,sim.Diver.Yaw,0);
                if (chase)
                {
                    var truck=sim.Rides[9];
                    truck.Place(new Pose(mark+new Vector3(7.93f,.03f,-12.5f),Quaternion.Euler(0,-176,0)));
                    truck.Body.Velocity=Vector3.back*10;
                    keel.Body.Velocity=Vector3.back*6;
                    sim.Diver.Velocity=Vector3.up*4+Vector3.back*5;
                }
            }
            float phase=movie ? n/(float)(span-1) : n<16 ? 0 : n<20 ? .229f : .5f;
            cycle.SetTime(phase);
            int steps=movie ? 2 : n<=15 ? 1 : 0;
            for (int i=0;i<steps;i++)
                world.Step(new DriveInput {Yaw=sim.Diver.Yaw,Jump=chase});
            if (movie) Snap("park"+n.ToString("D4"));
            else if (!movie && n>=15 && (n&3)==3) Snap((n<16 ? "enamel" : n<20 ? "sundown" : "midnight")+(chase?"-chase":""));
        }

        void Snap(string name)=>ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));

        internal void Lens(Camera eye)
        {
            // Unity's local right points toward -X when looking down -Z. Reflect the stage once.
            if (chase && movie) return;
            if (chase)
            {
                var forward=new Vector3(.128671f,-.137648f,-.982088f);
                var up=new Vector3(-.027116f,.989462f,-.142234f);
                var offset=mark;
                eye.transform.SetPositionAndRotation(offset+new Vector3(-1.04f,4.22f,10.51f),
                    Quaternion.LookRotation(forward,up));
                eye.fieldOfView=48.3414f;
            }
            else
            {
                eye.transform.SetPositionAndRotation(mark+new Vector3(0,1.82f,10),
                    Quaternion.LookRotation(new Vector3(0,-.030985f,-.99952f)));
                eye.fieldOfView=29.6841f;
            }
        }
    }
}
