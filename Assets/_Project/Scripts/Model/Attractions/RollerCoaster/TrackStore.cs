using System;
using System.IO;
using System.Text;

namespace Fairground.Model.Attractions.RollerCoaster
{
    /// <summary>
    /// Serializes local commits. A damaged or newer primary file is never overwritten.
    /// The caller supplies the codec so this assembly does not depend on Unity.
    /// </summary>
    public sealed class TrackStore
    {
        static readonly object Gate = new object();
        readonly string _path;
        readonly Func<TrackData, string> _encode;
        readonly Func<string, TrackData> _decode;
        public string Error { get; private set; }

        public TrackStore(string path, Func<TrackData, string> encode, Func<string, TrackData> decode)
        {
            _path = Path.GetFullPath(path);
            _encode = encode ?? throw new ArgumentNullException(nameof(encode));
            _decode = decode ?? throw new ArgumentNullException(nameof(decode));
        }

        bool TryRead(string path, out TrackData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                data = _decode(File.ReadAllText(path, Encoding.UTF8));
                return new TrackEditor().Load(data);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException ||
                ex is InvalidDataException || ex is InvalidOperationException || ex is OverflowException)
            {
                return false;
            }
        }

        static bool SameSnapshot(TrackData left, TrackData right)
        {
            if (left == null || right == null) return false;
            if (left.version != right.version || left.revision != right.revision ||
                left.designId != right.designId || left.width != right.width ||
                left.depth != right.depth || left.closed != right.closed) return false;
            if (left.ids == null || right.ids == null || left.ids.Length != right.ids.Length) return false;
            if (left.pinned == null || right.pinned == null || left.pinned.Length != right.pinned.Length)
                return false;
            if (left.coordinates == null || right.coordinates == null ||
                left.coordinates.Length != right.coordinates.Length) return false;
            for (int i = 0; i < left.ids.Length; i++)
                if (left.ids[i] != right.ids[i] || left.pinned[i] != right.pinned[i]) return false;
            for (int i = 0; i < left.coordinates.Length; i++)
                if (left.coordinates[i] != right.coordinates[i]) return false;
            return true;
        }

        static void Publish(string temporary, string path)
        {
            if (!File.Exists(path))
            {
                File.Move(temporary, path);
                return;
            }

            try
            {
                File.Replace(temporary, path, path + ".bak");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is PlatformNotSupportedException || ex is NotSupportedException)
            {
                // Android IL2CPP can reject Replace after the first commit; keep a bak and swap by rename.
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
                File.Move(temporary, path);
            }
        }

        public bool Load(TrackEditor editor)
        {
            if (editor == null) throw new ArgumentNullException(nameof(editor));
            lock (Gate)
            {
                Error = null;
                try
                {
                    TrackData chosen = null;
                    bool fromPrimary = false;
                    string recovery = _path + ".recovered";
                    // Prefer the newest readable snapshot so a verified .tmp is not ignored
                    // when File.Replace fails and the previous primary (often Demo) is still readable.
                    foreach (string candidate in new[] { recovery, recovery + ".bak", _path + ".bak",
                        recovery + ".tmp", _path + ".tmp", _path })
                    {
                        if (!TryRead(candidate, out var data)) continue;
                        bool primary = candidate == _path;
                        if (chosen == null || data.revision > chosen.revision ||
                            (data.revision == chosen.revision && primary))
                        {
                            chosen = data;
                            fromPrimary = primary;
                        }
                    }

                    if (chosen != null)
                    {
                        if (!fromPrimary) Error = "Se recuperó una copia del diseño.";
                        return editor.Load(chosen);
                    }

                    Error = File.Exists(_path)
                        ? "Diseño dañado o incompatible. Se conserva el original."
                        : "No hay un diseño guardado.";
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Error = "No se pudo leer el diseño. Vuelve a intentarlo.";
                }
                return false;
            }
        }

        public bool Save(TrackEditor editor)
        {
            if (editor == null) throw new ArgumentNullException(nameof(editor));
            lock (Gate)
            {
                Error = null;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_path));
                    bool protect = File.Exists(_path) && !TryRead(_path, out _);
                    string path = protect ? _path + ".recovered" : _path;
                    if (protect && File.Exists(path) && !TryRead(path, out _))
                    {
                        Error = "La copia de recuperación también es incompatible. Cambios sin guardar.";
                        return false;
                    }

                    string temporary = path + ".tmp";
                    var snapshot = editor.Export();
                    string encoded = _encode(snapshot);
                    using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var bytes = Encoding.UTF8.GetBytes(encoded);
                        stream.Write(bytes, 0, bytes.Length);
                        stream.Flush(true);
                    }
                    if (!TryRead(temporary, out var check) || !SameSnapshot(check, snapshot))
                    {
                        Error = "No se pudo verificar el diseño. Cambios sin guardar.";
                        return false;
                    }
                    Publish(temporary, path);
                    if (protect) Error = "Guardado en una copia. Se conserva el original.";
                    return true;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                    ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException)
                {
                    Error = "Cambios sin guardar. Vuelve a intentarlo.";
                    return false;
                }
            }
        }
    }
}
