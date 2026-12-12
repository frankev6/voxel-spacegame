using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Compacted columns have a continuous driving surface. Each edit changes tyre height too.</summary>
    internal sealed class Sand : IDisposable
    {
        const int Side = 64;
        readonly Dictionary<Vector2Int, Mesh> tiles = new Dictionary<Vector2Int, Mesh>();
        readonly Dictionary<Vector2Int, float> carved = new Dictionary<Vector2Int, float>();
        readonly Material material;
        readonly Transform root;

        internal Sand(Transform parent = null, Material surface = null)
        {
            material = surface;
            root = parent;
            if (material == null) return;
            for (int z = -4; z <= 10; ++z)
            for (int x = -6; x <= 4; ++x) UpdateTile(new Vector2Int(x,z));
        }

        static float Ease(float start, float end, float v) => SmoothStep(0,1,InverseLerp(start,end,v));

        internal static float Bed(float x, float z)
        {
            float u = .042f*z+.016f*x+1.2f*Sin(x*.026f)+.58f*Sin(z*.03f-x*.02f);
            float dunes = 13*(Sin(u)+.28f*Sin(2*u-.4f)+.11f*Cos(3*u)) +
                11*Sin(.047f*x+.013f*z) + 17*Cos(.019f*z-.025f*x) + 15*Sin(.028f*z+.005f*x);
            float dy = Max(0,Abs(z-159)-191);
            float road = Abs(Sqrt((x+77.5f)*(x+77.5f)+dy*dy)-68);
            float track = 1.35f*Sin(z*.062f) + 2.3f*Sin(z*.02f+x*.025f) + .21f*Sin(z*.166f+x*.12f);
            float straight = 1-Ease(7,42,Abs(x));
            straight *= 1-Ease(350,428,z);
            float result = Lerp(dunes, track, Max(straight,1-Ease(7,43,road)));
            float ramp = Max(0,z-86);
            result += Min(10,.0054f*ramp*ramp)*(1-Ease(129,141,z))*(1-Ease(3.4f,8.8f,Abs(x)));
            result *= Ease(20,54,Sqrt(x*x+z*z));
            // A continuous slip face turns the outer dune back toward the basin.
            return result + 85*Ease(0,65,Max(Abs(x+32)-245,Abs(z-224)-385));
        }

        float Sample(int x, int z) => carved.TryGetValue(new Vector2Int(x,z), out var h) ? h : Bed(x,z);

        internal float Height(float x, float z)
        {
            int i = FloorToInt(x), j = FloorToInt(z);
            x -= i;
            z -= j;
            if (x+z <= 1)
                return Sample(i,j)*(1-x-z) + Sample(i+1,j)*x + Sample(i,j+1)*z;
            return Sample(i+1,j+1)*(x+z-1) + Sample(i+1,j)*(1-z) + Sample(i,j+1)*(1-x);
        }

        internal void Cut(Vector3 centre)
        {
            int ox = RoundToInt(centre.x), oz = RoundToInt(centre.z);
            for (int x = ox-3; x <= ox+3; x++)
            for (int z = oz-3; z <= oz+3; z++)
            {
                float d = (x-ox)*(x-ox)+(z-oz)*(z-oz);
                if (d >= 10) continue;
                carved[new Vector2Int(x,z)] = Max(Bed(x,z)-8,Sample(x,z)-Round((10-d)*.6f)*.25f);
            }
            if (material == null) return;
            for (int i = (ox-4)>>6; i <= (ox+4)>>6; i++)
            for (int j = (oz-4)>>6; j <= (oz+4)>>6; j++) UpdateTile(new Vector2Int(i,j));
        }

        void UpdateTile(Vector2Int key)
        {
            if (!tiles.TryGetValue(key,out var mesh))
            {
                var tile = new GameObject("Slip face");
                tile.transform.SetParent(root,false);
                mesh = new Mesh();
                tiles.Add(key,mesh);
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                tile.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            const int Width = Side+1;
            var p = new Vector3[Width*Width];
            var c = new Color32[p.Length];
            var t = new int[Side*Side*6];
            int face = 0;
            for (int z = 0; z <= Side; z++)
            for (int x = 0; x <= Side; x++)
            {
                int i = x+Side*key.x, j = z+Side*key.y, k = x+Width*z;
                p[k] = new Vector3(i, Sample(i,j),j);
                c[k] = new Color32(225,154,88,5);
                if (z == Side || x == Side) continue;
                t[face++] = k; t[face++] = k+Width; t[face++] = k+1;
                t[face++] = k+1; t[face++] = k+Width; t[face++] = k+Width+1;
            }
            mesh.vertices = p;
            mesh.colors32 = c;
            mesh.triangles = t;
            mesh.RecalculateNormals();
        }

        public void Dispose()
        {
            foreach (var mesh in tiles.Values) UnityEngine.Object.Destroy(mesh);
        }
    }
}
