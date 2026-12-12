using System;
using System.Collections.Generic;
using Game.Voxel.Model;
using Game.Voxel.PhysicsBody;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using Unity.Physics;
using UnityEngine;
using Collider = Unity.Physics.Collider;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94, ADR-0126. Query-only shapes. No ECS system or physics world retains these blobs.</summary>
    internal sealed class VoxelShape : IDisposable
    {
        internal const float Cell = .25f;
        internal BlobAssetReference<Collider> Blob;
        internal float Mass;
        internal Vector3 Centre, Inertia;
        internal Quaternion InertiaOrientation;
        internal PhysicsMass DynamicMass;
        internal static int3 Brick(int3 p) => p >> 4;
        internal static int Index(int3 p) => (p.x & 15) | ((p.y & 15) << 4) | ((p.z & 15) << 8);

        internal static BlobAssetReference<Collider> Build(BrickMaskBits mask, float cell)
        {
            var boxes = new NativeList<BrickBox>(Allocator.Temp);
            try
            {
                return BrickColliderBuilder.Build(mask, cell, 4096, .01f, CollisionFilter.Default,
                    Unity.Physics.Material.Default, ref boxes, out _);
            }
            finally { boxes.Dispose(); }
        }

        public void Dispose()
        {
            if (Blob.IsCreated) Blob.Dispose();
            Blob = default;
        }

        internal void Refit(List<Fitting> parts)
        {
            var bricks = new SortedDictionary<int3, BrickMaskBits>(
                Comparer<int3>.Create(GridColliderAssembler.CompareCoords));
            var moments = new StructureMassData();
            int3 lo = new int3(int.MaxValue), hi = new int3(int.MinValue);
            foreach (var part in parts)
            {
                int3 size = part.Size;
                lo = math.min(lo, part.Min);
                hi = math.max(hi, part.Min + size - 1);
                for (int z = 0; z < size.z; ++z)
                for (int y = 0; y < size.y; ++y)
                for (int x = 0; x < size.x; ++x)
                {
                    int3 p = part.Min + new int3(x, y, z);
                    int3 b = Brick(p);
                    bricks.TryGetValue(b, out var mask);
                    if (mask.Get(Index(p))) throw new ArgumentException("Two fittings occupy one cell.");
                    mask.Set(Index(p), true);
                    bricks[b] = mask;
                    MassAccumulator.AddCell(ref moments, p, Cell, part.CellMass);
                }
            }
            Dispose();
            Mass = 0;
            if (bricks.Count == 0) return;
            GridMassMath.TryGetMassProperties(moments, false, out Mass, out float3 centre, out var axes, out var moments3);
            Centre = centre;
            Inertia = moments3;
            InertiaOrientation = axes;
            DynamicMass = GridMassMath.CreateDynamicMass(moments,lo,hi,Cell,false);
            var children = new NativeArray<BrickChild>(bricks.Count, Allocator.Temp);
            try
            {
                int i = 0;
                foreach (var entry in bricks)
                    children[i++] = new BrickChild { Coord = entry.Key, Blob = Build(entry.Value, Cell) };
                Blob = GridColliderAssembler.Assemble(children, Cell);
            }
            finally
            {
                for (int i = 0; i < children.Length; i++)
                    if (children[i].Blob.IsCreated) children[i].Blob.Dispose();
                children.Dispose();
            }
        }

        internal static bool Touch(BlobAssetReference<Collider> wall, Vector3 offset, Quaternion rotation,
            BlobAssetReference<Collider> body, ref Vector3 normal, ref float depth) =>
            Touch(wall,offset,rotation,body,ref normal,ref depth,out _);

        internal static bool Touch(BlobAssetReference<Collider> wall, Vector3 offset, Quaternion rotation,
            BlobAssetReference<Collider> body, ref Vector3 normal, ref float depth, out Vector3 point)
        {
            point = default;
            if (!wall.IsCreated || !body.IsCreated) return false;
            var query = new ColliderDistanceInput(body, .002f, new RigidTransform(rotation, offset));
            if (!wall.Value.CalculateDistance(query, out DistanceHit hit) || -hit.Distance <= depth) return false;
            point = hit.Position;
            normal = hit.SurfaceNormal;
            depth = -hit.Distance;
            return true;
        }
    }
}
