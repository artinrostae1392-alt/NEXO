using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Nexo.Core;

namespace Nexo.EditorTools
{
    public static class NexoSceneBuilder
    {
        [MenuItem("NEXO/Generate Playable City Scene")]
        public static void Generate()
        {
            const string folder = "Assets/Scenes";
            const string path = folder + "/NexoCity.unity";
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new GameObject("NEXO Game Bootstrap");
            root.AddComponent<NexoGameBootstrap>();
            EditorSceneManager.SaveScene(scene, path);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(path, true)
            };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.productName = "NEXO";
            PlayerSettings.companyName = "NEXO Studio";
            Selection.activeGameObject = root;
            Debug.Log("NEXO city scene created. Press Play to run the offline gameplay prototype.");
        }
    }
}