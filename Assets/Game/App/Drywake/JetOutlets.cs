using System.Collections.Generic;
using UnityEngine;

namespace Game.App.Drywake
{
    // Optional instance-local sockets for an imported study. Native fits retain
    // their own defaults. Only the main thread follows the Transform references.
    internal sealed class JetOutlets
    {
        internal sealed class Port
        {
            readonly Transform socket;
            internal Port(Transform pose) => socket=pose;
            internal Vector3 Position => socket.position;
            internal Vector3 Direction => -socket.forward;
            internal Vector3 Right => socket.right;
            internal bool Wet => Sounding.Submerged(Position);
            internal float Gain, Flame;
            internal int Bubbles;

            internal float Target(bool firing)
            {
                Gain=firing && socket && socket.gameObject.activeInHierarchy ? (Wet?.018f:.0525f) : 0;
                return Gain;
            }
        }

        readonly Dictionary<Fitting,Port> jets=new();
        Port left,right;
        internal Port Pack(int sign) => sign<0 ? left : right;
        internal Port Jet(Fitting owner) => jets.TryGetValue(owner,out var p) ? p : null;
        internal void Bind(Fitting owner,Transform socket) => jets[owner]=new Port(socket);
        internal void BindPack(Transform a,Transform b) => (left,right)=(new Port(a),new Port(b));

        // Clear observations each frame. Submitted particles keep their own world-space lives.
        internal void Begin()
        {
            foreach(var p in jets.Values) { p.Flame=0; p.Bubbles=0; }
            if(left==null) return;
            left.Flame=right.Flame=0;
            left.Bubbles=right.Bubbles=0;
        }

        internal float Gain(DriveSimulation s,bool quiet)
        {
            float total=0;
            foreach(var pair in jets)
            {
                var rig=s.Active;
                bool on=!quiet && rig!=null && rig.Motion.Boosting && !rig.Motion.Jumping &&
                    pair.Key.Health>0 && rig.Parts.Contains(pair.Key);
                total+=pair.Value.Target(on);
            }
            if(left!=null)
            {
                bool on=!quiet && s.OnFoot && (s.Flying || s.PackFlow.sqrMagnitude>.001f);
                total+=left.Target(on)+right.Target(on);
            }
            return Mathf.Clamp(total,0,.105f);
        }

        internal void Clear()
        {
            jets.Clear();
            left=right=null;
        }
    }
}
