using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    internal sealed partial class PlaygroundTour
    {
        readonly BrineCircuit circuit;
        readonly bool finds;
        internal bool Helmet => circuit?.Stage=="Bore south";
        int flush;

        // Continuous input from the real spawn, two fixed steps per film frame.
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
            for (int k=0;k<2 && !circuit.Finished;++k)
            {
                if (sim.Tick>BrineCircuit.TickLimit) throw new InvalidOperationException(circuit.Summary);
                var input=circuit.Next(world);
                if (circuit.Finished) break;
                world.Step(input);
                look=sim.OnFoot ? input.Yaw : 0;
                pitch=sim.OnFoot ? input.Pitch : 0;
            }
            if (frame%6==0 || circuit.Finished)
                File.AppendAllText(log,$"{frame}\t{sim.Tick}\t{circuit.Stage}\t{sim.Active?.Name??"Diver"}\t"+
                    $"{sim.Diver.Position}\t{sim.Diver.Velocity.magnitude:F2}\n");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"route{frame:D4}.png"));
            ++frame;
        }

        // Static survey from ordinary standing positions. Each view is repeated
        // under all three skies. No study lamps or alternate terrain assets.
        void FindShots(Valley world,DayCycle sky,ref float look,ref float pitch)
        {
            if (shot>=18)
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
                0=>new Vector3(489,0,98), 1=>new Vector3(-253,0,-82),
                2=>new Vector3(17,0,274), 3=>new Vector3(-63,0,449),
                4=>new Vector3(-295,0,516), _=>new Vector3(Basin.Gorge(-380)+165,45,-380)
            };
            var target=n switch
            {
                0=>new Vector3(501,14,110), 1=>new Vector3(-270,3,-72),
                2=>new Vector3(24,1,277), 3=>new Vector3(-80,0,490),
                4=>new Vector3(-327,5,485), _=>new Vector3(Basin.Gorge(-380),20,-350)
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
