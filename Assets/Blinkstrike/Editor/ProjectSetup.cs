using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blinkstrike.Editor
{
    public static class ProjectSetup
    {
        [MenuItem("Blinkstrike/Create game scene")]
        public static void CreateScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = new GameObject("Blinkstrike").AddComponent<GameController>();
            controller.SurfaceShader = Shader.Find("Universal Render Pipeline/Lit");
            controller.TrailShader = Shader.Find("Sprites/Default");
            const string path = "Assets/Scenes/Blinkstrike.unity";
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("BLINKSTRIKE_SETUP_OK");
        }
        [MenuItem("Blinkstrike/Build Windows game")]
        public static void Build()
        {
            CreateScene();
            var result = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, "Builds/Windows/Blinkstrike.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (result.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("Build failed: " + result.summary.result);
            Debug.Log("BLINKSTRIKE_BUILD_OK");
        }
    }
}
