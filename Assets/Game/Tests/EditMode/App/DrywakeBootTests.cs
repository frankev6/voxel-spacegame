using System.IO;
using System.Linq;
using Game.App.Drywake;
using Game.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    public class DrywakeBootTests
    {
        [TestCase(null)]
        [TestCase("version https://git-lfs.github.com/spec/v1\noid sha256:abc\nsize 9233656\n")]
        public void MissingModelLibraryExplainsHowToRestoreTheCheckout(string source)
        {
            var asset = source == null ? null : new TextAsset(source);
            try
            {
                var error = Assert.Throws<InvalidDataException>(() => ModelLibrary.ReadDesigns(asset));
                StringAssert.Contains("git lfs pull", error.Message);
            }
            finally
            {
                if (asset) Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void EditorAndPlayerOpenSameSceneWithoutSpaceRoot()
        {
            CollectionAssert.AreEqual(new[] { DrywakeBuild.Scene },
                EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
            var dependencies = AssetDatabase.GetDependencies(DrywakeBuild.Scene);
            CollectionAssert.Contains(dependencies, "Assets/Game/App/Drywake/Art.bytes");
            Assert.IsFalse(dependencies.Any(p => p.EndsWith("GameRoot.prefab")));
            Assert.Greater(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/App/Drywake/Art.bytes").bytes.Length, 100000);
        }
    }
}
