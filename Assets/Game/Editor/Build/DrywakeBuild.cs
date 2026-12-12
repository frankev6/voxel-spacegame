using System;
using System.IO;
using Game.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor.Build
{
    public static class DrywakeBuild
    {
        internal const string Scene = "Assets/Game/Scenes/Drywake.unity";

        [InitializeOnLoadMethod]
        static void UsePlayground()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene);
        }

        [MenuItem("Game/Drywake/Build Mac")]
        public static void BuildMac()
        {
            string title = PlayerSettings.productName;
            var fullscreen = PlayerSettings.fullScreenMode;
            var platform = UnityEditor.Build.NamedBuildTarget.Standalone;
            string bundle = PlayerSettings.GetApplicationIdentifier(platform);
            try
            {
                PlayerSettings.productName = "Drywake";
                PlayerSettings.SetApplicationIdentifier(platform, "com.koalastudios.drywake.playtest");
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                BuildScene();
            }
            finally
            {
                PlayerSettings.productName = title;
                PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.SetApplicationIdentifier(platform,bundle);
            }
        }

        static void BuildScene()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = BuildTarget.StandaloneOSX,
                locationPathName = Path.GetFullPath("Builds/Unity/Stage/Drywake.app"),
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Drywake build " + report.summary.result);
            Directory.CreateDirectory("Logs/wld");
            using (var output = File.CreateText("Logs/wld/packed-assets.txt"))
                foreach (var group in report.packedAssets)
                    foreach (var asset in group.contents) output.WriteLine(asset.sourceAssetPath);
            GameLog.Info(LogCategories.Editor,"Drywake Mac OK");
        }
    }
}
