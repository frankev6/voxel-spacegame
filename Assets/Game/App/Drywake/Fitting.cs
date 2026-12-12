using System.IO;
using Unity.Mathematics;
using UnityEngine;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Blender is Z up, nose along -Y. Convert both bounds when reflecting that axis.</summary>
    internal sealed class Fitting
    {
        internal uint Id;
        internal uint ReadyTick; // Live mount only. Never enters a repair plan.
        internal int Type, Turn, Paint, Health;
        internal int3 Min, Size;
        internal Vector3 Center => (float3)(Min * 2 + Size) * (VoxelShape.Cell * .5f);
        internal int Strength => Structural ? (Type >= 9 ? 26 : 68) : GarageDesigns.Strength(Type);
        internal bool Structural => Type < 6 || (Type >= 9 && Type <= 14);
        internal float CellMass => Structural ? (Type < 6 ? 2.72f : 1.02f) :
            GarageDesigns.Mass(Type) / (Size.x * Size.y * Size.z);
        internal bool Contains(int3 p) => math.all(p >= Min & p < Min + Size);

        internal Fitting(int type, int3 min, int3 size)
        {
            Type = type;
            Min = min;
            Size = size;
            Health = Strength;
        }

        // Only construction data crosses from a plan to a live machine.
        internal Fitting Fresh() => new Fitting(Type,Min,Size) { Turn=Turn, Paint=Paint };

        internal static Fitting Read(BinaryReader file)
        {
            int type = file.ReadInt32(), x = file.ReadInt32(), y = file.ReadInt32(), z = file.ReadInt32();
            int w = file.ReadInt32(), d = file.ReadInt32(), h = file.ReadInt32();
            return new Fitting(type, new int3(x, z, -y - d), new int3(w, h, d))
                { Turn = file.ReadInt32(), Paint = file.ReadInt32() };
        }
    }
}
