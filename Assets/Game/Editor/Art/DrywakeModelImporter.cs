using System;
using System.IO;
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
                using var input = new BinaryReader(new MemoryStream(File.ReadAllBytes(context.assetPath)));
                var root = StudyReader.Read(input, Path.GetFileNameWithoutExtension(context.assetPath), surface);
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
    }
}
