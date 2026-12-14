using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.App.Drywake
{
    /// <summary>SPEC-94. Shared procedural metalwork, millimetre positions and vertex pigment from the book.</summary>
    internal sealed class ModelLibrary : IDisposable
    {
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly Material material;
        internal readonly List<Fitting>[] Plans;

        internal ModelLibrary(TextAsset library, Material surface)
        {
            material = surface;
            Plans = ReadDesigns(library, meshes);
            meshes.Add("26",ReefMesh.Tank());
            meshes.Add("27",ReefMesh.Screw());
        }

        internal static List<Fitting>[] ReadDesigns(TextAsset library, Dictionary<string, Mesh> meshes = null)
        {
            var bytes = library ? library.bytes : null;
            if (bytes == null || bytes.Length < 8 || System.Text.Encoding.ASCII.GetString(bytes, 0, 8) == "version ")
                throw new InvalidDataException("Drywake Art.bytes is missing or still a Git LFS pointer. Close Unity, run git lfs install and git lfs pull in the project folder, then reopen.");
            using var input = new BinaryReader(new MemoryStream(bytes));
            if (input.ReadUInt32() != 0x32305744) throw new InvalidDataException("Drywake bake version mismatch.");
            int count = input.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                string key = input.ReadString();
                int n = input.ReadInt32(), m = input.ReadInt32();
                if (meshes == null)
                {
                    input.BaseStream.Position += 16L*n + 4L*m;
                    continue;
                }
                meshes.Add(key, ReadMesh(input, key, n, m));
            }
            var plans = new List<Fitting>[input.ReadInt32()];
            for (int k = 0; k < plans.Length; k++)
            {
                var plan = plans[k] = new List<Fitting>();
                for (int i = input.ReadInt32(); i > 0; --i) plan.Add(Fitting.Read(input));
            }
            if (plans.Length != GarageDesigns.Lantern) throw new InvalidDataException("Unexpected DW02 plan count.");
            Array.Resize(ref plans,GarageDesigns.Count);
            plans[GarageDesigns.Lantern]=Sounding.Tender();
            return plans;
        }

        // DW02 and standalone concept meshes use the same vertex record and axes.
        internal static Mesh ReadMesh(BinaryReader input, string key, int n, int m, int millimetres = 1)
        {
            if (n < 3 || m < 3 || m % 3 != 0 || 16L*n + 4L*m > input.BaseStream.Length - input.BaseStream.Position)
                throw new InvalidDataException($"Invalid vertex or index count for {key}.");
            var points = new Vector3[n];
            var normals = new Vector3[n];
            var pigments = new Color32[n];
            var indices = new int[m];
            for (int v = 0; v < n; v++)
            {
                int x = input.ReadInt16(), y = input.ReadInt16(), z = input.ReadInt16();
                points[v] = new Vector3(x,z,-y) * (.001f * millimetres);
                int u = input.ReadSByte(), w = input.ReadSByte(), t = input.ReadSByte();
                normals[v] = new Vector3(u,t,-w) / 127;
                pigments[v] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
                input.BaseStream.Position += 3;
            }
            // (X, Z, -Y) is a rotation. Reversing the winding would expose the backs of the panels.
            for (int j = 0; j < m; j++)
            {
                int index = input.ReadInt32();
                if ((uint)index >= (uint)n) throw new InvalidDataException($"Index outside mesh {key}.");
                indices[j] = index;
            }
            return new Mesh { name = key, indexFormat = IndexFormat.UInt32,
                vertices = points, normals = normals, colors32 = pigments, triangles = indices };
        }

        internal Mesh Shape(string key) => meshes[key];

        internal Transform Show(string key, Transform parent, Vector3 local, int paint = 0)
        {
            var obj = new GameObject(key);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = local;
            obj.AddComponent<MeshFilter>().sharedMesh = Shape(key);
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (paint != 0)
            {
                var properties = new MaterialPropertyBlock();
                properties.SetFloat("_Swatch", paint);
                renderer.SetPropertyBlock(properties);
            }
            return obj.transform;
        }

        public void Dispose()
        {
            foreach (var mesh in meshes.Values)
            {
                if (Application.isPlaying) UnityEngine.Object.Destroy(mesh);
                else UnityEngine.Object.DestroyImmediate(mesh);
            }
        }
    }
}
