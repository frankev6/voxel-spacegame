using UnityEngine;

namespace Game.App.Drywake
{
    internal enum GroundSurface : byte { Hardpack, Sand, Rock, Salt, Brine, Metal }

    /// <summary>SPEC-94 §6. Distance is measured down from the top of the probe. No hit means air.</summary>
    internal struct GroundHit
    {
        public Vector3 Point, Normal, Velocity;
        public float Clearance;
        public GroundSurface Surface;
        public bool Vehicle;
        public ulong Support;
        public uint Revision;
    }

    internal interface IGroundWorld
    {
        bool Sample(Vector3 origin, float range, out GroundHit hit);
    }
}
