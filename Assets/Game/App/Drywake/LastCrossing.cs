using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using Collider = Unity.Physics.Collider;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 WLD-021. One translating quarter-metre grid. The winches follow the
    /// simulation clock. Rendering interpolates the same pose that boots and wheels probed.</summary>
    internal sealed class LastCrossing : IDisposable
    {
        internal const float West=-649, East=-493, Z=-470, Height=50;
        internal const uint Dwell=720, Leg=2400;
        internal const ulong Support=0x574C440000000004UL;
        internal Vector3 Position { get; private set; } = new Vector3(West,Height,Z);
        internal Vector3 Delta { get; private set; }
        internal Vector3 Velocity => Delta / DriveSimulation.TickDelta;
        readonly VoxelBank bank;
        readonly Transform root;
        readonly List<int3> neighbours = new List<int3>();
        bool ready;

        internal LastCrossing(Transform parent,Material mat)
        {
            if (mat!=null)
            {
                root = new GameObject("Last Crossing").transform;
                root.SetParent(parent,false);
                root.position=Position;
            }
            bank = new VoxelBank(root,mat,4);
        }

        internal void Build(VoxelBank works,VoxelBank stone)
        {
            CrossingStreet.Shores(works,stone);
            CrossingStreet.Street(bank);
            bank.Flush();
            ready=true;
        }

        internal static bool InLane(float x,float z) =>
            x>=West-90 && x<=East+41 && Abs(z-Z)<=21;

        internal static Vector3 At(uint tick)
        {
            uint phase=tick%(2*Leg);
            float t=InverseLerp(Dwell,Leg,phase%Leg);
            return new Vector3(phase<Leg ? SmoothStep(West,East,t) : SmoothStep(East,West,t),Height,Z);
        }

        internal void Step(uint tick)
        {
            Position=At(tick);
            Delta=Position-At(tick==0 ? 0 : tick-1);
        }

        internal void Present(float blend)
        {
            if (root) root.position=Position-(1-blend)*Delta;
        }

        // When every loaded wheel has reached rest on the same moving floor,
        // hold the parking brake in that frame. Leave vertical suspension and
        // post-step collision impulses intact. A cut releases the rig immediately.
        internal void Park(MotorPool ride,Vector3 approach)
        {
            if (!Near(ride.Body.Position) || (approach-Velocity).sqrMagnitude>.35f*.35f ||
                ride.Body.AngularVelocity.sqrMagnitude>.04f || ride.Motion.Contacts.Count<2) return;
            foreach (var patch in ride.Motion.Contacts)
                if (!patch.Grounded || patch.Support!=Support) return;
            var body=ride.Body;
            body.Position=new Vector3(body.Previous.x+Delta.x,body.Position.y,body.Previous.z);
            body.Velocity=new Vector3(Velocity.x,body.Velocity.y,0);
        }

        bool Near(Vector3 p,float margin=0) => ready && Abs(p.z-Z)<16+margin &&
            Abs(p.x-Position.x)<7.25f+margin;

        internal bool Solid(Vector3 point) => Near(point) && bank.Solid(point-Position);
        internal byte? Tint(Vector3 point) => bank.TintAt(point-Position);

        internal bool Top(Vector3 origin,float range,out float height)
        {
            height=0;
            if (!Near(origin) || !bank.Top(origin-Position,range,out float local)) return false;
            height=Height+local;
            return true;
        }

        internal bool Contact(Vector3 p,Quaternion rot,BlobAssetReference<Collider> body,
            float radius,ref Vector3 normal,ref float depth) =>
            Near(p,radius) && bank.Contact(p-Position,rot,body,radius,ref normal,ref depth);

        // Work in deck space so damage cannot move between houses as the winches turn.
        // Only the four cable shoes are anchors. Everything else must connect to them.
        static bool Hung(int3 cell) => cell.y==58 && Abs(cell.x+.5f)<=24 && Abs(cell.z+.5f)>=56;

        int Resolve(Action<Vector3,Vector3> detach)
        {
            int pieces=12;
            int count=bank.Collapse(neighbours,Hung,detach==null ? null :
                (p,size)=>detach(p+Position,size),ref pieces);
            bank.Flush();
            return count;
        }

        internal int Cut(Vector3 point,float radius,Action<Vector3,Vector3> detach)
        {
            if (!Near(point,radius)) return 0;
            neighbours.Clear();
            int count=bank.Excavate(point-Position,radius,neighbours);
            return count==0 ? 0 : count+Resolve(detach);
        }

        internal bool CanAdd(Vector3 point)
        {
            var p=point-Position;
            if (!Near(point) || Abs(p.x)>=7 || Abs(p.z)>=15 || p.y<0 || p.y>10) return false;
            int3 cell=bank.CellOf(p);
            if (bank.Solid(cell)) return false;
            foreach (var d in VoxelBank.Faces)
                if (bank.Solid(cell+d)) return true;
            return false;
        }

        internal int Edit(Vector3 centre,int type,Action<Vector3,Vector3> detach)
        {
            var cell=bank.CellOf(centre-Position);
            if (type>=0)
            {
                if (!CanAdd(centre)) return -1;
                bank.Column(cell.x,cell.z,cell.y,cell.y+1,type<9 ? Switchyard.Steel : Switchyard.Iron);
                bank.Flush();
                return 0;
            }
            if (!bank.Solid(cell)) return -1;
            neighbours.Clear();
            bank.Remove(cell);
            foreach (var d in VoxelBank.Faces) neighbours.Add(cell+d);
            return 1+Resolve(detach);
        }

        public void Dispose()
        {
            bank.Dispose();
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
