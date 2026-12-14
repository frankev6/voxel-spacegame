using System;
using System.IO;
using Game.Core;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>Bounded local capture. Start from the real spawn and move with the same fixed input path.</summary>
    internal sealed class DrywakeProof
    {
        readonly string folder;
        readonly bool film, markets, molter, molterCheck;
        internal readonly int Width, Height, StepsPerFrame;
        int frame, state, seconds;
        bool exchange, crossed, secondLens, resetForRun;
        bool left, right;
        int nearFrames;
        float air;
        internal bool Hide => molter || frame>2;
        internal bool Hidden;
        DrywakeProof(string path,string[] args)
        {
            folder=path;
            molter=Array.IndexOf(args,"-drywakeMolter")>=0;
            molterCheck=molter && Array.IndexOf(args,"-drywakeMolterCheck")>=0;
            markets=!molter && Array.IndexOf(args,"-drywakeMarkets")>=0;
            film=!molter && !markets && Array.IndexOf(args,"-drywakeFilm")>=0;
            bool draft=Array.IndexOf(args,"-drywakeDraft")>=0;
            bool review=!film && Array.IndexOf(args,"-drywakeReview")>=0;
            Width=draft ? 960 : review ? 1920 : 1280;
            Height=Width*9/16;
            StepsPerFrame=film && Array.IndexOf(args,"-drywakeFilm15")<0 ? 2 : 4;
            Directory.CreateDirectory(folder);
            if (markets) Directory.CreateDirectory(Path.Combine(folder,"molter"));
            Application.runInBackground=true;
        }
        internal static DrywakeProof Begin(string[] args)
        {
            int i=Array.IndexOf(args,"-drywakeProof");
            if (i<0) i=Array.IndexOf(args,"-drywakeMolter");
            return i>=0 && i+1<args.Length ? new DrywakeProof(args[i+1],args) : null;
        }

        internal void RunStep(Valley valley,ref float yaw,ref float pitch,ref bool first)
        {
            var s=valley.Sim;
            frame++;
            if (molter)
            {
                first=true;
                MolterRoute(valley,ref yaw,ref pitch);
                return;
            }
            if (markets)
            {
                MarketRoute(valley,ref yaw,ref pitch);
                return;
            }
            if (secondLens)
            {
                secondLens=false;
                first=true;
                Snap("driver");
                return;
            }
            if (resetForRun)
            {
                // Start the independent regression on a new render frame after the transfer film ends.
                resetForRun=false;
                s.ReturnHome();
                var keel=s.Rides[0];
                keel.Place(Switchyard.Pitch(0));
                s.Diver.Position=new Vector3(2.3f,.04f,0);
                var seat=keel.Parts.Find(GarageDesigns.Driver);
                valley.Step(new DriveInput {Interact=true,Aim=new Ray(s.Diver.Position+Vector3.up*1.55f,Vector3.left)});
                if (s.Active!=keel || s.Seat!=seat) { End(false,"regression entry"); return; }
                state++; seconds=0; yaw=pitch=0;
            }
            if (film && state<4) ScreenCapture.CaptureScreenshot(Path.Combine(folder,FramePath()));
            if (frame==2) Snap("start");
            if (frame==6) Snap("yard");
            if (frame<10) return;
            for (int j=0;j<StepsPerFrame;j++)
            {
                seconds++;
                var input=new DriveInput();
                var d=s.Diver.Position;
                if (state==0 || state==2)
                {
                    bool bike=state==2;
                    var ride=s.Rides[bike?6:0];
                    var approach=ride.Body.Transform(bike ? new Vector3(-1,0,0) : new Vector3(2.12f,0,-.28f));
                    var delta=Vector3.ProjectOnPlane(approach-d,Vector3.up);
                    var seat=ride.Parts.Find(p=>GarageDesigns.IsSeat(p.Type)&&GarageDesigns.Driver(p));
                    if (seat==null) { End(false,"missing seat"); return; }
                    Vector3 aim=ride.Body.Transform(GarageDesigns.Seat(seat))+Vector3.up*.45f;
                    var origin=d+Vector3.up*1.55f;
                    input.Aim=new Ray(origin,aim-origin);
                    input.Yaw=yaw=Mathf.Atan2(aim.x-d.x,aim.z-d.z)*Mathf.Rad2Deg;
                    pitch=Mathf.Clamp(Vector3.SignedAngle(Vector3.forward,Quaternion.Euler(0,-yaw,0)*(aim-origin),Vector3.right)-8,-16,22);
                    var dir=Quaternion.Euler(0,-yaw,0)*Vector3.ClampMagnitude(delta*1.6f,1);
                    input.Throttle=dir.z;
                    input.Steer=dir.x;
                    input.Interact=delta.magnitude<1.4f && s.DiverGrounded &&
                        s.FindSeat(input.Aim,out var picked,out var target) && picked==ride && target==seat;
                }
                else if (state==1)
                {
                    input.Throttle=seconds<40 ? .73f : 0;
                    input.Interact=seconds==69;
                    if (seconds==34) Snap("keel");
                }
                else if (state==3)
                {
                    input.Throttle=.8f;
                    if (seconds==48) Snap("needle");
                }
                else if (state==4) input.Throttle=1;
                valley.Step(input);
                if (s.Tick%60==0)
                    File.AppendAllText(Path.Combine(folder,"ticks.txt"),s.Tick+" "+state+" "+s.Diver.Position+" "+s.Active?.Name+
                        " "+s.Rides[0].Body.Position+" "+s.Message+"\n");
                if ((state==0 || state==2) && s.Driver)
                {
                    state++; seconds=0; yaw=pitch=0;
                    if (state==3) exchange=s.Active.Design==6 && s.Rides[0].Body.Position.z>.1f;
                }
                if (state==1 && s.OnFoot) { Snap("eject"); state++; seconds=0; }
                if (state==3 && seconds>=122)
                {
                    resetForRun=true;
                    return;
                }
                if (state==4)
                {
                    float z=s.Rides[0].Body.Position.z;
                    air=Mathf.Max(air,s.Rides[0].Motion.AirTime);
                    if (z>=34 && !Have("arch")) Snap("arch");
                    if (z>=139 && !Have("flight")) Snap("flight");
                    if (z>=173 && !Have("landing"))
                    {
                        Snap("landing");
                        secondLens=true;
                        return;
                    }
                    if (z>209) first=false;
                    if (z>=263 && !Have("tunnel")) Snap("tunnel");
                    if (z>307 || seconds>1250)
                    {
                        crossed=z>307;
                        s.ReturnHome();
                        s.Diver.Position=new Vector3(-20,.009f,46);
                        s.Diver.Save();
                        first=true; yaw=pitch=0;
                        state++; seconds=0;
                        Snap("basalt-before");
                        return;
                    }
                }
                if (state==5 && seconds==8)
                {
                    valley.Step(new DriveInput {Cut=true,Aim=new Ray(s.Diver.Position+Vector3.up*1.649f,Vector3.forward)});
                    Snap("basalt-after");
                }
                if (state==5 && seconds>=24)
                {
                    End(exchange && crossed && air>.35f && valley.RecentCut>0,
                        "exchange="+exchange+" crossed="+crossed+" air="+air+" cut="+valley.RecentCut);
                    return;
                }
                if (state<4 && s.Tick>950) { End(false,"handoff "+state+" at "+s.Diver.Position+" "+s.Message); return; }
            }
        }

        // -drywakeMolter <folder>. The check also records the 456-tick walk
        // from shortcut four, without a cut or a reset at the first gaze frame.
        void MolterRoute(Valley valley,ref float yaw,ref float pitch)
        {
            var sim=valley.Sim;
            var stop=MarketWalk.Stop(4);
            int shot=frame-1-(molterCheck?114:8);
            if (frame==1)
            {
                if (!sim.VisitMarket(4)) { End(false,"Molter approach obstructed"); return; }
                yaw=stop.Yaw;
            }
            if (shot<0 && !molterCheck)
            {
                pitch=-15;
                for (int i=0;i<57;i++) valley.Step(new DriveInput { Yaw=yaw, Throttle=1 });
                return;
            }
            var at=sim.Diver.Position-stop.Origin;
            int length=molterCheck?180:132;
            if (shot==length)
            {
                bool settled=sim.OnFoot && sim.DiverGrounded && Mathf.Abs(at.x)<1 && Mathf.Abs(at.z-16.95f)<1;
                bool passed=left && right && nearFrames>=75 && settled;
                if (!molterCheck || !passed)
                {
                    End(passed,$"Molter walk left={left} right={right} nearFrames={nearFrames} settled={settled}");
                    return;
                }
            }
            if (shot>=length)
            {
                MolterChecks(valley,stop,shot-length,ref yaw,ref pitch);
                return;
            }

            // Let the offer start before crossing. Steer towards a shallow arc
            // through the actual foot solver and pause at the centre on return.
            for (int i=0;i<StepsPerFrame;i++)
            {
                float t=(shot*StepsPerFrame+i)*DriveSimulation.TickDelta;
                float x=6.2f*Mathf.Sin(2*Mathf.PI*Mathf.InverseLerp(2.6f,8,t));
                var delta=new Vector3(x-at.x,0,16.95f-.032f*x*x-at.z);
                var move=Quaternion.Euler(0,-yaw,0)*Vector3.ClampMagnitude(delta,1);
                valley.Step(new DriveInput { Yaw=yaw, Steer=move.x, Throttle=move.z });
                at=sim.Diver.Position-stop.Origin;
                yaw=180+Mathf.Atan2(at.x+.84f,at.z-5.19f)*Mathf.Rad2Deg;
            }
            float range=new Vector2(at.x+.84f,at.z-5.19f).magnitude;
            pitch=-Mathf.Atan2(6.33f,range)*Mathf.Rad2Deg;
            if (shot<0)
            {
                // Look up the lit arches, then settle on the face.
                float bend=1+shot/32f;
                yaw=Mathf.SmoothStep(stop.Yaw,yaw,bend);
                pitch=Mathf.SmoothStep(-20,pitch,bend);
            }
            else
            {
                // Follow the amber seed while it unfolds on our left.
                yaw-=Mathf.SmoothStep(0,7,(shot-30)/15f)-Mathf.SmoothStep(0,7,(shot-82)/15f);
            }
            if (shot==0 && Mathf.Abs(at.z-24)>2) { End(false,"Molter approach short at "+at); return; }
            if (sim.DiverGrounded && at.z>12 && at.z<17.5f)
            {
                nearFrames++;
                left|=at.x>5;
                right|=at.x< -5;
            }
            string sequence=shot<0?"approach":"gaze";
            int index=shot<0?frame-1:shot;
            string trace=Path.Combine(folder,sequence+".tsv");
            if (index==0)
            {
                File.WriteAllText(trace,"frame\ttick\tx\ty\tz\tyaw\tpitch\tgrounded\n");
                File.WriteAllText(Path.Combine(folder,sequence+".fps"),"15\n");
            }
            var p=sim.Diver.Position;
            File.AppendAllText(trace,FormattableString.Invariant(
                $"{index}\t{sim.Tick}\t{p.x:F3}\t{p.y:F3}\t{p.z:F3}\t{yaw:F2}\t{pitch:F2}\t{sim.DiverGrounded}\n"));
            Snap($"{sequence}{index:D4}");
        }

        // Optional stills after the continuous film. Stage only the close start
        // and the retreat. Six ticks per view stay within the rig's 0.1 s step.
        void MolterChecks(Valley valley,MarketWalk stop,int step,ref float yaw,ref float pitch)
        {
            var sim=valley.Sim;
            string checks=Path.Combine(folder,"checks");
            string trace=Path.Combine(checks,"poses.tsv");
            if (step==0)
            {
                Directory.CreateDirectory(checks);
                File.WriteAllText(trace,"step\ttick\tx\ty\tz\tyaw\tpitch\tgrounded\tstaged\tstill\n");
            }
            // The last two inspection views are separate from the film.
            // Stage the Diver in the air to inspect both sides of the cave.
            if (step==119 || step==120)
            {
                bool front=step==119;
                sim.Diver.Position=stop.Origin+(front?new Vector3(31,31,108):new Vector3(-43,42,-43));
                sim.Diver.Save();
                yaw=front?211:32;
                pitch=front?19:26;
                valley.Step(new DriveInput {Yaw=yaw});
                Snap(Path.Combine("checks",front?"entrance":"rear"));
                return;
            }
            if (step==121) { End(true,"Molter walk, idle, close crossing, flight and retreat"); return; }
            bool stage=step==40 || step==105;
            if (stage)
            {
                var start=new MarketWalk(stop.Name,stop.Origin.x+(step==40?9.75f:0),
                    stop.Origin.z,step==40?11.6f:33,stop.Pitch);
                if (!sim.VisitMarket(4,start)) { End(false,"Blocked Molter check "+step); return; }
            }
            var move=step>=50 && step<77 ? Quaternion.Euler(0,-yaw,0)*Vector3.left : Vector3.zero;
            for (int i=0;i<6;i++)
                valley.Step(new DriveInput { Yaw=yaw, Steer=move.x, Throttle=move.z,
                    Jump=step>=87 && step<105, JumpEdge=step==87 && i==0 });

            var p=sim.Diver.Position;
            var at=p-stop.Origin;
            var aim=new Vector3(-.84f,7.98f,5.19f)-at-Vector3.up*1.649f;
            yaw=180+Mathf.Atan2(-aim.x,-aim.z)*Mathf.Rad2Deg;
            pitch=-Mathf.Atan2(aim.y,new Vector2(aim.x,aim.z).magnitude)*Mathf.Rad2Deg;
            bool grounded=sim.DiverGrounded;
            var (still,reached)=step switch
            {
                13 or 26 or 39 => ("idle"+step,grounded && Mathf.Abs(at.x)<1),
                49 => ("left",grounded && at.x>8 && at.z<13),
                63 => ("close",grounded && Mathf.Abs(at.x)<2 && at.z<13),
                86 => ("right",grounded && at.x< -8 && at.z<13),
                104 => ("high",sim.Flying && at.y>10),
                105 or 108 or 117 => ("retreat"+step,grounded && at.z>30),
                _ => ("",true)
            };
            File.AppendAllText(trace,FormattableString.Invariant(
                $"{step}\t{sim.Tick}\t{p.x:F3}\t{p.y:F3}\t{p.z:F3}\t{yaw:F2}\t{pitch:F2}\t{grounded}\t{stage}\t{still}\n"));
            if (!reached || !sim.OnFoot) { End(false,"Missed Molter check "+step+" at "+at); return; }
            if (still.Length>0) Snap(Path.Combine("checks",still));
        }

        void MarketRoute(Valley valley,ref float yaw,ref float pitch)
        {
            var sim=valley.Sim;
            int index=(frame-1)/18+1, step=(frame-1)%18;
            if (index>MarketWalk.Count)
            {
                sim.ReturnHome();
                End(sim.DiverGrounded,"Eight market approaches and return");
                return;
            }
            var stop=MarketWalk.Stop(index);
            if (step==0 && !sim.VisitMarket(index)) { End(false,stop.Name+" obstructed"); return; }
            yaw=stop.Yaw;
            pitch=step<10?stop.Pitch:-27;
            if (step>=5 && step<=13)
            {
                // Skip rendering intermediate ticks. The ordinary on-foot solver still walks the full approach.
                int ticks=RoundSteps(step-4)-RoundSteps(step-5);
                for(int i=0;i<ticks;i++) valley.Step(new DriveInput { Yaw=yaw, Throttle=1 });
            }
            else valley.Step(new DriveInput { Yaw=yaw });
            if (step==4) Snap(index+"-approach");
            // Reuse the same walk and shoulder camera. Turn back only after the counter shot.
            if (index==4)
            {
                if (step==9) { pitch=-17; Snap(Path.Combine("molter","path")); }
                if (step==12) Snap(Path.Combine("molter","hero"));
                if (step==16) { yaw=stop.Yaw-180; pitch=-10; Snap(Path.Combine("molter","reverse")); }
            }
            if (step!=15) return;
            Vector3 at=sim.Diver.Position;
            File.AppendAllText(Path.Combine(folder,"walk.txt"),stop.Name+" "+at+" ground="+sim.DiverGrounded+"\n");
            Snap(index+"-counter");
            if (Mathf.Abs(at.z-stop.Origin.z)>11 || Mathf.Abs(at.y-stop.Origin.y)>1)
                End(false,stop.Name+" short at "+at);

            int RoundSteps(int n) => Mathf.RoundToInt(n*(stop.Distance-9)*8/9);
        }

        readonly System.Collections.Generic.HashSet<string> captured=new System.Collections.Generic.HashSet<string>();
        bool Have(string key)=>captured.Contains(key);
        string FramePath() => "frame"+frame.ToString("D4")+".png";
        readonly System.Collections.Generic.Dictionary<string,string> stills=new System.Collections.Generic.Dictionary<string,string>();
        void Snap(string key)
        {
            captured.Add(key);
            // Unity accepts a single filename per frame. Reuse the exact movie frame as the still.
            if (film && state<4) { stills[key]=FramePath(); return; }
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,key+".png"));
        }
        void End(bool ok,string message)
        {
            if (ok)
                foreach (var still in stills)
                    File.Copy(Path.Combine(folder,still.Value),Path.Combine(folder,still.Key+".png"),true);
            GameLog.Info(LogCategories.Test,message);
            File.WriteAllText(Path.Combine(folder,"result.txt"),(ok?"PASS ":"FAIL ")+message);
            Application.Quit(ok?0:1);
        }
    }
}
