using System.Collections;
using Game.App.Drywake;
using Game.Core.Components;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Game.Tests.PlayMode.App
{
    public sealed class DrywakeWardenInputTests
    {
        Keyboard keyboard;
        Mouse mouse;
        Scene yard;
        InputSettings.EditorInputBehaviorInPlayMode routing;
        InputSettings.BackgroundBehavior focus;

        [UnityTest]
        public IEnumerator KiteDriver_AimsTapsHoldsAndRecallsThroughPlayerBindings()
        {
            routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            focus=InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync(0,LoadSceneMode.Additive);
            yard=SceneManager.GetSceneByBuildIndex(0);
            yield return null;
            DrywakePlayer player=null;
            foreach (var root in yard.GetRootGameObjects())
                if (root.TryGetComponent<DrywakePlayer>(out var found)) player=found;
            Assert.That(player,Is.Not.Null);
            var sim=player.Simulation;
            var patrol=player.Patrol;

            IEnumerator Ticks(uint count)
            {
                uint start=sim.Tick;
                double deadline=Time.realtimeSinceStartupAsDouble+5;
                while (sim.Tick-start<count && Time.realtimeSinceStartupAsDouble<deadline) yield return null;
                Assert.That(sim.Tick-start,Is.GreaterThanOrEqualTo(count),"Player clock stalled");
            }

            // Stage only the seated start in open terrain. The player owns every subsequent tick.
            yield return Ticks(1);
            var ride=sim.Rides[GarageDesigns.Kite];
            ride.Place(new Pose(new Vector3(-175,.08f,260),Quaternion.Euler(0,90,0)));
            var seat=ride.Parts.Find(GarageDesigns.Driver);
            Assert.That(sim.TryBoard(new SeatRequest(sim.Tick,1,new PersistentId(1),ride,seat),ride,seat));
            yield return Ticks(10);
            Assert.That(patrol.Owner,Is.SameAs(ride));
            Assert.That(patrol.Mount.Type,Is.EqualTo(GarageDesigns.Echo));
            Assert.That(patrol.Alive,Is.Zero);

            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));
            yield return Ticks(8);
            Assert.That(patrol.Alive,Is.EqualTo(3),sim.Message);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            var before=Vector3.ProjectOnPlane(patrol.Direction,Vector3.up);
            InputSystem.QueueStateEvent(mouse,new MouseState { delta=new Vector2(310,265) });
            yield return Ticks(15);
            var after=Vector3.ProjectOnPlane(patrol.Direction,Vector3.up);
            Assert.That(Vector3.SignedAngle(before,after,Vector3.up),Is.GreaterThan(15));
            Assert.That(patrol.Fired,Is.Zero);

            // A complete click in one input update must survive even a zero-tick frame.
            var down=new MouseState().WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,down);
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return Ticks(4);
            Assert.That(mouse.leftButton.isPressed,Is.False);
            Assert.That(patrol.Fired,Is.EqualTo(1));

            // Press again during cooldown. Only the held level can repeat when Echo becomes ready.
            InputSystem.QueueStateEvent(mouse,down);
            yield return Ticks(36);
            Assert.That(patrol.Fired,Is.EqualTo(2));
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return Ticks(36);
            Assert.That(patrol.Age,Is.Zero);
            Assert.That(patrol.Fired,Is.EqualTo(2),"Release failed to stop automatic repeats");
            Assert.That(patrol.Alive,Is.GreaterThan(0));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));
            yield return Ticks(5);
            Assert.That(patrol.Alive,Is.Zero,sim.Message);
            Assert.That(sim.Driver);
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (keyboard!=null) InputSystem.RemoveDevice(keyboard);
            if (mouse!=null) InputSystem.RemoveDevice(mouse);
            InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            InputSystem.settings.backgroundBehavior=focus;
            if (yard.IsValid() && yard.isLoaded) yield return SceneManager.UnloadSceneAsync(yard);
        }
    }
}
