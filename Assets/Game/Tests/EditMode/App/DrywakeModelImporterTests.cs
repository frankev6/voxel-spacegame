using System;
using System.IO;
using System.Linq;
using System.Text;
using Game.App.Drywake;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    /// <summary>SPEC-94 WLD-034. Verify the imported asset and stable references across a real reimport.</summary>
    [Category("Drywake")]
    public sealed class DrywakeModelImporterTests
    {
        const string Layout = @"{""nodes"":[
            {""name"":""body"",""parent"":"""",""mesh"":""hull"",""position"":[1,0,0],""rotation"":[0,0,0,1],""millimetres"":2},
            {""name"":""cargo"",""parent"":""body"",""mesh"":"""",""position"":[0,0.82,0],""rotation"":[0,0.7071068,0,0.7071068]}]}";

        static byte[] Triangle(string layout = Layout, short width = 30000, int lastIndex = 2, int count = 3)
        {
            using var buffer = new MemoryStream();
            using var writer = new BinaryWriter(buffer);
            writer.Write(0x314D5744);
            writer.Write(1);
            writer.Write("hull");
            writer.Write(count);
            writer.Write(3);
            for (int i = 0; i < 3; i++)
            {
                writer.Write((short)(i == 1 ? width : 0));
                writer.Write((short)(i == 2 ? 500 : 0));
                writer.Write((short)0);
                writer.Write(new byte[] { 0,0,127, 255,64,25, 2, 0,0,0 });
            }
            writer.Write(0);
            writer.Write(1);
            writer.Write(lastIndex);
            writer.Write(Encoding.UTF8.GetBytes(layout));
            return buffer.ToArray();
        }

        static GameObject Import(string path, byte[] data)
        {
            File.WriteAllBytes(path, data);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(model, Is.Not.Null);
            Assert.That(model.GetComponentsInChildren<Collider>(), Is.Empty);
            var surface = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/App/Drywake/Ochre.mat");
            Assert.That(surface, Is.Not.Null);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                Assert.That(renderer.sharedMaterial, Is.EqualTo(surface));
            return model;
        }

        static (string guid, long id) Identity(Mesh mesh)
        {
            Assert.That(AssetDatabase.TryGetGUIDAndLocalFileIdentifier(mesh, out string guid, out long id), Is.True);
            return (guid, id);
        }

        [Test]
        public void Reimport_ChangesSizeButPreservesMeshKeyAxesNormalsPaintAndSocket()
        {
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/DrywakeModelTest.dwmodel");
            try
            {
                var model = Import(path, Triangle());
                var mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                var identity = Identity(mesh);
                Assert.That(mesh.name, Is.EqualTo("hull"));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(60f).Within(.0001f));
                Assert.That(Vector3.Distance(mesh.vertices[2], Vector3.back), Is.LessThan(.0001f));
                Assert.That(mesh.normals[0], Is.EqualTo(Vector3.up));
                Assert.That(mesh.triangles, Is.EqualTo(new[] {0,1,2}));
                Assert.That(mesh.colors32[0], Is.EqualTo(new Color32(255,64,25,2)));

                model = Import(path, Triangle(width: 25000));
                mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.That(Identity(mesh), Is.EqualTo(identity));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(50f).Within(.0001f));
                var socket = model.transform.Find("body/cargo");
                Assert.That(socket.GetComponent<MeshFilter>(), Is.Null);
                Assert.That(Vector3.Distance(socket.position, new Vector3(1,.82f,0)), Is.LessThan(.0001f));
                Assert.That(Vector3.Dot(socket.forward, Vector3.right), Is.GreaterThan(.999f));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }

        [Test]
        public void Read_BadCountsIndicesReferencesOrRotations_AreRejectedBeforePublication()
        {
            void Reject(byte[] bytes)
            {
                using var input = new BinaryReader(new MemoryStream(bytes));
                Assert.Throws<InvalidDataException>(() => StudyReader.Read(input, "invalid", null));
            }
            Reject(Triangle(count: int.MaxValue));
            Reject(Triangle(lastIndex: 3));
            Reject(Triangle(Layout.Replace("\"cargo\"", "\"body\"")));
            Reject(Triangle(Layout.Replace("\"parent\":\"body\"", "\"parent\":\"missing\"")));
            Reject(Triangle(Layout.Replace("\"mesh\":\"\"", "\"mesh\":\"hull\"")));
            Reject(Triangle(Layout.Replace("[0,0,0,1]", "[0,0,0,0]")));
            Reject(Triangle(Layout.Replace("millimetres\":2", "millimetres\":1025")));
        }

        [Test]
        public void Release_InactiveStudy_DestroysOwnedMeshAndLeavesMaterialIntact()
        {
            var surface = AssetDatabase.LoadAssetAtPath<Material>("Assets/Game/App/Drywake/Ochre.mat");
            using var input = new BinaryReader(new MemoryStream(Triangle()));
            var root = StudyReader.Read(input, "preview", surface);
            var mesh = root.GetComponentInChildren<MeshFilter>().sharedMesh;
            root.SetActive(false);
            StudyReader.Release(root);
            Assert.That(!root && !mesh && surface, Is.True);
        }

        [Test]
        public void LiveWalk_GenericStudy_UsesCommandOrderRealSupportsAndLeavesPackedMarketOut()
        {
            string folder=Path.Combine("Logs",Path.GetRandomFileName());
            Directory.CreateDirectory(folder);
            var stage=new GameObject("walk test");
            try
            {
                File.WriteAllLines(Path.Combine(folder,"lineup.txt"),new[]{"0 small","0 large"});
                File.WriteAllBytes(Path.Combine(folder,"1.dwmodel"),Triangle(width:750));
                File.WriteAllBytes(Path.Combine(folder,"2.dwmodel"),Triangle(width:2000));
                using var valley=new Valley(DrywakeFittingTests.ReadDesigns());
                using var walk=new LiveWalk(folder,stage.transform,null,valley);
                float yaw=0,pitch=0;
                Assert.That(stage.transform.childCount,Is.EqualTo(2));
                Assert.That(walk.Visit(2,ref yaw,ref pitch) && valley.Sim.DiverGrounded);
                var bounds=stage.transform.Find("large/body").GetComponent<MeshRenderer>().bounds;
                Assert.That(bounds.size.x,Is.EqualTo(4).Within(.001f));
                Assert.That(valley.Sim.Diver.Position.x,Is.EqualTo(bounds.center.x).Within(.001f));
                Assert.That(valley.Rocks.Solid(bounds.center+Vector3.up*.1f));
                Assert.That(valley.Rocks.Solid(MarketWalk.Stop(6).Origin+Vector3.up),Is.False);
                Assert.That(walk.Visit(3,ref yaw,ref pitch),Is.False);
                Assert.That(walk.Visit(1,ref yaw,ref pitch) && valley.Sim.DiverGrounded);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stage);
                Directory.Delete(folder,true);
            }
        }

        // Supply both independent exports for the WLD-034 acceptance pass. No committed game asset is required.
        [Test]
        public void Bobbin_WhenExported_ReimportMovesWheelPivotsAndKeepsTheEmptySocket()
        {
            string original = Environment.GetEnvironmentVariable("DRYWAKE_STUDY");
            string edited = Environment.GetEnvironmentVariable("DRYWAKE_STUDY_EDIT");
            if (string.IsNullOrEmpty(original) && string.IsNullOrEmpty(edited))
                Assert.Ignore("Supply DRYWAKE_STUDY and DRYWAKE_STUDY_EDIT for the Python export check.");
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/DrywakeBobbinTest.dwmodel");
            try
            {
                (string, long) Inspect(string file, float span)
                {
                    var model = Import(path, File.ReadAllBytes(file));
                    var body = model.transform.Find("body");
                    Assert.That(body.localPosition, Is.EqualTo(Vector3.zero));
                    foreach (var side in new[] { -1, 1 })
                    {
                        var wheel = body.Find(side < 0 ? "wheel_L" : "wheel_R");
                        Assert.That(Vector3.Distance(wheel.localPosition, new Vector3(side*span,.16f,0)), Is.LessThan(.0001f));
                    }
                    var cargo = body.Find("cargo");
                    Assert.That(cargo.GetComponent<MeshFilter>(), Is.Null);
                    Assert.That(Vector3.Distance(cargo.localPosition, new Vector3(0,.82f,0)), Is.LessThan(.0001f));
                    var meshes = model.GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray();
                    var surfaces = meshes.SelectMany(m => m.colors32).Select(c => c.a).Distinct().OrderBy(v => v).ToArray();
                    foreach (byte id in new byte[] { 1, 2, 4 })
                        Assert.That(surfaces, Does.Contain(id));
                    Assert.That(meshes.All(m => m.bounds.size.magnitude < 4f), Is.True, "Staging scenery or cable in model");
                    TestContext.WriteLine($"Bobbin span={span} cargo={cargo.localPosition} meshes={meshes.Length} " +
                        $"vertices={meshes.Sum(m => m.vertexCount)} triangles={meshes.Sum(m => m.triangles.Length)/3} " +
                        $"surfaces={string.Join(",", surfaces)}");
                    return Identity(body.GetComponent<MeshFilter>().sharedMesh);
                }
                var key = Inspect(original, .52f);
                Assert.That(Inspect(edited, .64f), Is.EqualTo(key));
            }
            finally { AssetDatabase.DeleteAsset(path); }
        }
    }
}
