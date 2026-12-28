using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Fairground.Editor
{
    public static class PilotBuild
    {
        public const string PackageId = "com.ulpgc.feria_tfg.piloto";

        static string OutputPath()
        {
            string path = Environment.GetEnvironmentVariable("FERIA_PILOT_APK");
            if (string.IsNullOrWhiteSpace(path)) return "build/Feria_TFG_Piloto.apk";
            if (!string.Equals(Path.GetExtension(path), ".apk", StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("FERIA_PILOT_APK debe apuntar a un archivo .apk.");
            return Path.GetFullPath(path);
        }

        [MenuItem("Feria/Generar APK piloto Quest 3")]
        public static void Run()
        {
            var target = NamedBuildTarget.Android;
            var id = PlayerSettings.GetApplicationIdentifier(target);
            var stats = PlayerSettings.enableFrameTimingStats;
            var bundle = EditorUserBuildSettings.buildAppBundle;
            var name = PlayerSettings.productName;
            var version = PlayerSettings.bundleVersion;
            var code = PlayerSettings.Android.bundleVersionCode;
            try
            {
                PlayerSettings.SetApplicationIdentifier(target, PackageId);
                PlayerSettings.productName = "Feria TFG Piloto";
                PlayerSettings.bundleVersion = "1.1-v2";
                PlayerSettings.Android.bundleVersionCode = Math.Max(2, code);
                PlayerSettings.enableFrameTimingStats = true;
                EditorUserBuildSettings.buildAppBundle = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = OutputPath(),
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
                PlayerSettings.bundleVersion = version;
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.enableFrameTimingStats = stats;
                EditorUserBuildSettings.buildAppBundle = bundle;
            }
        }
    }
}
