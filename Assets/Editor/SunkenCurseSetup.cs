using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SunkenCurse.EditorTools
{
    /// <summary>
    /// Phase 0.5 setup tooling: builds a minimal test scene through Unity's own editor APIs.
    /// Deliberately does not hand-author .unity YAML.
    /// </summary>
    public static class SunkenCurseSetup
    {
        private const string ScenePath = "Assets/Scenes/TestScene.unity";

        [MenuItem("SunkenCurse/Setup/Create Test Scene")]
        public static void CreateTestScene()
        {
            try
            {
                // Fresh scene with Unity's default camera + directional light.
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

                // Minimal greybox content so the scene is visibly non-empty.
                GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = new Vector3(2f, 1f, 2f);

                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "TestCube";
                cube.transform.position = new Vector3(0f, 1f, 0f);

                Camera cam = Camera.main;
                if (cam != null)
                {
                    cam.transform.position = new Vector3(0f, 3f, -6f);
                    cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
                }

                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                if (!saved)
                {
                    Debug.LogError($"[SunkenCurse] Failed to save scene at {ScenePath}");
                    EditorApplication.Exit(1);
                    return;
                }

                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();

                Debug.Log($"[SunkenCurse] Test scene created and added to build settings: {ScenePath}");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SunkenCurse] CreateTestScene failed: {ex}");
                EditorApplication.Exit(1);
            }
        }
    }
}
