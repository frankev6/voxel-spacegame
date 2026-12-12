using System.Collections;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Game.Tests.PlayMode.App
{
    public sealed class DrywakeBootTests
    {
        Keyboard keyboard;
        Scene yard;
        InputSettings.EditorInputBehaviorInPlayMode oldRouting;
        InputSettings.BackgroundBehavior oldFocus;

        [UnityTest]
        public IEnumerator FirstSceneOpensOnFootAndRespondsToThePlayerBindings()
        {
            // The batch runner has no focused Game window. Route this test keyboard through the normal action map.
            oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            oldFocus=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            Assert.That(SceneUtility.GetScenePathByBuildIndex(0),Is.EqualTo("Assets/Game/Scenes/Drywake.unity"));
            yield return SceneManager.LoadSceneAsync(0,LoadSceneMode.Additive);
            yard = SceneManager.GetSceneByBuildIndex(0);
            Assert.That(yard.isLoaded);
            yield return null;
            DrywakePlayer player = null;
            foreach (var root in yard.GetRootGameObjects())
                if (root.TryGetComponent<DrywakePlayer>(out var found)) player=found;
            Assert.That(player,Is.Not.Null);
            var sim = player.Simulation;
            Assert.That(sim.OnFoot);
            Assert.That(sim.Rides.Length,Is.EqualTo(10));
            Vector3 start = sim.Diver.Position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.V));
            uint tick=sim.Tick;
            // The headless editor can present thousands of frames in a tenth of a second.
            double deadline = Time.realtimeSinceStartupAsDouble+4;
            while (sim.Tick-tick<15 && Time.realtimeSinceStartupAsDouble<deadline) yield return null;
            Assert.That(sim.Tick-tick,Is.GreaterThanOrEqualTo(15),"game clock stalled");
            Assert.That(keyboard.wKey.isPressed, "keyboard did not receive queued input");
            Assert.That(player.FirstPerson, "V did not change the view");
            Assert.That(sim.Diver.Position.z,Is.GreaterThan(start.z+.15f));
            var notice=player.GetComponent<UIDocument>().rootVisualElement.Q<Label>("notice");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Tab));
            yield return null;
            yield return null;
            Assert.That(notice.text,Does.Contain("Belfry"));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));
            yield return null;
            yield return null;
            Assert.That(player.InWorkshop && player.FirstPerson);
            Assert.That(notice.text,Does.Not.Contain("Belfry"));
            // Stage a clear aisle on the right side of a saddle. The actual
            // camera and Input System must select it, drive it and release it.
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));
            yield return null;
            yield return null;
            Assert.That(player.InWorkshop,Is.False);
            var bike=sim.Rides[GarageDesigns.Needle];
            bike.Place(new Pose(new Vector3(6,.03f,12),Quaternion.Euler(0,90,0)));
            var saddle=bike.Parts.Find(GarageDesigns.Driver);
            var near=bike.Body.Transform(GarageDesigns.Seat(saddle))-Vector3.forward*2.6f;
            sim.Diver.Position=new Vector3(near.x,.03f,near.z);
            sim.Diver.Velocity=Vector3.zero;
            sim.Diver.Save();
            yield return KeysFor(4);
            yield return KeysFor(2,Key.F);
            Assert.That(sim.Active,Is.SameAs(bike),sim.Message);
            Assert.That(sim.Driver);
            yield return KeysFor(52,Key.W);
            Assert.That(bike.Motion.Speed,Is.GreaterThan(2));
            yield return KeysFor(2,Key.F);
            Assert.That(sim.OnFoot,Is.True,sim.Message+" at "+bike.Body.Position);
            uint last=bike.LastInput;
            yield return KeysFor(8,Key.Space);
            Assert.That(bike.LastInput,Is.EqualTo(last));
            Assert.That(sim.Last,Is.SameAs(bike));

            IEnumerator KeysFor(uint duration,params Key[] keys)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                uint startTick=sim.Tick;
                double limit=Time.realtimeSinceStartupAsDouble+6;
                do { yield return null; }
                while (sim.Tick-startTick<duration && Time.realtimeSinceStartupAsDouble<limit);
                Assert.That(sim.Tick-startTick,Is.GreaterThanOrEqualTo(duration),"clock stalled");
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            uint paused = sim.Tick;
            for (int i=0;i<6;i++) yield return null;
            Assert.That(sim.Tick,Is.EqualTo(paused));
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;
            InputSystem.settings.backgroundBehavior=oldFocus;
            if (keyboard!=null) InputSystem.RemoveDevice(keyboard);
            if (yard.IsValid() && yard.isLoaded) yield return SceneManager.UnloadSceneAsync(yard);
        }
    }
}
