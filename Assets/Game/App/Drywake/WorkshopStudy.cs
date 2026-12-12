using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Fixed views of the real workshop on Keel, using the player's normal ray, HUD and renderer.</summary>
    internal sealed class WorkshopStudy
    {
        readonly string folder;
        readonly (string name, int type, int turn)[] views =
        {
            ("cast",0,0), ("frame",11,1), ("seat",GarageDesigns.Chair,0),
            ("jet",GarageDesigns.Jet,0), ("jet-turned",GarageDesigns.Jet,1),
            ("blocked",0,0), ("wheel",GarageDesigns.Wheel,1)
        };
        readonly MaterialPropertyBlock coating = new MaterialPropertyBlock();
        int frame;
        bool passed = true;
        const int Hold = 6;
        string Log => Path.Combine(folder, "preview.tsv");

        WorkshopStudy(string directory)
        {
            folder = directory;
            Directory.CreateDirectory(folder);
            File.WriteAllText(Log,"shot\tmesh\tturn\tposition\tscale\tvalidity\tissue\n");
            Application.runInBackground = true;
        }

        internal static WorkshopStudy Begin(string[] args)
        {
            int index = Array.IndexOf(args,"-drywakePreview");
            return index>=0 && index+1<args.Length ? new WorkshopStudy(args[index+1]) : null;
        }

        internal void Stage(Valley valley,ref int block,ref int turn,ref float yaw,ref float pitch)
        {
            if (frame>=views.Length*Hold) return;
            var shot = views[frame/Hold];
            block = Array.IndexOf(PilotHud.Types,shot.type);
            turn = shot.turn;
            var eye = new Vector3(1.23f,1.65f,4.65f);
            var target = new Vector3(.125f,.875f,2.75f);
            if (shot.name=="blocked")
            {
                eye = new Vector3(2.60f,1.65f,.125f);
                target = eye + Vector3.left;
            }
            if (shot.name=="wheel")
            {
                var car=valley.Rides[GarageDesigns.Keel];
                if (frame%Hold==0)
                {
                    var wheel=car.Parts.Find(p=>p.Type==shot.type && p.Center.x>0 && p.Center.z>0);
                    if (wheel==null || !car.Strike(car.Body.Transform(wheel.Center),wheel.Strength+1,null))
                        passed=false;
                }
                eye = new Vector3(3.7f,1.65f,2.28f);
                target = new Vector3(1,.875f,1.875f);
            }
            var body = valley.Sim.Diver;
            body.Position = eye-Vector3.up*1.649f;
            body.Save();
            var look = Quaternion.LookRotation(target-eye).eulerAngles;
            yaw = look.y;
            pitch = Mathf.DeltaAngle(0,look.x);
        }

        internal void Record(Placement at,Transform model)
        {
            if (frame>=views.Length*Hold)
            {
                if (++frame==views.Length*Hold+4)
                {
                    File.WriteAllText(Path.Combine(folder,"result.txt"),(passed?"PASS ":"FAIL ")+views.Length+" workshop views");
                    Application.Quit(passed?0:1);
                }
                return;
            }
            var shot = views[frame/Hold];
            if (++frame%Hold!=0) return;
            string key = model && model.gameObject.activeSelf ? model.GetComponent<MeshFilter>().sharedMesh.name : "";
            bool blocked = shot.name=="blocked";
            int snapped = shot.name=="wheel" ? 0 : shot.turn;
            if (model) model.GetComponent<MeshRenderer>().GetPropertyBlock(coating);
            float validity = coating.GetFloat("_Placement");
            passed &= at.Ride?.Design==GarageDesigns.Keel && at.Next?.Type==shot.type &&
                at.Next.Turn==snapped && key==shot.type.ToString() && at.Issue==(blocked?"Seat blocked":"") &&
                validity==(blocked?-1:1) && model.localScale==Vector3.one && model.position==at.Free &&
                Quaternion.Angle(model.rotation,at.Turn*Quaternion.Euler(0,snapped*90,0))<.1f;
            File.AppendAllText(Log,$"{shot.name}\t{key}\t{at.Next?.Turn}\t{model?.position}\t{model?.localScale}\t{validity}\t{at.Issue}\n");
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,shot.name+".png"));
        }
    }
}
