using System.Linq;
using Game.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests.EditMode.App
{
    public class DrywakeBootTests
    {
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
