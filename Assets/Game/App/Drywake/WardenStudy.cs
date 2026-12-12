using System;
using System.IO;
using Game.Core.Components;
using UnityEngine;

namespace Game.App.Drywake
{
    // Three player checkpoints. Stage only the starting position and feed a scripted look
    // through the chase lens. The normal simulation decides every shot and hit.
    internal sealed class WardenStudy
    {
        readonly string folder;
        int frame, startFired, startStrikes, startDefeated;
        bool ok=true;
        const int Length=174;
        MotorPool ride;
        string Log => Path.Combine(folder,"wardens.tsv");

        internal static WardenStudy Begin(string[] args)
        {
            int i=Array.IndexOf(args,"-drywakeWardens");
            return i<0 || i+1>=args.Length ? null : new WardenStudy(args[i+1]);
        }

        WardenStudy(string path)
        {
            folder=path;
            Directory.CreateDirectory(path);
            File.WriteAllText(Log,"frame\ttick\tride\tage\tfired\talive\tfirstHP\tstrikes\tposition\n");
            Application.runInBackground=true;
        }

        internal void Play(Valley world,DayCycle sky,Ray lens,ref float yaw,ref float pitch)
        {
            int section=frame/Length,n=frame%Length;
            var sim=world.Sim;
            var f=world.Patrol;
            if (section>=3)
            {
                if (++frame==3*Length+6)
                {
                    ok &= f.Strikes>0;
                    File.WriteAllText(Path.Combine(folder,"result.txt"),
                        $"{(ok?"PASS":"FAIL")}   defeated {f.Defeated}   vehicle hits {f.Strikes}   emissions {f.Fired}");
                    Application.Quit(ok?0:1);
                }
                return;
            }
            if (n==0)
            {
                if (!sim.OnFoot) sim.Exit(true);
                world.Step(default);
                ride=world.Rides[GarageDesigns.Ballast+section];
                var pos=new Vector3(-175,.08f,260+section*8);
                ride.Place(new Pose(pos,Quaternion.Euler(0,90,0)));
                var driver=ride.Parts.Find(GarageDesigns.Driver);
                ok &= sim.TryBoard(new SeatRequest(sim.Tick,sim.Tick,new PersistentId(1),ride,driver),ride,driver);
                yaw=0;
                pitch=-6;
                // Clear the forced exit notice from the previous staged setup.
                sim.Say(ride.Name);
                startFired=f.Fired;
                startDefeated=f.Defeated;
                startStrikes=f.Strikes;
                sky.SetTime(section==0?.19f:section==1?.45f:.52f);
            }
            for (int k=0;k<2;k++)
            {
                world.Step(new DriveInput {Aim=lens, Patrol=n==10 && k==0,
                    Fire=n>=21 && (section!=2 || n==21), Throttle=n>116 && n<150?.45f:0});
            }
            if (n==10) ok &= f.Alive==3;
            if (n>=10 && f.Alive>0)
            {
                var d=Array.Find(f.Wing,v=>v.Health>0);
                var angles=Quaternion.LookRotation(d.Position-lens.origin).eulerAngles;
                yaw=Mathf.MoveTowardsAngle(yaw,angles.y-ride.Body.Yaw,2);
                pitch=Mathf.MoveTowardsAngle(pitch,Mathf.DeltaAngle(0,angles.x)-2,1);
            }
            if (n==Length-1)
            {
                ok &= f.Defeated>startDefeated;
                ok &= f.Fired>startFired && f.Wing[0].Health==0 && sim.Driver;
            }
            if (n%3==0 || n==Length-1)
                File.AppendAllText(Log,$"{frame}\t{sim.Tick}\t{ride.Name}\t{f.Age}\t{f.Fired-startFired}\t{f.Alive}\t{f.Wing[0].Health}\t{f.Strikes-startStrikes}\t{ride.Body.Position}\n");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"wardens{frame:D4}.png"));
            frame++;
        }
    }
}
