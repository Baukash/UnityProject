#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blinkstrike.EditorTools
{
    /// <summary>Creates the MainMenu scene and puts it first in Build Settings.</summary>
    public static class MenuBuilder
    {
        private const string MenuPath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Blinkstrike/Build Main Menu Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.03f, 0.05f, 0.12f);
            cam.AddComponent<AudioListener>();

            new GameObject("MainMenu").AddComponent<MainMenu>();

            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, MenuPath);

            // Build order: MainMenu first, then Level_1..Level_5 that exist, then everything else
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(MenuPath, true) };
            foreach (string lvl in GameProgress.Levels)
            {
                string p = "Assets/Scenes/" + lvl + ".unity";
                if (File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
            }
            foreach (var s in EditorBuildSettings.scenes)
                if (!list.Exists(x => x.path == s.path)) list.Add(s);
            EditorBuildSettings.scenes = list.ToArray();

            Debug.Log("MainMenu scene created and placed first in Build Settings.");
        }
    }
}
#endif