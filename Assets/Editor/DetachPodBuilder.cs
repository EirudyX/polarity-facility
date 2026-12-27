using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PolarityFacility
{
    // 小关二《脱轨舱》灰盒的编辑器入口：重建场景、构建 Windows 试玩包、无头验证。
    public static class DetachPodBuilder
    {
        internal const string ScenePath = "Assets/Scenes/DetachPod.unity";

        [MenuItem("Tools/Polarity Facility/Rebuild Detach Pod Scene")]
        public static void RebuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Detach Pod prototype", typeof(DetachPodRun));
            var serialized = new SerializedObject(root.GetComponent<DetachPodRun>());
            AssignShader(serialized, "surfaceShader", "Assets/Art/CollapseClean.shader");
            AssignShader(serialized, "steelShader", "Assets/Art/FacilitySteel.shader");
            AssignShader(serialized, "plateShader", "Assets/Art/FacilityPlate.shader");
            AssignShader(serialized, "coreShader", "Assets/Art/FacilityCore.shader");
            AssignShader(serialized, "signalShader", "Assets/Art/FacilitySignal.shader");
            AssignShader(serialized, "glowShader", "Assets/Art/MagneticGlow.shader");
            AssignShader(serialized, "shaftLightShader", "Assets/Art/CollapseShaftLight.shader");
            AssignShader(serialized, "backdropShader", "Assets/Art/CollapseBackdrop.shader");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes;
            if (!Array.Exists(scenes, entry => entry.path == ScenePath))
            {
                Array.Resize(ref scenes, scenes.Length + 1);
                scenes[scenes.Length - 1] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = scenes;
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Tools/Polarity Facility/Build Detach Pod for Windows")]
        public static void BuildWindows()
        {
            DetachPodRun.VerifyDetachPod();
            RebuildScene();
            FacilityLab.Verify();
            BuildPlayer(new[] { "Assets/Scenes/LevelMenu.unity", ScenePath }, "Windows-DetachPod");
        }

        private static void AssignShader(SerializedObject serialized, string property, string assetPath)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(assetPath);
            if (shader == null) throw new InvalidOperationException("Shader not found: " + assetPath);
            serialized.FindProperty(property).objectReferenceValue = shader;
        }

        internal static void BuildPlayer(string[] scenes, string folder)
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build", folder));
            Directory.CreateDirectory(dir);
            BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine(dir, "PolarityFacility.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed for {folder}: {report.summary.result}");
        }

        // 命令行：Unity -batchmode -quit -projectPath <工程> -executeMethod PolarityFacility.DetachPodBuilder.VerifyOnly
        public static void VerifyOnly()
        {
            try
            {
                DetachPodRun.VerifyDetachPod();
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogError(error);
                EditorApplication.Exit(1);
            }
        }

        public static void RebuildSceneOnly()
        {
            try
            {
                RebuildScene();
                EditorApplication.Exit(0);
            }
            catch (Exception error)
            {
                Debug.LogError(error);
                EditorApplication.Exit(1);
            }
        }
    }
}
