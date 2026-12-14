using System;
using UnityEngine;
using Game.Input;
using Game.Core;
using UnityEngine.UIElements;

namespace Game.App.Drywake
{
    /// <summary>Dedicated SPEC-94 player entry. Only the generated Drywake scene contains this component.</summary>
    public sealed class DrywakePlayer : MonoBehaviour
    {
        public TextAsset Art;
        [SerializeField] GameObject market;
        [SerializeField] GameObject forge;
        internal GameObject ForgeModel => forge;
        public Material Ochre, Sky, Dust;
        DayCycle sky;
        Slipstream effects;
        WardenView wardens;
        MotorAudio motor;
        WorkshopGhost ghost;
        WorkshopStudy preview;
        WardenStudy battle;
        ModelLibrary models;
        Valley valley;
        RigView view;
        PilotHud hud;
        Camera eye;
        DriveInput controls;
        double tickFraction;
        float yaw, pitch;
        float idle;
        int block, turn, action;
        bool recovery, confirm;
        PlaygroundActions keys;
        Placement pending;
        bool first, building, paused;
        DrywakeProof proof;
#if UNITY_EDITOR || DRYWAKE_WALK
        LiveWalk walk;
#endif
        LightStudy study;
        PlaygroundTour tour;
        ExpeditionView places;
        MolterRig molter;
        LakeView lake;
        ExpeditionStudy inland;
        LakeStudy lakeStudy;
        RoadWires wires;

        internal DayCycle Lighting => sky;
        internal DriveSimulation Simulation => valley?.Sim;
        internal WardenFlight Patrol => valley?.Patrol;
        internal bool InWorkshop => building;
        internal bool FirstPerson => first;
        bool Capturing => proof!=null || study!=null || tour!=null || preview!=null || battle!=null || inland!=null || lakeStudy!=null;

        void Start()
        {
            // A missing LFS bake should stop here with one actionable error, before creating the world.
            try { models = new ModelLibrary(Art,Ochre); }
            catch (System.IO.InvalidDataException) { enabled = false; throw; }
            Application.targetFrameRate = 90;
            RenderSettings.skybox = Sky;
            var lightSource = new GameObject("Late sun").AddComponent<Light>();
            lightSource.type = LightType.Directional;
            lightSource.shadows = LightShadows.Soft;
            lightSource.shadowBias = .23f;
            lightSource.shadowNormalBias = .17f;
            lightSource.transform.rotation = Quaternion.LookRotation(new Vector3(-.81f,-.72f,.32f));
            RenderSettings.sun = lightSource;
            eye = new GameObject("Driver").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.Skybox;
            eye.nearClipPlane = .055f;
            eye.farClipPlane = 1560;
            eye.transform.SetParent(transform,false);
            lightSource.transform.SetParent(transform,false);
            eye.gameObject.AddComponent<AudioListener>();
            sky = new DayCycle(lightSource,eye,Dust);
            valley = new Valley(models.Plans,models,transform,Ochre);
            string[] args=Environment.GetCommandLineArgs();
            pitch=12;
#if UNITY_EDITOR || DRYWAKE_WALK
            int live=Array.IndexOf(args,"-drywakeWalk");
            if (live>=0)
            {
                walk=new LiveWalk(args[live+1],transform,Ochre,valley);
                Application.runInBackground=true;
                if (!walk.Visit(1,ref yaw,ref pitch)) throw new InvalidOperationException("Walk entrance blocked.");
            }
            else
#endif
                molter=MarketWalk.Place(market,transform);
            wardens = new WardenView(transform,eye.transform,models,Dust);
            places = new ExpeditionView(transform,eye.transform,Ochre,Dust);
            wires = new RoadWires(transform,Ochre);
            view = new RigView(valley,models,eye);
            lake = new LakeView(transform,eye.transform,Ochre,Dust,view.Pack,models,forge);
            hud = new PilotHud(GetComponent<UIDocument>());
#if UNITY_EDITOR || DRYWAKE_WALK
            if (walk!=null) hud.OnFootHint=walk.Shortcuts+"     V   View     H   Hide HUD     R   Home";
#endif
            proof = DrywakeProof.Begin(Environment.GetCommandLineArgs());
            effects = new Slipstream(Dust,view.Pack,Ochre,eye.transform);
            study=LightStudy.Begin(Environment.GetCommandLineArgs());
            int journey=Array.IndexOf(args,"-drywakeLake");
            if(journey>=0 && journey+1<args.Length)
            {
                lakeStudy=new LakeStudy(args[journey+1],Array.IndexOf(args,"-drywakeFilm")>=0,Array.IndexOf(args,"-drywakeTeaser")>=0,Array.IndexOf(args,"-drywakeSwallow")>=0);
                if(Array.IndexOf(args,"-drywakeLakeNight")>=0) sky.SetTime(.5f);
                else if(Array.IndexOf(args,"-drywakeLakeDusk")>=0) sky.SetTime(.229f);
            }
            preview=WorkshopStudy.Begin(args);
            battle=WardenStudy.Begin(args);
            inland=ExpeditionStudy.Begin(args);
            int index=Array.IndexOf(args,"-drywakeTour");
            if (index>=0 && index+1<args.Length) tour=new PlaygroundTour(args[index+1],
                Array.IndexOf(args,"-drywakeSprint")>=0, Array.IndexOf(args,"-drywakeTurn")>=0,
                Array.IndexOf(args,"-drywakeCircuit")>=0, Array.IndexOf(args,"-drywakeFinds")>=0,
                Array.IndexOf(args,"-drywakeFreight")>=0, Array.IndexOf(args,"-drywakeBowl")>=0,
                Array.IndexOf(args,"-drywakeGorge")>=0, Array.IndexOf(args,"-drywakeFlow")>=0);
            if (study!=null || tour!=null || inland!=null || (lakeStudy!=null && Array.IndexOf(args,"-drywakeLakeHud")<0)) hud.Toggle();
            keys = new PlaygroundActions();
            if (!Capturing) motor = gameObject.AddComponent<MotorAudio>();
            ghost = new WorkshopGhost(models,transform);
            Lock(!Capturing);
            Present(.016f);
            GameLog.Info(LogCategories.Boot,"DRYWAKE READY t="+Time.realtimeSinceStartup);
        }

        static void Lock(bool active)
        {
            UnityEngine.Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !active;
        }

        void OnApplicationFocus(bool focus)
        {
            if (Application.isBatchMode || valley == null || Capturing) return;
#if UNITY_EDITOR || DRYWAKE_WALK
            // Keep the study visible when the author switches to the source editor.
            if (!focus && walk!=null) { Lock(false); return; }
#endif
            if (!focus) paused = true;
            Lock(focus && !paused);
        }

        void Pause()
        {
            if (keys.Pressed("m")) view.Reduced=!view.Reduced;
            if (confirm && keys.Pressed("enter"))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
                return;
            }
            if (!confirm && recovery)
            {
                for (int i=1;i<=4;i++)
                    if (keys.Pressed(i.ToString())) { controls.Recovery=i; paused=false; }
                if (keys.Pressed("5")) confirm=true;
            }
            if (keys.Pressed("escape") || keys.Pressed("g") || (keys.Pressed("leftButton") && !recovery))
            {
                if (confirm) confirm=false;
                else if (!recovery && keys.Pressed("g")) recovery=true;
                else paused=false;
            }
            if (!paused) { confirm=recovery=false; Lock(true); }
        }

        int waitFrames;
        bool CaptureReady()
        {
            if (!Capturing) return true;
            bool stills=study!=null && !study.Movie;
            int width=proof?.Width ?? (stills?2048:1280), height=proof?.Height ?? (stills?1200:720);
            if (Screen.width==width && Screen.height==height && !Screen.fullScreen) return true;
            if (waitFrames++%60==0) Screen.SetResolution(width,height,FullScreenMode.Windowed);
            if (waitFrames>480) Application.Quit(3);
            return false;
        }

        // Work in ticks, keeping the fractional part across render frames.
        // Repeated float subtraction could lose the sixth step of a long frame.
        internal static int AccumulateTicks(ref double fraction, float dt)
        {
            fraction += Math.Min(SimTime.MaxTicksPerFrame, (double)dt * SimTime.TicksPerSecond);
            int ticks = (int)fraction;
            fraction -= ticks;
            return ticks;
        }

        void Update()
        {
            if (!CaptureReady()) return;
#if UNITY_EDITOR || DRYWAKE_WALK
            walk?.Poll(yaw,pitch);
            if (walk!=null && !Capturing && !Application.isFocused) return;
#endif
            var sim=valley.Sim;
            if(lakeStudy!=null)
            {
                first=lakeStudy.Helmet;
                lakeStudy.Advance(valley,ref yaw,ref pitch);
                Present(1f/30f);
                return;
            }
            if (inland!=null)
            {
                first=inland.Helmet;
                inland.Advance(valley,sky,ref yaw,ref pitch);
                Present(1f/30f);
                return;
            }
            if (battle!=null)
            {
                battle.Play(valley,sky,Aim(),ref yaw,ref pitch);
                Present(1f/30f);
                return;
            }
            if (preview!=null)
            {
                first=true;
                building=preview.Building;
                preview.Stage(valley,ref block,ref turn,ref yaw,ref pitch);
                var placement=Present(1f/30f);
                preview.Record(placement,ghost.Model);
                return;
            }
            if (tour!=null)
            {
                try { tour.Advance(valley,sky,ref yaw,ref pitch); first=tour.Helmet; }
                catch (InvalidOperationException e)
                {
                    tour.Fail(e.Message);
                    GameLog.Info(LogCategories.Test,e.Message);
                    Application.Quit(1);
                    return;
                }
                Present(1f/30f);
                return;
            }
            if (study!=null)
            {
                study.Advance(valley,sky);
                pitch=yaw=0;
                Present(1f/30f);
                return;
            }
            if (proof!=null)
            {
                proof.RunStep(valley,ref yaw,ref pitch,ref first);
                if (proof.Hide && !proof.Hidden) { hud.Toggle(); proof.Hidden=true; }
                Present(1f/30f);
                return;
            }
            if (paused)
            {
                Pause();
                if (!paused) return; // Consume the menu click or recovery key before the workshop.
            }
            else if (keys.Pressed("escape") || keys.Pressed("g"))
            {
                paused=true;
                action=0;
                controls=default;
                recovery=keys.Pressed("g");
                Lock(false);
            }
            if (paused)
            {
                motor.Follow(valley,0,true);
                hud.Present(valley,Aim(),building,block,turn,default,true,recovery,confirm,view.Reduced);
                return;
            }
            float dt=Mathf.Min(.1f,Time.unscaledDeltaTime);
            var look=keys.Look;
            yaw=Mathf.DeltaAngle(0,yaw+look.x*.105f);
            pitch=Mathf.Clamp(pitch-look.y*.09f,-68,69);
            idle=look.sqrMagnitude>.4f||keys.Down("rightButton")||keys.Down("leftButton")||valley.Patrol.Charging||valley.Patrol.Burning ? 0 : idle+dt;
            if (!sim.OnFoot && !sim.Active.Motion.Water.Wet && idle>.9f)
            {
                yaw=Mathf.LerpAngle(yaw,0,1-Mathf.Exp(-4*dt));
                pitch=Mathf.Lerp(pitch,0,1-Mathf.Exp(-3*dt));
            }
            if(sim.OnFoot && !building)
            {
                int stop=keys.MarketKey;
                if (stop>0 && Visit(stop))
                {
                    controls=default;
                    action=0;
                }
            }
            if(keys.Pressed("l") && !building)
            {
                sim.LakeVisit();
                yaw=sim.Diver.Yaw;
                pitch=11;
                controls=default;
                action=0;
            }
            if (keys.Pressed("n")) sky.Toggle((int)sim.Tick);
            if (keys.Pressed("h")) hud.Toggle();
            if (keys.Pressed("v")) { first=!first; building=false; }
            if (sim.OnFoot && keys.Pressed("b")) { building=!building; first=building; }
            if (building)
            {
                for (int i=1;i<=9;i++) if (keys.Pressed(i.ToString())) block=i-1;
                int count=PilotHud.Types.Length;
                if (keys.Scroll!=0) block=(block+count-(int)Mathf.Sign(keys.Scroll))%count;
                if (keys.Pressed("q")) turn=(turn+1)%4;
                int edit=keys.Pressed("leftButton")?1:keys.Pressed("rightButton")?-1:keys.Pressed("e")?2:0;
                if (edit!=0) { pending=valley.Pick(Aim(),PilotHud.Types[block],turn); action=edit; }
            }
            controls.Throttle=keys.Axis("w","s");
            controls.Steer=keys.Axis("d","a");
            controls.AirControl=new Vector3(controls.Throttle,keys.Axis("e","q"),-controls.Steer);
            controls.Dive=keys.Down("c");
            controls.Boost=keys.Down("leftShift");
            controls.Brake=controls.Jump=keys.Down("space");
            controls.JumpEdge|=keys.Pressed("space");
            controls.Paint|=sim.Driver && keys.Pressed("c");
            controls.Interact|=keys.Pressed("f");
            controls.Recover|=keys.Pressed("r");
            controls.Fire=sim.Driver && keys.Down("leftButton");
            controls.Trigger|=sim.Driver && keys.Pressed("leftButton");
            controls.Patrol|=sim.Driver && keys.Pressed("t");
            if (sim.Driver && keys.Scroll!=0) controls.CycleMount=-(int)Mathf.Sign(keys.Scroll);
            controls.Cut=!building && keys.Down("x");
            int ticks = AccumulateTicks(ref tickFraction, dt);
            for (int tick = 0; tick < ticks; ++tick)
            {
                bool foot=sim.OnFoot;
                controls.Yaw=foot ? yaw : sim.Active.Body.Yaw+yaw;
                controls.Pitch=pitch;
                controls.Aim=Aim();
                if (action!=0)
                {
                    if (building && valley.Edit(pending,action) is int stock)
                        block=Array.IndexOf(PilotHud.Types,stock);
                    action=0;
                }
                valley.Step(controls);
                if (controls.Recovery==4 || foot && controls.Recover) { yaw=0; pitch=12; }
                else if (foot!=sim.OnFoot)
                {
                    var facing=eye.transform.forward;
                    yaw=sim.OnFoot ? Mathf.Atan2(facing.x,facing.z)*Mathf.Rad2Deg : 0;
                    pitch=0;
                    building=false;
                }
                controls.Consume();
            }
            Present(dt);
        }

        bool Visit(int stop)
        {
#if UNITY_EDITOR || DRYWAKE_WALK
            if (walk!=null) return walk.Visit(stop,ref yaw,ref pitch);
#endif
            if (!valley.Sim.VisitMarket(stop)) return false;
            yaw=valley.Sim.Diver.Yaw;
            pitch=MarketWalk.Stop(stop).Pitch;
            return true;
        }

        Ray Aim()=>new Ray(eye.transform.position,eye.transform.forward);

        Placement Present(float dt)
        {
            float blend=Capturing ? 1 : (float)tickFraction;
            valley.Rocks.Crossing.Present(blend);
            view.Present(first,building,yaw,pitch,dt,blend);
            // Camera-facing effects need the same lens that draws this frame.
            study?.Lens(eye);
            inland?.Lens(eye);
            molter?.Present(valley.Sim,blend);
#if UNITY_EDITOR || DRYWAKE_WALK
            walk?.Present(blend);
#endif
            lake.Present(valley);
            places.Present(valley,blend);
            var at=building?valley.Pick(Aim(),PilotHud.Types[block],turn):default;
            hud.Present(valley,Aim(),building,block,turn,at,false,false,false,view.Reduced,keys.Down("tab"));
            if (motor) motor.Follow(valley,controls.Throttle,false);
            wires.Follow(valley.Rocks);
            sky.Render((int)valley.Sim.Tick);
            effects.Render(valley.Sim,(int)valley.Sim.Tick,valley.Rocks,dt);
            wardens.Present(valley.Patrol,blend);
            ghost.Present(at);
            return at;
        }

        void OnDestroy()
        {
#if UNITY_EDITOR || DRYWAKE_WALK
            walk?.Dispose();
#endif
            keys?.Dispose();
            lake?.Dispose();
            places?.Dispose();
            sky?.Dispose();
            wardens?.Dispose();
            effects?.Dispose();
            valley?.Dispose();
            models?.Dispose();
            Lock(false);
        }
    }
}
