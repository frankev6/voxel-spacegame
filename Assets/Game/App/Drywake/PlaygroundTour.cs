using System;
using System.IO;
using Game.Core.Components;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Independent checkpoints. Travel between stations is omitted. All interaction,
    /// motion, support, pose, lens, weather and lighting run through the player.</summary>
    internal sealed class PlaygroundTour
    {
        readonly string folder;
        int shot, frame;
        Vector3 start;
        MotorPool ride;
        float yaw;
        internal PlaygroundTour(string path)
        {
            folder=path;
            Directory.CreateDirectory(path);
            Application.runInBackground=true;
            File.WriteAllText(Path.Combine(folder,"seats.tsv"),"ride\tgrid\tseat\ttick\tmetres\tspeed\n");
        }

        internal void Fail(string message) => File.WriteAllText(Path.Combine(folder,"failure.txt"),
            $"Station {shot} frame {frame}   {message}");

        internal void Advance(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            var s=world.Sim;
            if (shot>=14)
            {
                if (++frame>4)
                {
                    File.WriteAllText(Path.Combine(folder,"complete.txt"),"10 approaches, 10 seats, 4 regional samples");
                    Application.Quit(0);
                }
                return;
            }
            bool yard=shot<10;
            if (frame==0)
            {
                s.ReturnHome();
                ride=s.Rides[yard?shot:shot==10?8:shot==11?2:shot==12?6:4];
                sky.SetTime(shot switch { 7 => .5f, 11 => .22f, 13 => .15f, _ => 0 });
                if (!yard)
                {
                    var mark=shot switch {
                        10 => new Vector3(-70,0,98), 11 => new Vector3(Basin.Gorge(-380)+48,45,-380),
                        12 => new Vector3(-156,0,425), _ => new Vector3(456,0,64) };
                    mark.y=shot==11?45:world.Dunes.Height(mark.x,mark.z);
                    ride.Place(new Pose(mark+Vector3.up*.16f,Quaternion.Euler(0,shot==10?-24:shot==11?-90:0,0)));
                    // Isolate the surface test from the ten independent boarding trials.
                    // Start occupied on the bridge, pan, slip and bowl.
                    world.Step(default);
                    var driver = ride.Parts.Find(GarageDesigns.Driver);
                    var request = new SeatRequest(s.Tick,s.Tick,new PersistentId(1),ride,driver);
                    if (!s.TryBoard(request,ride,driver)) throw new InvalidOperationException(ride.Name+" failed to stage");
                    start=ride.Body.Position;
                    look=pitch=0;
                    frame=6;
                    return;
                }
                var socket=GarageDesigns.Seat(ride.Parts.Find(GarageDesigns.Driver));
                bool truck=ride.Design==GarageDesigns.Breakwater;
                var aisle=socket+(truck?Vector3.back:Vector3.right)*3.1f;
                aisle.y=(truck?4.25f:0)+.65f;
                var top=ride.Body.Transform(aisle);
                if (!world.Floor(top,2.5f,out var floor,out _)) throw new InvalidOperationException(ride.Name+" has no approach");
                s.Diver.Position=floor.Point+Vector3.up*.02f;
                if (!world.Free(s.Diver.Position)) throw new InvalidOperationException(ride.Name+" blocked");
                yaw=ride.Body.Yaw+(truck?0:-90);
                start=ride.Body.Position;
            }
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            if (frame<5)
            {
                for (int i=0;i<2;i++) world.Step(new DriveInput {Throttle=1,Yaw=yaw});
                look=yaw; pitch=6;
            }
            else if (frame==5)
            {
                Vector3 eye=s.Diver.Position+Vector3.up*1.56f;
                var aim=new Ray(eye,ride.Body.Transform(GarageDesigns.Seat(seat))+Vector3.up*.41f-eye);
                world.Step(new DriveInput {Interact=true,Aim=aim,Yaw=yaw});
                if (s.Active!=ride || !s.Driver) throw new InvalidOperationException(ride.Name+" could not board at station "+shot);
                look=32; pitch=4;
            }
            else
            {
                for (int i=0;i<2;i++) world.Step(new DriveInput {Throttle=1});
                if (frame==(yard?21:58))
                {
                    float metres=(ride.Body.Position-start).magnitude;
                    if (ride!=s.Active || metres<.08f || ride.LastInput!=s.Tick)
                        throw new InvalidOperationException(ride.Name+" failed to move");
                    string name=yard ? ride.Name : shot switch {10=>"brine",11=>"rim",12=>"salt",_=>"bowl"};
                    File.AppendAllText(Path.Combine(folder,"seats.tsv"),
                        $"{name}\t{ride.Id.Value}\t{seat.Id}\t{s.Tick}\t{metres:F2}\t{ride.Motion.Speed:F2}\n");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));
                }
                if (frame==(yard?23:60))
                {
                    if (yard && !s.Exit(false)) throw new InvalidOperationException(ride.Name+" could not exit");
                    shot++;
                    frame=0;
                    return;
                }
            }
            frame++;
        }
    }
}
