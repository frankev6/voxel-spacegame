using System;
using System.IO;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Fixed views of the real workshop on Keel, using the player's normal ray, HUD and renderer.</summary>
    internal sealed class WorkshopStudy
    {
        readonly string folder;
        const int Live = -1;
        readonly (string name, int type, int turn)[] views =
        {
            ("cast",0,0), ("frame",11,1), ("seat",GarageDesigns.Chair,0),
            ("blocked",0,0), ("wheel",GarageDesigns.Wheel,1),
            ("jet",GarageDesigns.Jet,0), ("jet-turned",GarageDesigns.Jet,1),
            ("fitted",Live,0), ("broken",Live,0), ("repaired",Live,0)
        };
        readonly MaterialPropertyBlock coating = new MaterialPropertyBlock();
        Placement jet;
        int frame;
        bool passed = true;
        const int Hold = 6;
        internal bool Building => frame<views.Length*Hold && views[frame/Hold].type!=Live;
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
            var car=valley.Rides[GarageDesigns.Keel];
            if (Building)
            {
                block = Array.IndexOf(PilotHud.Types,shot.type);
                turn = shot.turn;
            }
            else if (frame%Hold==0)
            {
                // Commit the very same preview, then damage only the live
                // installation. Recovery uses the on-foot G, 3 input path.
                if (jet.Ride!=car || jet.Next==null) passed=false;
                else if (shot.name=="fitted")
                {
                    valley.Edit(jet,1);
                    passed &= valley.Sim.Last==car && car.At(jet.Next.Min)==jet.Next;
                }
                else if (shot.name=="broken")
                {
                    passed &= car.Strike(car.Body.Transform(jet.Next.Center),jet.Next.Strength+1,null);
                    valley.Sim.Say("");
                }
                else
                {
                    valley.Step(new DriveInput {Recovery=3});
                    passed &= valley.Sim.OnFoot;
                }
            }
            var eye = new Vector3(1.23f,1.65f,4.65f);
            var target = new Vector3(.125f,.875f,2.75f);
            if (shot.name=="blocked")
            {
                eye = new Vector3(2.60f,1.65f,.125f);
                target = eye + Vector3.left;
            }
            if (shot.name=="wheel")
            {
                if (frame%Hold==0)
                {
                    var wheel=car.Parts.Find(p=>p.Type==shot.type && p.Center.x>0 && p.Center.z>0);
                    if (wheel==null || !car.Strike(car.Body.Transform(wheel.Center),wheel.Strength+1,null))
                        passed=false;
                }
                eye = new Vector3(3.7f,1.65f,2.28f);
                target = new Vector3(1,.875f,1.875f);
            }
            // A repair can move the vehicle. Match the original close-up
            // in its local space so the restored turn is easy to compare.
            eye = car.Body.Transform(eye);
            target = car.Body.Transform(target);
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
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,shot.name+".png"));
            if (shot.type==Live)
            {
                passed &= model && !model.gameObject.activeSelf && !at.Found;
                RecordJet(shot.name);
                return;
            }
            if (shot.name=="jet-turned") jet=at;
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
        }

        void RecordJet(string shot)
        {
            if (jet.Ride==null || jet.Next==null) { passed=false; return; }
            var part=jet.Ride.At(jet.Next.Min);
            Transform installed=null;
            foreach (Transform child in jet.Ride.Root)
                if (child.localPosition==jet.Next.Center && child.gameObject.activeSelf &&
                    child.TryGetComponent<MeshFilter>(out var shape) && shape.sharedMesh.name==GarageDesigns.Jet.ToString())
                    installed=child;

            if (shot=="broken")
                passed &= part==null && !installed;
            else
                passed &= part?.Type==GarageDesigns.Jet && part.Turn==1 &&
                    part.Health==part.Strength && part.Paint==jet.Next.Paint &&
                    (shot=="fitted" ? part==jet.Next : part.Id!=jet.Next.Id) &&
                    installed && installed.localScale==Vector3.one &&
                    Quaternion.Angle(installed.localRotation,Quaternion.Euler(0,90,0))<.1f;
            string key=installed ? installed.GetComponent<MeshFilter>().sharedMesh.name : "";
            File.AppendAllText(Log,$"{shot}\t{key}\t{part?.Turn}\t{installed?.position}\t{installed?.localScale}\t0\t\n");
        }
    }
}
