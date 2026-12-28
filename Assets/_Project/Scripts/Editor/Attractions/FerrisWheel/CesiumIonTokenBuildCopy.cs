using System.IO;
using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fairground.Editor.Attractions.FerrisWheel
{
    /// <summary>
    /// Copies the gitignored ion token into a Resources TextAsset so a Quest build can read it.
    /// The copy stays gitignored.
    /// </summary>
    public sealed class CesiumIonTokenBuildCopy : IPreprocessBuildWithReport
    {
        public const string SourceAssetPath = "Assets/_Project/Settings/cesium-ion-token.txt";
        const string PilotToken = "Assets/_Project/Settings/cesium-ion-token.pilot.txt";
        const string ReleaseToken = "Assets/_Project/Settings/cesium-ion-token.release.txt";
        public const string ResourcesAssetPath = "Assets/_Project/Settings/Resources/cesium-ion-token.txt";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            bool android = report.summary.platform == BuildTarget.Android;
            bool pilot = android && PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == PilotBuild.PackageId;
            bool development = (report.summary.options & BuildOptions.Development) != 0;
            bool strict = android && ((!pilot && !development) ||
                Environment.GetEnvironmentVariable("FERIA_REQUIRE_RELEASE") == "1");
            if (strict && (pilot || (report.summary.options & BuildOptions.Development) != 0 ||
                Array.IndexOf(PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';'), "FERIA_EVALUACION") >= 0 ||
                !PlayerSettings.Android.useCustomKeystore || string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName) ||
                string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName)))
                throw new BuildFailedException("La entrega requiere una compilación sin piloto ni desarrollo y firma personalizada.");

            if (android && !pilot && !PlayerSettings.Android.useCustomKeystore)
                Debug.LogWarning("[Feria] Firma de depuración. No distribuir este APK.");

            string source = android ? (strict ? ReleaseToken : PilotToken) : SourceAssetPath;
            if (!File.Exists(source) && !strict && android)
            {
                Debug.LogWarning("[Feria] Se utilizará el token de Cesium compartido. Verifica que solo permita lectura del activo 2275207.");
                source = SourceAssetPath;
            }
            Copy(source);
        }

        static void Copy(string assetPath)
        {
            string source = Path.GetFullPath(assetPath);
            if (!File.Exists(source) || new FileInfo(source).Length == 0)
                throw new BuildFailedException("Falta el token público de Cesium ion en " + assetPath);

            string destination = Path.GetFullPath(ResourcesAssetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            File.Copy(source, destination, true);
            AssetDatabase.ImportAsset(ResourcesAssetPath);
        }
    }
}
