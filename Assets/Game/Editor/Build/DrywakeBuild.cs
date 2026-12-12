using System;
using System.IO;
using Game.App.Drywake;
using Game.Core;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Editor.Build
{
    /// <summary>SPEC-94. Only the disposable experiment scene goes into this player. Ship build settings stay intact.</summary>
    public static class DrywakeBuild
    {
        const string Bake = "Assets/DrywakeBake/";
        const string Scene = Bake + "Drywake.unity";
        const string Source = "Assets/Game/App/Drywake/";

        static T Asset<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing " + path);

        static Material Surface(string name)
        {
            var material = new Material(Asset<Shader>(Source+name+".shader"));
            AssetDatabase.CreateAsset(material,Bake+name+".mat");
            return material;
        }

        public static void BuildMac()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var obj = new GameObject("Drywake");
            var ui = obj.AddComponent<UIDocument>();
            ui.panelSettings = Asset<PanelSettings>("Assets/Game/UI/Theme/GamePanelSettings.asset");
            ui.visualTreeAsset = Asset<VisualTreeAsset>(Source+"PilotHud.uxml");
            var player = obj.AddComponent<DrywakePlayer>();
            player.Art = Asset<TextAsset>(Bake+"Art.bytes");
            player.Ochre = Surface("Ochre");
            player.Sky = Surface("Sky");
            player.Dust = Surface("Spindrift");
            if (!EditorSceneManager.SaveScene(scene,Scene)) throw new IOException("Cannot write scene.");
            // A Resources prefab pulls the entire ship catalogue (including unused audio) into every build.
            // Park only that prefab by GUID for this batch, then restore its original path even on failure.
            const string ShipRoot = "Assets/Game/App/Resources/GameRoot.prefab";
            const string Parked = Bake + "GameRoot.prefab";
            string title = PlayerSettings.productName;
            var fullscreen = PlayerSettings.fullScreenMode;
            var platform = UnityEditor.Build.NamedBuildTarget.Standalone;
            string bundle = PlayerSettings.GetApplicationIdentifier(platform);
            if (AssetDatabase.AssetPathToGUID(ShipRoot) != "") Move(ShipRoot,Parked);
            else if (AssetDatabase.AssetPathToGUID(Parked) == "") throw new IOException("GameRoot prefab missing.");
            try
            {
                PlayerSettings.productName = "Drywake";
                PlayerSettings.SetApplicationIdentifier(platform, "com.koalastudios.drywake.playtest");
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                BuildScene();
            }
            finally
            {
                Move(Parked,ShipRoot);
                PlayerSettings.productName = title;
                PlayerSettings.fullScreenMode = fullscreen;
                PlayerSettings.SetApplicationIdentifier(platform,bundle);
            }
        }

        static void Move(string from, string to)
        {
            string error = AssetDatabase.MoveAsset(from,to);
            if (!string.IsNullOrEmpty(error)) throw new IOException(error);
        }

        static void BuildScene()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = BuildTarget.StandaloneOSX,
                locationPathName = Path.GetFullPath("Builds/Unity/Stage/Drywake.app"),
                extraScriptingDefines = new[] { "DRYWAKE_PLAYER" },
                options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Drywake build " + report.summary.result);
            GameLog.Info(LogCategories.Editor,"Drywake Mac OK");
        }
    }
}
