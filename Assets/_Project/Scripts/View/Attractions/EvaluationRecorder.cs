#if FERIA_EVALUACION
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace Fairground.View.Attractions
{
    // One application launch per circuit. The map interval belongs to the preceding return.
    public sealed class EvaluationRecorder : MonoBehaviour
    {
        static EvaluationRecorder current;
        readonly Dictionary<string, int> visits = new Dictionary<string, int>();
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>();
        readonly FrameTiming[] timing = new FrameTiming[1];
        StreamWriter frames, events;
        string session, scene, phase;
        int visit, sequence;
        double previous, nextPoll;
        ulong lastStamp;
        float hz;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (current != null) return;
            current = new GameObject("EvaluationRecorder").AddComponent<EvaluationRecorder>();
            DontDestroyOnLoad(current.gameObject);
            current.Open();
        }

        void Open()
        {
            try
            {
                session = Guid.NewGuid().ToString("N");
                string path = Path.Combine(Application.persistentDataPath, "Evaluacion", session);
                Directory.CreateDirectory(path);
                frames = File.CreateText(Path.Combine(path, "frames.csv"));
                events = File.CreateText(Path.Combine(path, "eventos.csv"));
                frames.WriteLine("sesion,recorrido,escena,visita,fase,hz,intervalo_ms,cpu_ms,gpu_ms,t_s,reservada_unity_mib,orden");
                events.WriteLine("orden,escena,visita,evento,t_s");
                scene = SceneManager.GetActiveScene().name;
                phase = scene == "Fairground" ? "mapa" : "juego";
                Mark("inicio");
                Debug.Log("[Evaluacion] captura lista");
            }
            catch (Exception e) { Fail(e); }
        }

        public static void Begin(string destination)
        {
            if (current == null || !current.enabled) return;
            if (destination == "Fairground") current.phase = "regreso";
            else
            {
                current.scene = destination;
                current.visits.TryGetValue(destination, out int count);
                current.visit = current.visits[destination] = count + 1;
                current.sequence++;
                current.phase = "entrada";
            }
            current.Mark(current.phase);
        }

        public static void Loaded()
        {
            if (current == null || !current.enabled) return;
            current.phase = current.phase == "regreso" ? "mapa" : "juego";
            current.Mark("cargada");
        }

        void Mark(string label)
        {
            try
            {
                events.WriteLine(FormattableString.Invariant($"{sequence},{scene},{visit},{label},{Time.realtimeSinceStartupAsDouble:F6}"));
            }
            catch (Exception e) { Fail(e); }
        }

        void LateUpdate()
        {
            try
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (now >= nextPoll)
                {
                    nextPoll = now + 1;
                    SubsystemManager.GetSubsystems(displays);
                    hz = 0;
                    foreach (var display in displays)
                        if (display.running && display.TryGetDisplayRefreshRate(out hz) && hz > 0) break;
                }
                double cpu = 0, gpu = 0;
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].frameStartTimestamp > lastStamp)
                {
                    lastStamp = timing[0].frameStartTimestamp;
                    cpu = timing[0].cpuFrameTime;
                    gpu = timing[0].gpuFrameTime;
                }
                if (previous > 0 && now > previous)
                {
                    double memory = Profiler.GetTotalReservedMemoryLong() / 1048576d;
                    frames.WriteLine(FormattableString.Invariant($"{session},1,{scene},{visit},{phase},{Number(hz)},{(now-previous)*1000:F6},{Number(cpu)},{Number(gpu)},{now:F6},{Number(memory)},{sequence}"));
                }
                previous = now;
            }
            catch (Exception e) { Fail(e); }
        }

        static string Number(double value) => value > 0 && !double.IsInfinity(value)
            ? value.ToString("0.######", Inv) : "";

        void OnApplicationPause(bool paused)
        {
            if (events == null || !enabled) return;
            previous = 0;
            Mark(paused ? "pausa" : "reanudar");
            try { frames.Flush(); events.Flush(); }
            catch (Exception e) { Fail(e); }
        }

        void Fail(Exception error)
        {
            enabled = false;
            Debug.LogException(error);
        }

        void OnDestroy()
        {
            try { frames?.Dispose(); }
            finally { events?.Dispose(); }
        }
    }
}
#endif
