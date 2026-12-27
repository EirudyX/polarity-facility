using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PolarityFacility
{
    public static class MutualSwitchBuilder
    {
        private const string ScenePath = "Assets/Scenes/MutualSwitch.unity";
        private const string MenuPath = "Assets/Scenes/LevelMenu.unity";

        [MenuItem("Tools/Polarity Facility/Rebuild Mutual Switch Scene")]
        public static void RebuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var controller = new GameObject("Mutual Switch", typeof(MutualSwitchRun));
            var settings = new SerializedObject(controller.GetComponent<MutualSwitchRun>());
            settings.FindProperty("surfaceShader").objectReferenceValue = Shader.Find("Standard");
            if (settings.FindProperty("surfaceShader").objectReferenceValue == null)
                throw new InvalidOperationException("Mutual Switch requires the built-in Standard shader.");
            AssignShader(settings, "berthPlateShader", "FacilityPlate");
            AssignShader(settings, "berthSteelShader", "FacilitySteel");
            AssignShader(settings, "berthFinishShader", "CollapseClean");
            AssignShader(settings, "berthCoreShader", "FacilityCore");
            AssignShader(settings, "berthSignalShader", "FacilitySignal");
            settings.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save " + ScenePath);
            var registered = EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath);
            EditorBuildSettings.scenes = registered.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        }

        private static void AssignShader(SerializedObject settings, string property, string asset)
        {
            string path = $"Assets/Art/{asset}.shader";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null)
                throw new InvalidOperationException("Mutual Switch 3-1 requires " + path);
            settings.FindProperty(property).objectReferenceValue = shader;
        }

        [MenuItem("Tools/Polarity Facility/Verify Mutual Switch")]
        public static void Verify() => MutualSwitchRun.VerifyMutualSwitch();

        [MenuItem("Tools/Polarity Facility/Build Mutual Switch for Windows")]
        public static void BuildStandalone()
        {
            Verify();
            RebuildScene();
            DetachPodBuilder.BuildPlayer(new[] { MenuPath, ScenePath }, "Windows-MutualSwitch");
        }

        [MenuItem("Tools/Polarity Facility/Build Three-Level Campaign for Windows")]
        public static void BuildCampaign()
        {
            Verify();
            CollapseRun.VerifyCollapse();
            DetachPodRun.VerifyDetachPod();
            FacilityLab.Verify();
            RebuildScene();
            // Include the registered mechanics demos so the menu's D shortcut still works.
            string[] scenes = EditorBuildSettings.scenes.Where(entry => entry.enabled)
                .Select(entry => entry.path).ToArray();
            if (scenes.Length < 4 || scenes[0] != MenuPath || !scenes.Contains(ScenePath) ||
                !scenes.Contains("Assets/Scenes/CollapseRun.unity") || !scenes.Contains(DetachPodBuilder.ScenePath))
                throw new InvalidOperationException("Expected the menu first and all three campaign scenes enabled.");
            DetachPodBuilder.BuildPlayer(scenes, "Windows-Campaign");
        }
    }
}
