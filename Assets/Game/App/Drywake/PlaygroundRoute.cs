using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class PlaygroundTour
    {
        readonly IDriveCircuit circuit;
        readonly bool finds;
        internal bool Helmet => circuit?.Helmet==true;
        int flush;

        // Use two fixed ticks per frame. The gorge alone stages a broken bridge start.
        // The steering script can change its mind between those steps.
        void Circuit(Valley world,ref float look,ref float pitch)
        {
            if (circuit.Finished)
            {
                if (++flush<4) return;
                File.WriteAllText(Path.Combine(folder,"result.txt"),circuit.Summary);
                Application.Quit(circuit.Passed ? 0 : 1);
                return;
            }
            var sim=world.Sim;
            string log=Path.Combine(folder,"route.tsv");
            if (frame==0) File.WriteAllText(log,"frame\ttick\tstage\tride\tposition\tspeed\n");
            string recovery=null;
            for (int k=0;k<2 && !circuit.Finished;++k)
            {
                if (sim.Tick>BrineCircuit.TickLimit) throw new InvalidOperationException(circuit.Summary);
                var input=circuit.Next(world);
                if (circuit.Finished) break;
                if (input.Recovery!=0) recovery=circuit.Stage;
                world.Step(input);
                look=sim.OnFoot ? input.Yaw : 0;
                pitch=sim.OnFoot ? input.Pitch : 0;
            }
            if (frame%6==0 || circuit.Finished || recovery!=null)
                File.AppendAllText(log,$"{frame}\t{sim.Tick}\t{recovery??circuit.Stage}\t{sim.Active?.Name??"Diver"}\t"+
                    $"{sim.Diver.Position}\t{sim.Diver.Velocity.magnitude:F2}\n");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"route{frame:D4}.png"));
            ++frame;
        }

        // Recover all three swatches from real edits, then inspect them
        // on the same Keel. Stage only the foot approaches between sites.
        void Finishes(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            var sim=world.Sim;
            int id=shot-17;
            if (shot<21)
            {
                var from=LostFreight.Origin(id)+Vector3.back*3.15f;
                if (frame==0)
                {
                    sky.SetTime(0);
                    from.y=world.Dunes.Height(from.x,from.z)+.02f;
                    sim.Diver.Position=from;
                    sim.Diver.Velocity=Vector3.zero;
                }
                Vector3 eye=sim.Diver.Position+Vector3.up*1.55f;
                var aim=new Ray(eye,LostFreight.Seam(id)-eye);
                world.Step(new DriveInput {Cut=frame==1,Aim=aim,Throttle=frame>1 ? 1 : 0});
                look=0;
                pitch=16;
                if (++frame<21) return;
                if ((sim.Colours&(1<<id))==0) throw new InvalidOperationException("No "+LostFreight.Name(id));
            }
            else
            {
                if (shot==21 && frame==0)
                {
                    sim.ReturnHome();
                    sim.Diver.Position=new Vector3(2.3f,.04f,0);
                    var aim=new Ray(sim.Diver.Position+Vector3.up*1.55f,Vector3.left);
                    world.Step(new DriveInput { Interact=true,Aim=aim });
                }
                if (!sim.Driver || sim.Active.Design!=GarageDesigns.Keel)
                    throw new InvalidOperationException("No Keel driver");
                world.Step(new DriveInput {Paint=frame==0});
                look=138;
                pitch=2;
                if (++frame==27)
                {
                    if (sim.Active.Enamel!=id-3) throw new InvalidOperationException("Unexpected finish");
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"coat{id-3}.png"));
                }
                if (frame<30) return;
            }
            shot++;
            frame=0;
        }

        // Static survey from ordinary standing positions. Each view is repeated
        // under all three skies. No study lamps or alternate terrain assets.
        void FindShots(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            if (shot>=18 && shot<24) { Finishes(world,sky,ref look,ref pitch); return; }
            if (shot>=24)
            {
                if (++flush>=4) Application.Quit(0);
                return;
            }
            int n=shot/3;
            string name=n switch { 0=>"ferry",1=>"hoist",2=>"receiver",3=>"ford",4=>"pier",_=>"gorge" };
            string phase=(shot%3) switch { 0=>"day",1=>"dusk",_=>"night" };
            var sim=world.Sim;
            var from=n switch
            {
                0=>new Vector3(514,0,96), 1=>new Vector3(-253,0,-82),
                2=>new Vector3(17,0,274), 3=>new Vector3(-63,0,449),
                4=>new Vector3(-289,0,533), _=>new Vector3(Basin.Gorge(-380)+36,45,-375)
            };
            var target=n switch
            {
                0=>new Vector3(504,14,110), 1=>new Vector3(-270,3,-72),
                2=>new Vector3(24,1,277), 3=>new Vector3(-80,0,490),
                4=>new Vector3(-327,9,485), _=>new Vector3(Basin.Gorge(-350),18,-335)
            };
            if (frame==0)
            {
                sky.SetTime((shot%3) switch { 0=>0,1=>.22f,_=>.50f });
                if (n!=5) from.y=world.Dunes.Height(from.x,from.z);
                sim.Diver.Position=from+Vector3.up*.02f;
                sim.Diver.Velocity=Vector3.zero;
                if (!world.Free(sim.Diver.Position)) throw new InvalidOperationException(name+" blocked");
                var sight=target-from-Vector3.up*1.5f;
                yaw=Mathf.Atan2(sight.x,sight.z)*Mathf.Rad2Deg;
                arc=-Mathf.Asin(sight.normalized.y)*Mathf.Rad2Deg+2;
            }
            look=yaw;
            pitch=arc;
            world.Step(new DriveInput {Yaw=yaw});
            world.Step(new DriveInput {Yaw=yaw});
            if (++frame==16) ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+"-"+phase+".png"));
            if (frame>18) { ++shot; frame=0; }
        }
    }
}
