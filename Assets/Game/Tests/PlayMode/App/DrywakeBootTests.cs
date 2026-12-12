using System.Collections;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.B));
            yield return null;
            yield return null;
            Assert.That(player.InWorkshop && player.FirstPerson);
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
