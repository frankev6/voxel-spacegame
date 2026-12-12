using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Game.App.Drywake
{
    /// <summary>Dedicated SPEC-94 player entry. Only the generated Drywake scene contains this component.</summary>
    public sealed class DrywakePlayer : MonoBehaviour
    {
        public TextAsset Art;
        public Material Ochre, Sky, Dust;
        Slipstream effects;
        MotorAudio motor;
        Transform ghost;
        ModelLibrary models;
        Valley valley;
        RigView view;
        PilotHud hud;
        Camera eye;
        DriveInput controls;
        float accumulator, yaw, pitch;
        int block, tick;
        bool first, building, paused;
        DrywakeProof proof;

        void Start()
        {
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
            eye.farClipPlane = 620;
            eye.gameObject.AddComponent<AudioListener>();
            models = new ModelLibrary(Art,Ochre);
            valley = new Valley(models,transform,Ochre);
            view = new RigView(valley,models,eye);
            hud = new PilotHud(GetComponent<UIDocument>());
            proof = DrywakeProof.Begin(Environment.GetCommandLineArgs());
            effects = new Slipstream(Dust);
            if (proof == null) motor = gameObject.AddComponent<MotorAudio>();
            ghost = models.Show("0", null,Vector3.zero,2);
            ghost.localScale = Vector3.one*.89f;
            Lock(proof == null);
            Present(1);
        }

        static void Lock(bool active)
        {
            UnityEngine.Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            UnityEngine.Cursor.visible = !active;
        }

        void OnApplicationFocus(bool focus)
        {
            if (valley == null || proof != null) return;
            if (!focus) paused = true;
            Lock(focus && !paused);
        }

        void Update()
        {
            if (proof != null)
            {
                proof.RunStep(valley,ref tick,ref yaw,ref pitch);
                Present(.05f);
                return;
            }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame || (paused && mouse != null && mouse.leftButton.wasPressedThisFrame))
            {
                paused = !paused;
                Lock(!paused);
            }
            if (paused) { motor.Follow(valley.Sim,0,true); hud.Present(valley,building,block,true); return; }
            float dt = Mathf.Min(.12f,Time.unscaledDeltaTime);
            bool foot = valley.Sim.OnFoot;
            var look = mouse == null ? Vector2.zero : mouse.delta.ReadValue();
            yaw = Mathf.DeltaAngle(0,yaw+look.x*.105f);
            pitch = Mathf.Clamp(pitch-look.y*.09f,-66,65);
            if (!foot && look.sqrMagnitude < 1 && (mouse == null || !mouse.rightButton.isPressed))
            {
                yaw = Mathf.LerpAngle(yaw,0,1-Mathf.Exp(-3*dt));
                pitch = Mathf.Lerp(pitch,0,1-Mathf.Exp(-3*dt));
            }
            if (keyboard.hKey.wasPressedThisFrame) hud.Toggle();
            if (keyboard.vKey.wasPressedThisFrame) { first = !first; building = false; }
            if (foot && keyboard.bKey.wasPressedThisFrame) { building = !building; first = building; }
            if (keyboard.digit1Key.wasPressedThisFrame) block = 0;
            if (keyboard.digit2Key.wasPressedThisFrame) block = 9;
            if (building && mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) valley.Edit(Aim(),block);
                if (mouse.rightButton.wasPressedThisFrame) valley.Edit(Aim(),-1);
            }
            controls.Throttle = keyboard.wKey.ReadValue()-keyboard.sKey.ReadValue();
            controls.Steer = keyboard.dKey.ReadValue()-keyboard.aKey.ReadValue();
            controls.Boost = keyboard.shiftKey.isPressed;
            controls.Brake = controls.Jump = keyboard.spaceKey.isPressed;
            controls.Interact |= keyboard.fKey.wasPressedThisFrame;
            controls.Recover |= keyboard.rKey.wasPressedThisFrame;
            controls.Garage |= keyboard.gKey.wasPressedThisFrame;
            accumulator += dt;
            while (accumulator >= DriveSimulation.TickDelta)
            {
                accumulator -= DriveSimulation.TickDelta;
                controls.Yaw = foot ? yaw : valley.Sim.Car.Yaw+yaw;
                valley.Step(controls);
                if (!building && keyboard.xKey.isPressed) valley.Drill(Aim());
                controls.Recover = controls.Garage = controls.Interact = false;
                if (foot != valley.Sim.OnFoot)
                {
                    foot = valley.Sim.OnFoot;
                    yaw = foot ? controls.Yaw : 0;
                    building = false;
                    first = false;
                }
                tick++;
            }
            Present(dt);
        }

        Ray Aim() => new Ray(eye.transform.position,eye.transform.forward);

        void Present(float dt)
        {
            view.Present(first,yaw,pitch,dt,tick);
            hud.Present(valley,building,block,paused);
            if (motor) motor.Follow(valley.Sim,controls.Throttle,false);
            effects.Render(valley.Sim,tick);
            if (building && valley.Pick(Aim(),out var site,out _,out var free))
            {
                ghost.gameObject.SetActive(true);
                Vector3 local = ((Unity.Mathematics.float3)free+.5f)*VoxelShape.Cell;
                ghost.SetPositionAndRotation(site.Root.TransformPoint(local),site.Root.rotation);
            }
            else ghost.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            valley?.Dispose();
            models?.Dispose();
            Lock(false);
        }
    }
}
