using System;
using UnityEngine.XR.ARFoundation;

namespace Fairground.View
{
    /// <summary>
    /// Status sentences for the plane menu. The same stamp keeps the previous sentence.
    /// </summary>
    public sealed class PlaneStatusText
    {
        public const string QuitLine = "\nY cierra el juego.";

        const string DeniedText =
            "Falta el permiso de datos espaciales.\nPulsa B o menú izquierdo para pedirlo otra vez.\nSi no sale el aviso, revisa Ajustes > Aplicaciones." + QuitLine;
        const string WaitingText =
            "Permiso de escena.\nSi sale el aviso, acéptalo." + QuitLine;
        const string LockedText =
            "Apunta a Entrar y pulsa el gatillo.\nX o la estantería abren el taller. B suelta el plano." + QuitLine;
        const string ChoosingLine = "\nPulsa el stick de la mano del puntero. Apunta al plano y pulsa el gatillo.";

        enum StatusKind
        {
            None,
            Denied,
            WaitingPermission,
            Scanning,
            Locked,
            Choosing,
        }

        StatusKind _kind;
        int _primary;
        int _secondary;
        int _tertiary;
        int _sample;
        string _text = string.Empty;

        public string Current(
            bool permissionDenied,
            bool permissionSettled,
            bool subsystemRunning,
            int candidateCount,
            bool locked,
            int trackedCount,
            int planeStamp,
            ARPlaneManager manager,
            Func<int, string> scanningReport)
        {
            if (permissionDenied)
                return Remember(StatusKind.Denied, 0, 0, 0, 0, DeniedText);

            if (!permissionSettled && !subsystemRunning)
                return Remember(StatusKind.WaitingPermission, 0, 0, 0, 0, WaitingText);

            if (candidateCount == 0)
            {
                var session = (int)ARSession.state;
                var subsystem = SubsystemStamp(manager);
                if (Same(StatusKind.Scanning, trackedCount, session, subsystem, planeStamp))
                    return _text;

                var report = scanningReport != null ? scanningReport(trackedCount) : string.Empty;
                return Store(StatusKind.Scanning, trackedCount, session, subsystem, planeStamp, report + QuitLine);
            }

            if (locked)
                return Remember(StatusKind.Locked, 0, 0, 0, 0, LockedText);

            if (Same(StatusKind.Choosing, candidateCount, 0, 0, 0))
                return _text;

            string count = candidateCount == 1 ? "1 plano disponible." : candidateCount + " planos disponibles.";
            return Store(StatusKind.Choosing, candidateCount, 0, 0, 0, count + ChoosingLine + QuitLine);
        }

        string Remember(StatusKind kind, int primary, int secondary, int tertiary, int sample, string text)
        {
            if (Same(kind, primary, secondary, tertiary, sample))
                return _text;

            return Store(kind, primary, secondary, tertiary, sample, text);
        }

        bool Same(StatusKind kind, int primary, int secondary, int tertiary, int sample)
        {
            return _kind == kind
                && _primary == primary
                && _secondary == secondary
                && _tertiary == tertiary
                && _sample == sample;
        }

        string Store(StatusKind kind, int primary, int secondary, int tertiary, int sample, string text)
        {
            _kind = kind;
            _primary = primary;
            _secondary = secondary;
            _tertiary = tertiary;
            _sample = sample;
            _text = text;
            return text;
        }

        static int SubsystemStamp(ARPlaneManager manager)
        {
            if (manager == null)
                return 0;

            var subsystem = manager.subsystem;
            if (subsystem == null)
                return 1;

            return subsystem.running ? 3 : 2;
        }
    }
}
