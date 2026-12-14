using System;
using System.Collections.Generic;
using Game.Voxel.Model;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using Collider = Unity.Physics.Collider;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94 §4.1. One sparse mask per occupied 16³ brick. Collision blobs are query-only.</summary>
    internal sealed class VoxelBank : IDisposable
    {
        sealed class Brick
        {
            internal BrickMaskBits Mask;
            internal BlobAssetReference<Collider> Shape;
            internal byte[] Tints;
        }

        readonly Dictionary<int3, Brick> bricks = new Dictionary<int3, Brick>();
        readonly Dictionary<int3, Mesh> pages = new Dictionary<int3, Mesh>();
        readonly HashSet<int3> dirty = new HashSet<int3>();
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        readonly Material material;
        readonly Transform root;
        readonly int scale;
        internal readonly float Cell;
        [Game.Core.StaticStateOk("Fixed lookup, populated only at type initialization")]
        internal static readonly int3[] Faces =
        {
            new int3(1,0,0), new int3(-1,0,0), new int3(0,1,0),
            new int3(0,-1,0), new int3(0,0,1), new int3(0,0,-1)
        };

        internal VoxelBank(Transform parent, Material surface, int cellsPerMetre)
        {
            root = parent;
            material = surface;
            scale = cellsPerMetre;
            Cell = 1f/scale;
        }

        internal int3 CellOf(Vector3 p) => (int3)math.floor((float3)p*scale);
        internal Vector3 Centre(int3 p) => ((float3)p+.5f)*Cell;
        internal bool Solid(int3 p) => bricks.TryGetValue(VoxelShape.Brick(p),out var b) && b.Mask.Get(VoxelShape.Index(p));
        internal bool Solid(Vector3 point) => Solid(CellOf(point));

        internal byte? TintAt(Vector3 point)
        {
            int3 p = CellOf(point);
            if (!bricks.TryGetValue(VoxelShape.Brick(p),out var brick)) return null;
            int index = VoxelShape.Index(p);
            if (!brick.Mask.Get(index)) return null;
            return brick.Tints == null ? (byte)0 : brick.Tints[index];
        }

        internal void Box(float x0,float y0,float z0,float x1,float y1,float z1,byte tint = 0)
        {
            int bottom = RoundToInt(y0*scale), top = RoundToInt(y1*scale);
            int xEnd = RoundToInt(x1*scale), zEnd = RoundToInt(z1*scale);
            for (int z = RoundToInt(z0*scale); z < zEnd; ++z)
            for (int x = RoundToInt(x0*scale); x < xEnd; ++x)
                Column(x,z,bottom,top,tint);
        }

        internal void Column(int x,int z,int bottom,int top,byte tint = 0)
        {
            for (int y = bottom; y < top;)
            {
                var p = new int3(x,y,z);
                var key = VoxelShape.Brick(p);
                if (!bricks.TryGetValue(key,out var b)) bricks.Add(key,b = new Brick());
                if (tint != 0 && b.Tints == null) b.Tints = new byte[4096];
                int index = VoxelShape.Index(p);
                for (int stop = Min(top,(key.y+1)*16); y < stop; ++y, index += 16)
                {
                    b.Mask.Set(index,true);
                    if (b.Tints != null) b.Tints[index] = tint;
                }
                Invalidate(key,b);
            }
        }

        internal void Remove(int3 p)
        {
            var key = VoxelShape.Brick(p);
            var brick = bricks[key];
            brick.Mask.Set(VoxelShape.Index(p),false);
            Invalidate(key,brick);
        }

        void Invalidate(int3 key, Brick brick)
        {
            if (brick.Shape.IsCreated) { brick.Shape.Dispose(); brick.Shape = default; }
            if (material == null) return;
            dirty.Add(key>>2);
            if (pages.Count == 0) return;
            foreach (int3 d in Faces) dirty.Add((key+d)>>2);
        }

        // Probe only exposed tops. An origin inside a wall must never find an internal voxel seam.
        internal bool Top(Vector3 origin,float range,out float y) => Top(origin,range,out y,out _);

        internal bool Top(Vector3 origin,float range,out float y,out byte tint)
        {
            tint = 0;
            int3 p = CellOf(origin);
            p.y = FloorToInt(origin.y*scale+.0001f)-1;
            int end = CeilToInt((origin.y-range)*scale-.0001f)-1;
            bool covered = Solid(p+new int3(0,1,0));
            while (p.y >= end)
            {
                var key = VoxelShape.Brick(p);
                int low = Max(end,key.y*16);
                if (bricks.TryGetValue(key,out var b))
                {
                    for (; p.y >= low; --p.y)
                    {
                        bool here = b.Mask.Get(VoxelShape.Index(p));
                        if (here && !covered)
                        {
                            y = (p.y+1)*Cell;
                            if (b.Tints != null) tint = b.Tints[VoxelShape.Index(p)];
                            return true;
                        }
                        covered = here;
                    }
                }
                else
                {
                    p.y = low-1;
                    covered = false;
                }
            }
            y = 0;
            return false;
        }

        internal bool Contact(Vector3 p,Quaternion rot,BlobAssetReference<Collider> body,float radius,
            ref Vector3 normal,ref float depth)
        {
            int3 lo = VoxelShape.Brick(CellOf(p-Vector3.one*radius));
            int3 hi = VoxelShape.Brick(CellOf(p+Vector3.one*radius));
            bool found = false;
            for (int z = lo.z; z <= hi.z; ++z)
            for (int y = lo.y; y <= hi.y; ++y)
            for (int x = lo.x; x <= hi.x; ++x)
            {
                var key = new int3(x,y,z);
                if (!bricks.TryGetValue(key,out var b) || b.Mask.IsEmpty()) continue;
                if (!b.Shape.IsCreated) b.Shape = VoxelShape.Build(b.Mask,Cell);
                found |= VoxelShape.Touch(b.Shape,p-(Vector3)((float3)key*(16*Cell)),rot,body,ref normal,ref depth);
            }
            return found;
        }

        // Only cells adjacent to the incision can have lost support. Walk each such component
        // to a proven anchor or exhaustion, across any number of brick and page boundaries.
        readonly HashSet<int3> stable = new HashSet<int3>();
        readonly HashSet<int3> seen = new HashSet<int3>();
        readonly Queue<int3> fringe = new Queue<int3>();
        internal int Collapse(List<int3> seeds, Func<int3,bool> anchored,Action<Vector3,Vector3> detached,
            ref int pieces,Action<int3> onRemoved=null)
        {
            stable.Clear();
            int count = 0;
            foreach (var seed in seeds)
            {
                if (stable.Contains(seed) || !Solid(seed)) continue;
                seen.Clear();
                fringe.Clear();
                seen.Add(seed);
                fringe.Enqueue(seed);
                bool rests = false;
                while (fringe.Count != 0)
                {
                    var p = fringe.Dequeue();
                    if (stable.Contains(p) || anchored(p)) { rests = true; break; }
                    foreach (var d in Faces)
                    {
                        int3 q = p+d;
                        if (!seen.Contains(q) && Solid(q)) { seen.Add(q); fringe.Enqueue(q); }
                    }
                }
                if (rests) stable.UnionWith(seen);
                else
                {
                    count += seen.Count;
                    if (pieces > 0 && detached != null && seen.Count > 8)
                    {
                        // Every proxy covers one disjoint group, within a two-metre bin.
                        // Seed the bins at the severed faces so even a large span sheds
                        // its closest pieces first. Never emit a cell twice.
                        int size = scale*2;
                        foreach (int3 p in seen)
                        {
                            if (pieces == 0) break;
                            if (!Solid(p)) continue;
                            var low = p & ~(size-1);
                            int3 first = p, last = p;
                            int weight = 0;
                            for (int z = 0; z < size; ++z)
                            for (int y = 0; y < size; ++y)
                            for (int x = 0; x < size; ++x)
                            {
                                int3 q = low+new int3(x,y,z);
                                if (!seen.Contains(q)) continue;
                                first = math.min(first,q);
                                last = math.max(last,q);
                                weight++;
                                Remove(q);
                            }
                            if (weight <= 8) continue;
                            detached((Centre(first)+Centre(last))*.5f,(float3)(last-first+1)*Cell);
                            --pieces;
                        }
                    }
                    // Notify even for cells already transferred to a falling proxy.
                    foreach (int3 p in seen)
                    {
                        if (Solid(p)) Remove(p);
                        onRemoved?.Invoke(p);
                    }
                }
            }
            return count;
        }

        internal int Excavate(Vector3 point,float radius,List<int3> seeds,Action<int3> onRemoved=null)
        {
            int removed = 0;
            int3 low = CellOf(point-Vector3.one*radius), high = CellOf(point+Vector3.one*radius);
            for (int z = low.z; z <= high.z; z++)
            for (int y = low.y; y <= high.y; y++)
            for (int x = low.x; x <= high.x; x++)
            {
                var p = new int3(x,y,z);
                if (y*Cell <= Sounding.Bedrock(z*Cell) || math.distancesq((float3)Centre(p),(float3)point) > radius*radius || !Solid(p)) continue;
                Remove(p);
                onRemoved?.Invoke(p);
                ++removed;
                foreach (var d in Faces) seeds.Add(p+d);
            }
            return removed;
        }

        internal void Flush()
        {
            foreach (var page in dirty)
            {
                vertices.Clear();
                colors.Clear();
                triangles.Clear();
                int3 baseKey = page*4;
                for (int i = 0; i < 64; ++i)
                {
                    var key = baseKey+new int3(i&3,(i>>2)&3,i>>4);
                    if (bricks.TryGetValue(key,out var b) && !b.Mask.IsEmpty()) DrawBrick(key,b);
                }
                if (!pages.TryGetValue(page,out var mesh))
                {
                    if (vertices.Count == 0) continue;
                    var part = new GameObject(scale == 4 ? "Cable works" : "Sandstone");
                    part.transform.SetParent(root,false);
                    mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                    pages.Add(page,mesh);
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial = material;
                }
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetTriangles(triangles,0);
                mesh.RecalculateNormals();
            }
            dirty.Clear();
        }

        static uint Row(Brick b,int y,int z) => b == null ? 0u : b.Mask.Row(y,z);

        void DrawBrick(int3 key,Brick b)
        {
            bricks.TryGetValue(key+Faces[0],out var right);
            bricks.TryGetValue(key+Faces[1],out var left);
            bricks.TryGetValue(key+Faces[2],out var up);
            bricks.TryGetValue(key+Faces[3],out var down);
            bricks.TryGetValue(key+Faces[4],out var front);
            bricks.TryGetValue(key+Faces[5],out var back);
            for (int z = 0; z < 16; ++z)
            for (int y = 0; y < 16; ++y)
            {
                uint row = b.Mask.Row(y,z);
                if (row == 0) continue;
                int3 min = key*16+new int3(0,y,z);
                DrawRow(min,b,0,row & ~((row>>1) | Row(right,y,z)<<15));
                DrawRow(min,b,1,row & ~((row<<1) | Row(left,y,z)>>15));
                DrawRow(min,b,2,row & ~(y == 15 ? Row(up,0,z) : b.Mask.Row(y+1,z)));
                DrawRow(min,b,3,row & ~(y == 0 ? Row(down,15,z) : b.Mask.Row(y-1,z)));
                DrawRow(min,b,4,row & ~(z == 15 ? Row(front,y,0) : b.Mask.Row(y,z+1)));
                DrawRow(min,b,5,row & ~(z == 0 ? Row(back,y,15) : b.Mask.Row(y,z-1)));
            }
        }

        void DrawRow(int3 start,Brick b,int face,uint bits)
        {
            while (bits != 0)
            {
                int i = math.tzcnt(bits);
                var p = start+new int3(i,0,0);
                byte tint = b.Tints == null ? (byte)0 : b.Tints[VoxelShape.Index(p)];
                int run = face < 2 ? 1 : math.tzcnt(~(bits>>i));
                if (b.Tints != null)
                    for (int k = 1; k < run; ++k)
                        if (b.Tints[VoxelShape.Index(p)+k] != tint) { run = k; break; }
                bits &= ~(((1u<<run)-1u)<<i);
                var d = Faces[face];
                var u = Faces[(face+2)%6];
                var v = Faces[((face&~1)+4)%6];
                int begin = vertices.Count;
                Color32 paint = Paint(p,tint);
                for (int j = 0; j < 4; ++j)
                {
                    var a = j == 0 || j == 3 ? -u : u;
                    var c = j < 2 ? -v : v;
                    var end = p + new int3(a.x+c.x > 0 ? run-1 : 0,0,0);
                    var vertex = ((float3)end+.5f+.5f*(float3)(d+a+c))*Cell;
                    vertices.Add(vertex);
                    if (scale == 2 && tint == Sand.Crust)
                    {
                        // These bytes are blend weights for the surface shader, not albedo.
                        colors.Add(Sand.Coating(vertex.x,vertex.z));
                        continue;
                    }
                    var q = end+d;
                    int ao = (Solid(q+a)?1:0)+(Solid(q+c)?1:0)+(Solid(q+a+c)?1:0);
                    float light = 1-.16f*ao;
                    colors.Add(new Color32((byte)(paint.r*light),(byte)(paint.g*light),(byte)(paint.b*light),paint.a));
                }
                triangles.Add(begin); triangles.Add(begin+1); triangles.Add(begin+2);
                triangles.Add(begin); triangles.Add(begin+2); triangles.Add(begin+3);
            }
        }

        Color32 Paint(int3 p,byte tint)
        {
            if (scale == 4) return Switchyard.Paint(tint);
            if (tint>=20 && tint<=23) return BoneChoir.Fossil(tint);
            if(p.y<0 && p.z>1640)
            {
                float bed=.79f+.4f*Badlands.Noise(p.y/4,p.x/32)+.16f*Badlands.Noise(p.x+p.z,p.y);
                return new Color32((byte)(96*bed),(byte)(138*bed),(byte)(148*bed),6);
            }
            if (p.x < -730 && p.z < -207)
            {
                float shale = .77f+.28f*Badlands.Noise(p.y/6,11)+.16f*Badlands.Noise(p.z,p.x);
                return new Color32((byte)(128*shale),(byte)(103*shale),(byte)(108*shale),6);
            }
            float band = .86f + .14f*Badlands.Noise(p.x+p.z,p.y)+.21f*Badlands.Noise(p.y/4,13);
            return new Color32((byte)(198*band),(byte)(112*band),(byte)(76*band),6);
        }

        public void Dispose()
        {
            foreach (var b in bricks.Values) if (b.Shape.IsCreated) b.Shape.Dispose();
            foreach (var mesh in pages.Values) if (mesh) UnityEngine.Object.Destroy(mesh);
            bricks.Clear();
            pages.Clear();
        }
    }
}
