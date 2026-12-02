using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Nexo.EditorTools
{
    public static class NexoAndroidBuild
    {
        public static void BuildAndroid()
        {
            // Generate the playable scene before building.
            NexoSceneBuilder.Generate();

            const string outputDirectory = "Build";
            const string outputPath = outputDirectory + "/NEXO.apk";
            Directory.CreateDirectory(outputDirectory);

            PlayerSettings.productName = "NEXO";
            PlayerSettings.companyName = "NEXO Studio";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.Android,
                ScriptingImplementation.IL2CPP
            );

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/NexoCity.unity" },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception(
                    "NEXO Android build failed: " + report.summary.result +
                    " (" + report.summary.totalErrors + " errors)"
                );
            }

            Debug.Log("NEXO APK created: " + Path.GetFullPath(outputPath));
        }
    }
}
