using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Fairground.Editor
{
    public static class PilotBuild
    {
        [MenuItem("Feria/Generar APK piloto Quest 3")]
        public static void Run()
        {
            var target = NamedBuildTarget.Android;
            var id = PlayerSettings.GetApplicationIdentifier(target);
            var stats = PlayerSettings.enableFrameTimingStats;
            var bundle = EditorUserBuildSettings.buildAppBundle;
            var name = PlayerSettings.productName;
            try
            {
                PlayerSettings.SetApplicationIdentifier(target, "com.ulpgc.feria_tfg.piloto");
                PlayerSettings.productName = "Feria TFG Piloto";
                PlayerSettings.enableFrameTimingStats = true;
                EditorUserBuildSettings.buildAppBundle = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = "build/Feria_TFG_Piloto.apk",
                    target = BuildTarget.Android,
                    extraScriptingDefines = new[] { "FERIA_EVALUACION" },
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new Exception("Pilot build failed: " + report.summary.result);
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(target, id);
                PlayerSettings.productName = name;
                PlayerSettings.enableFrameTimingStats = stats;
                EditorUserBuildSettings.buildAppBundle = bundle;
            }
        }
    }
}
