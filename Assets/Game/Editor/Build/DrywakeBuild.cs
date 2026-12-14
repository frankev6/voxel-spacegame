using System;
using System.IO;
using Game.App.Drywake;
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
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/Unity/Stage/Drywake.app");

        // The local file reader is compiled only into this authoring player and the Editor.
        public static void BuildWalk() => Build(BuildTarget.StandaloneOSX, "Builds/Unity/Walk/Drywake.app",true);

        [MenuItem("Game/Drywake/Build Windows x64")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Unity/Windows/Drywake.exe");

        static void Build(BuildTarget target, string path, bool walk=false)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"Install {target} build support for this Editor in Unity Hub.");
            // An LFS pointer imports as a TextAsset too. Decode the plans before touching player settings.
            ModelLibrary.ReadDesigns(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/App/Drywake/Art.bytes"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string title = PlayerSettings.productName;
            var fullscreen = PlayerSettings.fullScreenMode;
            var platform = UnityEditor.Build.NamedBuildTarget.Standalone;
            string bundle = PlayerSettings.GetApplicationIdentifier(platform);
            try
            {
                PlayerSettings.productName = "Drywake";
                PlayerSettings.SetApplicationIdentifier(platform, "com.koalastudios.drywake.playtest");
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                BuildScene(target, path, walk);
            }
            finally
            {
                PlayerSettings.productName = title;
                PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.SetApplicationIdentifier(platform,bundle);
            }
        }

        static void BuildScene(BuildTarget target, string path, bool walk)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = target,
                locationPathName = Path.GetFullPath(path),
                extraScriptingDefines = walk ? new[] { "DRYWAKE_WALK" } : Array.Empty<string>(),
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Drywake build " + report.summary.result);
            Directory.CreateDirectory("Logs/wld");
            using (var output = File.CreateText("Logs/wld/packed-assets.txt"))
                foreach (var group in report.packedAssets)
                    foreach (var asset in group.contents) output.WriteLine(asset.sourceAssetPath);
            // A scripted import can be valid while the scene references a stale local file ID.
            // Check the actual player before publishing the staged build as playable.
            string packed = File.ReadAllText("Logs/wld/packed-assets.txt");
            foreach (string name in new[] { "Market", "Forge" })
                if (!packed.Contains($"Assets/Game/App/Drywake/{name}.dwmodel"))
                    throw new InvalidOperationException($"Missing {name} in the player. Check Drywake.unity's model reference.");
            GameLog.Info(LogCategories.Editor, $"Drywake {target} OK at {path}");
        }
    }
}
