using System.IO;
using UnityEngine;

namespace Fairground.View.Attractions
{
    // Admission limits only. Never remove the researcher's recordings.
    internal static class EvaluationRetention
    {
        internal const int MaxSessions = 100;
        internal const long MaxBytes = 1024L * 1024 * 1024;

        internal static bool TryCreateSession(string path)
        {
            if (!HasCapacity(new DirectoryInfo(path).Parent, MaxSessions, MaxBytes))
            {
                Debug.LogWarning("[Evaluacion] Captura desactivada. Exporta y retira sesiones del visor antes de continuar.");
                return false;
            }
            Directory.CreateDirectory(path);
            return true;
        }

        internal static bool HasCapacity(DirectoryInfo root, int sessions, long bytes)
        {
            if (!Directory.Exists(root.FullName)) return true;
            foreach (var folder in root.EnumerateDirectories())
            {
                if (--sessions <= 0 || (folder.Attributes & FileAttributes.ReparsePoint) != 0)
                    return false;
                foreach (var file in folder.EnumerateFiles("*.csv"))
                {
                    if ((file.Attributes & FileAttributes.ReparsePoint) != 0) return false;
                    bytes -= file.Length;
                    if (bytes <= 0) return false;
                }
            }
            return true;
        }
    }
}
