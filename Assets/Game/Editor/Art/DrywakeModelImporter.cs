using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Game.App.Drywake;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Game.Editor.Art
{
    /// <summary>SPEC-94 WLD-034. Import one authored visual with stable mesh keys and attachment transforms.</summary>
    [ScriptedImporter(1, "dwmodel")]
    public sealed class DrywakeModelImporter : ScriptedImporter
    {
        const string SurfacePath = "Assets/Game/App/Drywake/Ochre.mat";

        [Serializable]
        sealed class Hierarchy
        {
            public Node[] nodes = null;
        }

        [Serializable]
        sealed class Node
        {
            public string name = null, parent = null, mesh = null;
            public float[] position = null, rotation = null;
            public int millimetres = 0;
        }

        public override void OnImportAsset(AssetImportContext context)
        {
            context.DependsOnArtifact(SurfacePath);
            var surface = AssetDatabase.LoadAssetAtPath<Material>(SurfacePath);
            if (!surface)
            {
                context.LogImportError($"Missing shared material at {SurfacePath}.");
                return;
            }

            try
            {
                using var input = new BinaryReader(File.OpenRead(context.assetPath));
                var root = Read(input, Path.GetFileNameWithoutExtension(context.assetPath), surface);
                context.AddObjectToAsset("root", root);
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                    context.AddObjectToAsset("mesh:" + filter.sharedMesh.name, filter.sharedMesh);
                context.SetMainObject(root);
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException ||
                                          error is ArgumentException || error is OverflowException)
            {
                context.LogImportError($"Invalid Drywake model {context.assetPath}. {error.Message}");
            }
        }

        internal static GameObject Read(BinaryReader input, string name, Material surface)
        {
            // DWM1 contains indexed DW02 mesh records, then a parent-first UTF-8 hierarchy.
            // Read the offsets first so a large piece can select its own precision before decoding.
            if (input.ReadUInt32() != 0x314D5744) throw new InvalidDataException("Expected DWM1.");
            var stream = input.BaseStream;
            int count = input.ReadInt32();
            if (count < 1 || count > stream.Length / 70) throw new InvalidDataException("Invalid mesh count.");
            var offsets = new Dictionary<string, (long offset, int vertices, int indices)>();
            for (int i = 0; i < count; i++)
            {
                int length = input.ReadByte();
                if (length < 1 || length > 100) throw new InvalidDataException("Invalid mesh key length.");
                var bytes = input.ReadBytes(length);
                if (bytes.Length != length || Array.Exists(bytes, b => b < 32 || b > 126))
                    throw new InvalidDataException("Expected an ASCII mesh key.");
                string key = Encoding.ASCII.GetString(bytes);
                int n = input.ReadInt32(), m = input.ReadInt32();
                long size = 16L*n + 4L*m;
                if (n < 3 || m < 3 || m % 3 != 0 || size > stream.Length - stream.Position ||
                    !offsets.TryAdd(key, (stream.Position, n, m)))
                    throw new InvalidDataException($"Invalid or duplicate mesh {key}.");
                stream.Position += size;
            }

            var json = new UTF8Encoding(false, true).GetString(input.ReadBytes(checked((int)(stream.Length - stream.Position))));
            var nodes = JsonUtility.FromJson<Hierarchy>(json)?.nodes;
            if (nodes == null || nodes.Length < count) throw new InvalidDataException("Missing mesh nodes.");

            var root = new GameObject(name);
            var parents = new Dictionary<string, Transform> { [""] = root.transform };
            try
            {
                foreach (var node in nodes)
                {
                    if (node == null || string.IsNullOrWhiteSpace(node.name) || node.name.Contains("/") ||
                        parents.ContainsKey(node.name) || node.parent == null || !parents.TryGetValue(node.parent, out var parent))
                        throw new InvalidDataException("Node names must be unique and follow their parents.");
                    var p = node.position;
                    var q = node.rotation;
                    if (p == null || p.Length != 3 || Array.Exists(p, f => !float.IsFinite(f)) ||
                        q == null || q.Length != 4 || node.millimetres < 0 || node.millimetres > 1024)
                        throw new InvalidDataException($"Invalid local transform or scale on {node.name}.");
                    var rotation = new Quaternion(q[0],q[1],q[2],q[3]);
                    if (!(Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1f) < .001f))
                        throw new InvalidDataException($"Invalid rotation on {node.name}.");
                    var child = new GameObject(node.name);
                    child.transform.SetParent(parent, false);
                    child.transform.SetLocalPositionAndRotation(new Vector3(p[0],p[1],p[2]), rotation.normalized);
                    parents.Add(node.name, child.transform);
                    if (node.mesh == "") continue; // Empty local pivot or fitting socket.
                    if (node.mesh == null || !offsets.Remove(node.mesh, out var record))
                        throw new InvalidDataException($"Unknown or repeated mesh on {node.name}.");
                    stream.Position = record.offset;
                    child.AddComponent<MeshFilter>().sharedMesh = ModelLibrary.ReadMesh(input, node.mesh,
                        record.vertices, record.indices, Math.Max(1, node.millimetres));
                    child.AddComponent<MeshRenderer>().sharedMaterial = surface;
                }
                if (offsets.Count > 0) throw new InvalidDataException("Unattached meshes in model.");
                return root;
            }
            catch
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
                    if (filter.sharedMesh) DestroyImmediate(filter.sharedMesh);
                DestroyImmediate(root);
                throw;
            }
        }
    }
}
