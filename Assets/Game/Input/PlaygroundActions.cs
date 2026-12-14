using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Input
{
    internal sealed class PlaygroundActions : IDisposable
    {
        readonly InputActionMap map=new InputActionMap("Ground");
        internal PlaygroundActions()
        {
            string[] keys={"w","s","a","d","f","v","c","b","r","g","q","e","x","h","m","n","t","l","tab","enter","escape",
                "leftShift","space","1","2","3","4","5","6","7","8","9"};
            foreach (var key in keys) map.AddAction(key,InputActionType.Button,"<Keyboard>/"+key);
            foreach (var button in new[]{"leftButton","rightButton"})
                map.AddAction(button,InputActionType.Button,"<Mouse>/"+button);
            map.AddAction("look",InputActionType.PassThrough,"<Mouse>/delta");
            map.AddAction("cycle",InputActionType.PassThrough,"<Mouse>/scroll/y");
            map.Enable();
        }
        internal bool Pressed(string action) => map[action].WasPressedThisFrame();
        internal bool Down(string action) => map[action].IsPressed();
        internal int MarketKey => Pressed("1")?1:Pressed("2")?2:Pressed("3")?3:Pressed("4")?4:
            Pressed("5")?5:Pressed("6")?6:Pressed("7")?7:Pressed("8")?8:0;
        internal Vector2 Look => map["look"].ReadValue<Vector2>();
        internal float Scroll => map["cycle"].ReadValue<float>();
        internal float Axis(string positive,string negative) =>
            map[positive].ReadValue<float>()-map[negative].ReadValue<float>();
        public void Dispose() => map.Dispose();
    }
}
