using System;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Optional local player smoke run. Uses the player scene, roads, controls and rendering.</summary>
    internal sealed class DrywakeProof
    {
        readonly string folder;
        int frame;
        float maxAir;
        bool crossed, refit, removal;
        DrywakeProof(string path)
        {
            folder = path;
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
        }

        internal static DrywakeProof Begin(string[] args)
        {
            int i = Array.IndexOf(args,"-drywakeProof");
            return i >= 0 && i+1 < args.Length ? new DrywakeProof(args[i+1]) : null;
        }

        internal void RunStep(Valley valley, ref int tick, ref float yaw, ref float pitch)
        {
            frame++;
            var sim = valley.Sim;
            if (frame == 1)
            {
                // Place a single cast cell on a known exposed face, then remove it again.
                float mass = valley.Mass;
                var ray = new Ray(new Vector3(0.15f,4,.15f), Vector3.down);
                valley.Edit(ray,0);
                refit = Mathf.Abs(valley.Mass - mass - 2.72f) < .01f;
                valley.Edit(ray,-1);
                refit &= Mathf.Abs(valley.Mass - mass) < .01f;
                valley.Notice = "";
            }
            if (frame == 3) Snap("start",sim);
            if (frame == 6) { yaw = -42; pitch = 4; Snap("keel",sim); }
            if (frame <= 7) return;
            yaw = pitch = 0;
            if (tick >= 780 && tick < 804)
            {
                // A fixed close-up outside the main drive. Face the left foot of the arch.
                if (tick == 780)
                {
                    sim.Diver.Position = new Vector3(-21, valley.Height(-21,46)+.05f,46);
                    sim.Diver.Rotation = Quaternion.identity;
                    Snap("basalt-before",sim);
                }
                if (tick == 792)
                {
                    valley.Drill(new Ray(sim.Diver.Position+Vector3.up*1.4f,Vector3.forward));
                    removal = valley.RecentCut > 0;
                    Snap("basalt-after",sim);
                }
                tick+=4;
                return;
            }
            for (int j = 0; j < 4; j++)
            {
                int n = ++tick;
                float before = sim.Car.Position.z;
                valley.Step(new DriveInput { Throttle = n < 700 ? 1 : 0, Interact = n == 700, Jump = n > 705 && n < 751 });
                maxAir = Mathf.Max(maxAir,sim.AirTime);
                float z = sim.Car.Position.z;
                if (before < 39 && z >= 39) Snap("arch",sim);
                if (before < 148 && z >= 148) Snap("flight",sim);
                if (before < 245 && z >= 245) Snap("tunnel",sim);
                if (z > 310) crossed = true;
                if (n == 752) Snap("eject",sim);
            }
            if (tick == 808)
            {
                bool pass = crossed && maxAir > .45f && sim.OnFoot && removal && refit;
                GameLog.Info(LogCategories.Test,"DRYWAKE " + (pass?"PASS":"FAIL") + " air=" + maxAir +
                    " crossed=" + crossed + " mass=" + valley.Mass + " diver=" + sim.OnFoot);
                File.WriteAllText(Path.Combine(folder,"result.txt"),(pass?"PASS":"FAIL")+" air="+maxAir+
                    " crossed="+crossed+" mass="+valley.Mass+" diver="+sim.OnFoot+" refit="+refit+" cut="+valley.RecentCut);
                Application.Quit(pass ? 0 : 1);
            }
        }
        void Snap(string key, DriveSimulation sim)
        {
            GameLog.Info(LogCategories.Test,key+" at "+sim.Car.Position+" speed="+sim.Speed);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,key+".png"));
        }
    }
}
