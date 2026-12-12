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
    /// <summary>SPEC-94. Half-metre cliffs. Every visible face and every contact comes from the same bit.</summary>
    internal sealed class Badlands : IDisposable
    {
        const float Cell = .5f;
        const float Span = 16 * Cell;
        sealed class Brick
        {
            public BrickMaskBits Mask;
            public BlobAssetReference<Collider> Shape;
            public Mesh Surface;
        }

        readonly Dictionary<int3, Brick> rocks = new Dictionary<int3, Brick>();
        readonly HashSet<int3> dirty = new HashSet<int3>();
        readonly Material material;
        readonly Transform root;
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> triangles = new List<int>();
        static readonly int3[] Directions =
        {
            new int3(1,0,0), new int3(-1,0,0), new int3(0,1,0),
            new int3(0,-1,0), new int3(0,0,1), new int3(0,0,-1)
        };

        internal Badlands(Transform parent = null, Material surface = null)
        {
            root = parent;
            material = surface;
        }

        static int3 CellOf(Vector3 p) => (int3)math.floor((float3)p / Cell);
        static Vector3 Origin(int3 key) => (float3)key * Span;
        internal bool Solid(Vector3 p) => Solid(CellOf(p));
        bool Solid(int3 p) => rocks.TryGetValue(VoxelShape.Brick(p), out var b) && b.Mask.Get(VoxelShape.Index(p));

        internal void Column(int x, int z, int bottom, int top)
        {
            for (int y = bottom; y < top;)
            {
                var p = new int3(x, y, z);
                var key = VoxelShape.Brick(p);
                if (!rocks.TryGetValue(key, out var b)) rocks.Add(key, b = new Brick());
                for (int stop = Min(top, (key.y + 1) * 16); y < stop; y++)
                    b.Mask.Set(VoxelShape.Index(new int3(x, y, z)), true);
            }
        }

        static float Noise(int x, int y) => ((math.hash(new int2(x, y)) & 1023u) / 1023f) - .5f;

        internal void Populate()
        {
            var beds = new RockBeds();
            // The through line has two widths. A high truck fits left and the launch follows the right.
            Vault(beds,65, 6, 24, 35);
            Vault(beds,260, 43, 42, 47);
            Mesa(beds,31, 50, 16, 18, 39);
            Mesa(beds,-42, 63, 16, 19, 49);
            Mesa(beds,-34, 218, 13, 22, 39);
            Mesa(beds,21, 216, 18, 19, 42);
            Mesa(beds,21, 290, 16, 18, 33);
            Mesa(beds,-26, 214, 9, 12, 23);
            Mesa(beds,54, 244, 27, 59, 68);
            Mesa(beds,-51, 280, 25, 45, 63);
            Mesa(beds,-34, 29, 10, 9, 16);
            Mesa(beds,19, 20, 6, 6, 10);
            Mesa(beds,45, 148, 18, 17, 50);
            Mesa(beds,-68, 150, 14, 27, 46);
            Mesa(beds,-73, 384, 26, 21, 67);
            Mesa(beds,-52, -32, 14, 10, 24);
            Mesa(beds,34, -27, 10, 17, 37);
            Mesa(beds,11, 405, 12, 11, 33);
            for (int i = 0; i < 20; i++)
                Mesa(beds,i % 2 == 0 ? -229 + Noise(i, 1)*39 : 134 + Noise(i, 2)*68,
                    -106 + 78*(i/2) + Noise(i, 3)*38, 14 + i%6, 13 + i%8, 48 + Noise(i, 4)*55);
            beds.Bake(this);
            if (material != null)
                foreach (var entry in rocks) Rebuild(entry.Key, entry.Value);
        }

        void Vault(RockBeds beds, int z0, int halfDepth, int top, int width)
        {
            for (int x = -width*2; x < width*2; x++)
            {
                float lateral = x * Cell;
                float lip = 2*Sin(.42f*lateral) + Noise(x>>2,z0)*3;
                float ledge = halfDepth > 20 ? 7 : 3;
                for (int z = -2*halfDepth-32; z <= 2*halfDepth+32; z++)
                {
                    float bend = lateral + 1.4f*Sin(z*.15f);
                    float edge = Abs(z*Cell) - halfDepth - lip;
                    if (edge > ledge+1.5f) continue;
                    float cap = top + 4*Sin(.27f*bend) + .37f*Abs(bend) + 2*Cos(z*.16f) + 6*Noise(x>>3,z>>3) + Noise(x,z);
                    float a = bend/16;
                    float roof = 5 + 12*Sqrt(Max(0,1-a*a)) + Sin(z*.31f) + Noise(x>>1,z>>2)*2;
                    if (Abs(bend) > 15.6f + Noise(x>>2,z>>2)*1.3f) roof = -14;
                    // Correlated strata make the front and the inside of the vault step back by different amounts.
                    int hi = CeilToInt(cap*2);
                    int lo = FloorToInt(roof*2);
                    for (int layer = lo >> 2; layer <= hi >> 2; ++layer)
                    {
                        float shelf = ledge*(.52f*Sin(layer*1.47f+.058f*x)+Noise(x>>3,layer)*.78f);
                        if (edge > shelf + Noise(x,layer)*.84f) continue;
                        if (lo < 0 && Abs(bend) < 18+Noise(layer,x>>3)*2 && layer < 6 && Abs(bend)<15+Sin(layer*1.34f)) continue;
                        beds.Add(x-8,z+2*z0,Max(lo,4*layer),Min(hi,4*layer+4));
                    }
                }
            }
        }

        void Mesa(RockBeds beds, float x0, float z0, int rx, int rz, float height)
        {
            // Stacked beds with different erosion lengths leave horizontal shelves and vertical joint lines.
            float ground = Sand.Bed(x0,z0);
            for (int j = -2*rz; j < 2*rz; j++)
            for (int i = -2*rx; i < 2*rx; i++)
            {
                float u = i*Cell/rx, v = j*Cell/rz;
                float edge = Max(Abs(u),Abs(v)) + .32f*Min(Abs(u),Abs(v)) +
                    .09f*Sin(i*.39f+j*.12f) + .17f*Noise(i>>2,j>>2) + .04f*Noise(i,j);
                if (edge > 1.14f) continue;
                int x = FloorToInt(x0*2)+i, z = FloorToInt(z0*2)+j;
                float crown = height*(1.04f - .22f*edge + .11f*Noise(i>>3,j>>3)) + 2*Noise(i>>1,j>>1);
                for (int k = -4; k < 12; k++)
                {
                    if (edge > 1 - .026f*k + .22f*Noise(k,(int)x0)) continue;
                    int lo = FloorToInt(2*(ground + k*height/10));
                    int hi = FloorToInt(2*(ground + Min(crown,(k+1)*height/10)));
                    beds.Add(x,z,lo,hi);
                }
            }
        }

        internal bool Contact(Vector3 p, Quaternion rot, BlobAssetReference<Collider> body, float radius,
            ref Vector3 normal, ref float depth)
        {
            int3 lo = VoxelShape.Brick(CellOf(p - Vector3.one*radius));
            int3 hi = VoxelShape.Brick(CellOf(p + Vector3.one*radius));
            bool found = false;
            for (int z = lo.z; z <= hi.z; ++z)
            for (int y = lo.y; y <= hi.y; ++y)
            for (int x = lo.x; x <= hi.x; ++x)
            {
                var key = new int3(x,y,z);
                if (!rocks.TryGetValue(key, out var b) || b.Mask.IsEmpty()) continue;
                if (!b.Shape.IsCreated) b.Shape = VoxelShape.Build(b.Mask, Cell);
                found |= VoxelShape.Touch(b.Shape, p-Origin(key), rot, body, ref normal, ref depth);
            }
            return found;
        }

        internal int Cut(Vector3 point, float radius)
        {
            int removed = 0;
            int3 low = CellOf(point-Vector3.one*radius), high = CellOf(point+Vector3.one*radius);
            dirty.Clear();
            for (int z = low.z; z <= high.z; z++)
            for (int y = low.y; y <= high.y; y++)
            for (int x = low.x; x <= high.x; x++)
            {
                int3 p = new int3(x,y,z);
                if (math.distancesq(((float3)p+.5f)*Cell,(float3)point) > radius*radius || !Solid(p)) continue;
                Remove(p);
                ++removed;
            }
            if (removed > 0) removed += ReleaseLoose(low-3,high+3);
            if (material != null)
                foreach (var key in dirty) if (rocks.TryGetValue(key, out var b)) Rebuild(key,b);
            return removed;
        }

        void Remove(int3 p)
        {
            var key = VoxelShape.Brick(p);
            var brick = rocks[key];
            brick.Mask.Set(VoxelShape.Index(p),false);
            if (brick.Shape.IsCreated) { brick.Shape.Dispose(); brick.Shape = default; }
            dirty.Add(key);
            foreach (var d in Directions) dirty.Add(VoxelShape.Brick(p+d));
        }

        // Bound the cut to a local volume. Any connection through its boundary is conservatively supported.
        readonly HashSet<int3> loose = new HashSet<int3>();
        readonly Queue<int3> anchored = new Queue<int3>();
        int ReleaseLoose(int3 lo, int3 hi)
        {
            loose.Clear();
            for (int z = lo.z; z <= hi.z; z++)
            for (int x = lo.x; x <= hi.x; x++)
            {
                float bed = Sand.Bed((x+.5f)*Cell,(z+.5f)*Cell);
                for (int y = lo.y; y <= hi.y; y++)
                {
                    int3 p = new int3(x,y,z);
                    if (!Solid(p)) continue;
                    if (math.any(p == lo | p == hi) || y*Cell <= bed) anchored.Enqueue(p);
                    else loose.Add(p);
                }
            }
            while (anchored.Count > 0)
            {
                int3 p = anchored.Dequeue();
                foreach (var d in Directions)
                    if (loose.Remove(p+d)) anchored.Enqueue(p+d);
            }
            foreach (var p in loose) Remove(p);
            return loose.Count;
        }

        void Rebuild(int3 key, Brick b)
        {
            vertices.Clear();
            colors.Clear();
            triangles.Clear();
            int3 min = key*16;
            for (int i = 0; i < 4096; i++)
            {
                if (!b.Mask.Get(i)) continue;
                int3 p = min + new int3(i&15,(i>>4)&15,i>>8);
                for (int face = 0; face < 6; face++)
                {
                    var d = Directions[face];
                    var q = p + d;
                    bool inside = math.all(VoxelShape.Brick(q) == key);
                    if (inside ? b.Mask.Get(VoxelShape.Index(q)) : Solid(q)) continue;
                    var u = Directions[(face+2)%6];
                    var v = Directions[((face&~1)+4)%6];
                    float tint = .83f + .22f*Noise(p.x+p.z,p.y) + .23f*Noise(p.y/3,13);
                    int start = vertices.Count;
                    for (int j = 0; j < 4; ++j)
                    {
                        var a = j == 0 || j == 3 ? -u : u;
                        var c = j < 2 ? -v : v;
                        int ao = (Solid(q+a)?1:0) + (Solid(q+c)?1:0) + (Solid(q+a+c)?1:0);
                        float light = tint * (1-.17f*ao);
                        vertices.Add(((float3)p+.5f+.5f*(float3)(d+a+c))*Cell);
                        colors.Add(new Color32((byte)(196*light),(byte)(109*light),(byte)(69*light),6));
                    }
                    triangles.Add(start); triangles.Add(start+1); triangles.Add(start+2);
                    triangles.Add(start); triangles.Add(start+2); triangles.Add(start+3);
                }
            }
            if (b.Surface == null && vertices.Count == 0) return;
            if (b.Surface == null)
            {
                var piece = new GameObject("Sandstone");
                piece.transform.SetParent(root, false);
                b.Surface = new Mesh { indexFormat = IndexFormat.UInt32 };
                piece.AddComponent<MeshFilter>().sharedMesh = b.Surface;
                piece.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            b.Surface.Clear();
            b.Surface.SetVertices(vertices);
            b.Surface.SetColors(colors);
            b.Surface.SetTriangles(triangles,0);
            b.Surface.RecalculateNormals();
        }

        public void Dispose()
        {
            foreach (var b in rocks.Values)
            {
                if (b.Shape.IsCreated) b.Shape.Dispose();
                if (b.Surface) UnityEngine.Object.Destroy(b.Surface);
            }
            rocks.Clear();
        }
    }
}
