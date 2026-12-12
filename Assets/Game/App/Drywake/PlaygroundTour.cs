using System;
using System.IO;
using Game.Core.Components;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Independent checkpoints. Travel between stations is omitted. All interaction,
    /// motion, support, pose, lens, weather and lighting run through the player.</summary>
    internal sealed partial class PlaygroundTour
    {
        readonly string folder;
        int shot, frame;
        readonly bool sprint, turn;
        float arc;
        float longest,peak;
        uint revision;
        Vector3 start;
        MotorPool ride;
        float yaw;
        internal PlaygroundTour(string path,bool recordSprint=false,bool recordTurn=false,
            bool recordCircuit=false,bool recordFinds=false,bool recordFreight=false,bool recordBowl=false,
            bool recordGorge=false)
        {
            folder=path;
            sprint=recordSprint;
            turn=recordTurn;
            circuit=recordGorge ? new GorgeCircuit() : recordBowl ? new BowlCircuit() :
                recordFreight ? new FreightCircuit() : recordCircuit ? new BrineCircuit() : null;
            finds=recordFinds;
            Directory.CreateDirectory(path);
            Application.runInBackground=true;
            File.WriteAllText(Path.Combine(folder,"seats.tsv"),"ride\tgrid\tseat\ttick\tmetres\tspeed\n");
        }

        internal void Fail(string message) => File.WriteAllText(Path.Combine(folder,"failure.txt"),
            $"Station {shot} frame {frame}   {message}");

        void RideStairs(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            var s=world.Sim;
            if (frame==0)
            {
                sky.SetTime(.194f);
                ride=world.Rides[GarageDesigns.Vandal];
                ride.Place(new Pose(new Vector3(-175,.06f,260),Quaternion.Euler(0,90,0)));
                var driver=ride.Parts.Find(GarageDesigns.Driver);
                world.Step(default);
                if (!s.TryBoard(new SeatRequest(s.Tick,s.Tick,new PersistentId(1),ride,driver),ride,driver))
                    throw new InvalidOperationException("No driver");
                revision=ride.Revision;
                File.WriteAllText(Path.Combine(folder,"run.tsv"),"frame\tposition\tspeed\tair\tboost\tparts\n");
            }
            if (frame>=300)
            {
                if (++frame<304) return;
                bool ok=ride.Revision==revision && s.Active==ride && ride.Body.Position.x>-43 && longest>.25f;
                File.WriteAllText(Path.Combine(folder,"result.txt"),
                    $"{(ok?"PASS":"FAIL")} Vandal  peak {peak:F1} m/s  airborne {longest:F2} s  end {ride.Body.Position}");
                Application.Quit(ok?0:1);
                return;
            }
            look=0;
            pitch=0;
            for (int k=0;k<2;k++)
            {
                var motion=ride.Motion;
                float x=ride.Body.Position.x;
                bool brake=x>10;
                var input=new DriveInput {Throttle=brake ? 0:1,Brake=brake,
                    Boost=x>-92 && x<3, AirControl=Vector3.right};
                world.Step(input);
                longest=Mathf.Max(longest,motion.AirTime);
                peak=Mathf.Max(peak,motion.Speed);
            }
            if (frame%6==0)
                File.AppendAllText(Path.Combine(folder,"run.tsv"),
                    $"{frame}\t{ride.Body.Position}\t{ride.Motion.Speed:F1}\t{ride.Motion.AirTime:F2}\t{ride.Motion.Boosting}\t{ride.Parts.Count}\n");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"sprint"+frame.ToString("D4")+".png"));
            frame++;
        }

        // No camera overrides or pose changes after staging. Turn with the
        // same full-lock keys as a driver, then feed in power to exit.
        void ReverseTurn(Valley world, DayCycle sky)
        {
            var sim = world.Sim;
            if (frame == 0)
            {
                sky.SetTime(.138f);
                ride = sim.Rides[GarageDesigns.Keel];
                ride.Place(new Pose(new Vector3(-174, .04f, 284), Quaternion.Euler(0, -90, 0)));
                world.Step(default);
                var seat = ride.Parts.Find(GarageDesigns.Driver);
                var request = new SeatRequest(sim.Tick, sim.Tick, new PersistentId(1), ride, seat);
                if (!sim.TryBoard(request, ride, seat)) throw new InvalidOperationException("No driver");
                revision = ride.Revision;
                File.WriteAllText(Path.Combine(folder, "turn.tsv"), "frame\tposition\tspeed\tyaw_change\tthrottle\tsteer\n");
            }
            if (frame >= 210)
            {
                if (++frame < 214) return;
                bool ok = sim.Active == ride && ride.Revision == revision && peak > 6 &&
                    arc > 145 && arc < 213 && ride.Motion.Speed > 7 && (ride.Body.Rotation * Vector3.up).y > .85f;
                File.WriteAllText(Path.Combine(folder, "result.txt"),
                    $"{(ok?"PASS":"FAIL")} Keel  reverse {peak:F1} m/s  turn {arc:F1} deg  exit {ride.Motion.Speed:F1} m/s");
                Application.Quit(ok ? 0 : 1);
                return;
            }
            for (int k = 0; k < 2; k++)
            {
                float speed = ride.Motion.Speed;
                peak = Mathf.Max(peak, -speed);
                if (arc > 135) shot = 1;
                // Ease off on the runout before the rock shoulder.
                float pedal = frame < 10 || frame >= 144 ? 0 : shot == 0 ? -1 : 1;
                float steer = frame < 49 ? 0 : shot == 0 ? 1 : speed < -1 || arc > 170 ? 0 : -1;
                if (k == 0 && frame % 3 == 0)
                    File.AppendAllText(Path.Combine(folder, "turn.tsv"),
                        $"{frame}\t{ride.Body.Position}\t{speed:F2}\t{arc:F1}\t{pedal}\t{steer}\n");
                float heading = ride.Body.Yaw;
                world.Step(new DriveInput { Throttle = pedal, Steer = steer, AirControl = new Vector3(pedal, 0, -steer) });
                arc -= Mathf.DeltaAngle(heading, ride.Body.Yaw);
            }
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"turn{frame:D4}.png"));
            frame++;
        }

        internal void Advance(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            var s=world.Sim;
            if (circuit!=null) { Circuit(world,ref look,ref pitch); return; }
            if (finds) { FindShots(world,sky,ref look,ref pitch); return; }
            if (turn) { look=pitch=0; ReverseTurn(world,sky); return; }
            if (sprint) { RideStairs(world,sky,ref look,ref pitch); return; }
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
