#if FERIA_EVALUACION
using System;
using System.Collections.Concurrent;
using System.Threading;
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
        StreamWriter events;
        string framePath;
        int dropped;
        // Only values and immutable strings cross the thread boundary. The worker
        // owns the frame stream until StopWriter joins it on pause or shutdown.
        readonly struct Sample
        {
            public readonly string Scene, Phase;
            public readonly int Visit, Sequence;
            public readonly double Hz, Interval, Cpu, Gpu, Time, Memory;
            public Sample(EvaluationRecorder source, double now, double cpu, double gpu, double memory)
            {
                Scene = source.scene;
                Phase = source.phase;
                Visit = source.visit;
                Sequence = source.sequence;
                Hz = source.hz;
                Interval = (now - source.previous) * 1000;
                Cpu = cpu;
                Gpu = gpu;
                Time = now;
                Memory = memory;
            }
        }

        BlockingCollection<Sample> samples;
        Thread writer;
        volatile Exception writerError;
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
                if (!EvaluationRetention.TryCreateSession(path))
                {
                    enabled = false;
                    return;
                }
                File.WriteAllText(Path.Combine(path, "version.txt"), Application.version);
                framePath = Path.Combine(path, "frames.csv");
                events = File.CreateText(Path.Combine(path, "eventos.csv"));
                events.WriteLine("orden,escena,visita,evento,t_s");
                scene = SceneManager.GetActiveScene().name;
                phase = scene == "Fairground" ? "mapa" : "juego";
                Mark("inicio");
                if (!enabled) return;
                StartWriter();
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
                    if (writerError != null) throw writerError;
                    if (samples != null && !samples.TryAdd(new Sample(this, now, cpu, gpu, memory)))
                        ++dropped;
                }
                previous = now;
            }
            catch (Exception e) { Fail(e); }
        }

        static string Number(double value) => value > 0 && !double.IsInfinity(value)
            ? value.ToString("0.######", Inv) : "";

        void StartWriter()
        {
            if (writer != null) return;
            samples = new BlockingCollection<Sample>(2048);
            var queue = samples;
            var thread = new Thread(() => WriteFrames(queue)) { IsBackground = true, Name = "Evaluation CSV" };
            thread.Start();
            writer = thread;
        }

        void WriteFrames(BlockingCollection<Sample> queue)
        {
            try
            {
                using var frames = File.AppendText(framePath);
                if (frames.BaseStream.Length == 0)
                    frames.WriteLine("sesion,recorrido,escena,visita,fase,hz,intervalo_ms,cpu_ms,gpu_ms,t_s,reservada_unity_mib,orden");
                foreach (var s in queue.GetConsumingEnumerable())
                {
                    if (frames.BaseStream.Position >= 64L * 1024 * 1024)
                        throw new IOException("Límite de captura por sesión alcanzado (64 MiB).");
                    frames.WriteLine(FormattableString.Invariant($"{session},1,{s.Scene},{s.Visit},{s.Phase},{Number(s.Hz)},{s.Interval:F6},{Number(s.Cpu)},{Number(s.Gpu)},{s.Time:F6},{Number(s.Memory)},{s.Sequence}"));
                }
            }
            catch (Exception e) { writerError = e; }
        }

        void StopWriter()
        {
            if (samples == null) return;
            var queue = samples;
            samples = null;
            queue.CompleteAdding();
            bool finished = writer == null || writer.Join(200);
            writer = null;
            if (finished) queue.Dispose();
            else
            {
                // The worker still owns its stream and will drain the queue on its own.
                enabled = false;
                Debug.LogWarning("[Evaluacion] Escritura lenta. Captura interrumpida.");
            }
            if (dropped > 0)
            {
                Debug.LogWarning($"[Evaluacion] Muestras descartadas: {dropped}");
                events?.WriteLine(FormattableString.Invariant($"{sequence},{scene},{visit},descartadas_{dropped},{Time.realtimeSinceStartupAsDouble:F6}"));
                dropped = 0;
            }
            if (writerError != null && enabled) Fail(writerError);
        }

        void OnApplicationPause(bool paused)
        {
            if (events == null || !enabled) return;
            previous = 0;
            Mark(paused ? "pausa" : "reanudar");
            if (!enabled) return;
            try
            {
                if (paused)
                {
                    StopWriter();
                    events.Flush();
                }
                else StartWriter();
            }
            catch (Exception e) { Fail(e); }
        }

        void Fail(Exception error)
        {
            enabled = false;
            StopWriter();
            Debug.LogException(error);
        }

        void OnDestroy()
        {
            StopWriter();
            events?.Dispose();
        }
    }
}
#endif
