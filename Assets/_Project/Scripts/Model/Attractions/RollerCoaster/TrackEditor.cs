using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fairground.Model.Attractions.RollerCoaster
{
    [Serializable]
    public sealed class TrackData
    {
        public int version, revision;
        public string designId;
        public float width, depth;
        public bool closed;
        public int[] ids;
        public bool[] pinned;
        public float[] coordinates;
    }

    public sealed class TrackEditor
    {
        public static readonly Vector3 Exit = new Vector3(-30, 3, 6);
        public static readonly Vector3 Entry = new Vector3(-30, 3, -6);
        public const int MaxPoints = 128;

        // Both connectors stay in the snapshot, including the inactive arrival on an open track.
        sealed class Design
        {
            public readonly TrackPoint[] Knots;
            public readonly bool Closed;
            public readonly IReadOnlyList<TrackPoint> Points;

            public Design(TrackPoint[] knots, bool closed)
            {
                Knots = knots;
                Closed = closed;
                Points = Array.AsReadOnly(knots[1..^1]);
            }

            public List<TrackPoint> Copy() => new List<TrackPoint>(Knots);
        }

        static Design Empty() => new Design(new[] { new TrackPoint(0, Exit), new TrackPoint(-1, Entry) }, false);

        readonly List<Design> _history = new List<Design> { Empty() };
        int _cursor, _nextId = 1;
        string _designId = Guid.NewGuid().ToString("N");
        TrackGeometry _geometry;
        TrackGeometry _drag;
        int _dragIndex;

        Design Current => _history[_cursor];
        public int Revision { get; private set; }
        public string Error { get; private set; }
        public IReadOnlyList<TrackPoint> Points => Current.Points;
        public bool Closed => Current.Closed;
        public bool CanUndo => _cursor > 0;
        public bool CanRedo => _cursor + 1 < _history.Count;
        public int SegmentCount => Points.Count + (Closed ? 1 : 0);
        public TrackCurve Curve(int segment)
        {
            if ((uint)segment >= SegmentCount) throw new ArgumentOutOfRangeException(nameof(segment));
            return new TrackCurve(Current.Knots[segment], Current.Knots[segment + 1]);
        }

        public TrackGeometry Build() => _geometry ??= new TrackGeometry(Current.Knots, Closed, Revision, false);

        TrackGeometry Preview(Design design) => design == null ? null :
            new TrackGeometry(design.Knots, design.Closed, Revision, true);

        public TrackGeometry PreviewAdd(Vector3 p) => Preview(Appended(p));
        public TrackGeometry PreviewMove(int index, Vector3 p) => Preview(Moved(index, p));
        public TrackGeometry PreviewRemove(int index) => Preview(Removed(index));
        public TrackGeometry PreviewClose() => Preview(WithClosure(true));

        // For immediate rendering only. The next drag reuses these buffers.
        // The snapshot APIs above remain independent for callers retaining results.
        public TrackGeometry PreviewDrag(int index, Vector3 position)
        {
            var design = index < 0 ? Appended(position) : Moved(index, position);
            if (design == null) return null;
            if (_drag == null || _drag.Revision != Revision || _dragIndex != index)
            {
                _dragIndex = index;
                // A knot changes both adjacent handles and the segment leading into them.
                int firstAffected = Math.Max(0, (index < 0 ? Points.Count : index) - 1);
                _drag = new TrackGeometry(design.Knots, design.Closed, Revision, true, firstAffected);
            }
            else _drag.RefreshDrag(design.Knots);
            return _drag;
        }

        public bool Add(Vector3 p) => Commit(Appended(p), true);
        public bool Move(int index, Vector3 p)
        {
            if ((uint)index < Points.Count && Points[index].Position == p)
            {
                Error = null;
                return false;
            }
            return Commit(Moved(index, p));
        }
        public bool Remove(int index) => Commit(Removed(index));
        public bool Close() => Commit(WithClosure(true));
        public bool Reopen() => Commit(WithClosure(false));
        public bool Clear() => Points.Count != 0 && Commit(Empty());
        public bool Undo() => CanUndo && Select(_cursor - 1);
        public bool Redo() => CanRedo && Select(_cursor + 1);

        bool Select(int cursor)
        {
            _cursor = cursor;
            _geometry = null;
            Error = null;
            Revision++;
            return true;
        }

        bool Commit(Design design, bool createsPoint = false)
        {
            if (design == null) return false;
            if (createsPoint) _nextId++;
            if (CanRedo) _history.RemoveRange(_cursor + 1, _history.Count - _cursor - 1);
            _history.Add(design);
            if (_history.Count > 101) _history.RemoveAt(0);
            return Select(_history.Count - 1);
        }

        Design Fail(string message)
        {
            Error = message;
            return null;
        }

        static void Unpin(List<TrackPoint> knots, int i)
        {
            var knot = knots[i];
            knots[i] = new TrackPoint(knot.Id, knot.Position);
        }

        Design Appended(Vector3 p)
        {
            if (Closed) return Fail("Reabre el circuito antes de continuar.");
            var knots = Current.Copy();
            Unpin(knots, knots.Count - 2);
            knots.Insert(knots.Count - 1, new TrackPoint(_nextId, p));
            return Prepare(knots, false);
        }

        Design Moved(int index, Vector3 p)
        {
            if ((uint)index >= Points.Count) return Fail("Selecciona un punto editable.");
            if (Points[index].Position == p)
            {
                Error = null;
                return Current;
            }
            var knots = Current.Copy();
            knots[index + 1] = new TrackPoint(Points[index].Id, p);
            Unpin(knots, index);
            Unpin(knots, index + 2);
            return Prepare(knots, Closed);
        }

        Design Removed(int index)
        {
            if ((uint)index >= Points.Count) return Fail("Selecciona un punto editable.");
            var knots = Current.Copy();
            knots.RemoveAt(index + 1);
            Unpin(knots, index);
            Unpin(knots, index + 1);
            return Prepare(knots, Closed);
        }

        Design WithClosure(bool closed)
        {
            if (closed == Closed) return Fail("El circuito ya está en ese estado.");
            var knots = Current.Copy();
            Unpin(knots, knots.Count - 2);
            Unpin(knots, knots.Count - 1);
            return Prepare(knots, closed);
        }

        public bool Insert(int segment, float t)
        {
            if ((uint)segment >= SegmentCount || !(t > 0 && t < 1))
            {
                Error = "Selecciona un tramo editable.";
                return false;
            }
            Curve(segment).Split(t, out var a, out var b);
            var knots = Current.Copy();
            var start = knots[segment];
            var end = knots[segment + 1];
            knots[segment] = start.Pin(start.Incoming, a.B - a.A);
            knots[segment + 1] = end.Pin(b.C - b.D, end.Outgoing);
            knots.Insert(segment + 1, new TrackPoint(_nextId, a.D, a.C - a.D, b.B - b.A, true));
            return Commit(Prepare(knots, Closed), true);
        }

        Design Prepare(List<TrackPoint> knots, bool closed)
        {
            Error = null;
            if (closed && knots.Count < 4) return Fail("Añade al menos dos puntos para cerrar.");
            if (knots.Count > MaxPoints + 2) return Fail("Se alcanzó el límite de puntos.");
            int last = knots.Count - (closed ? 1 : 2);
            for (int i = 0; i <= last; i++)
            {
                var point = knots[i];
                var p = point.Position;
                if (!(Math.Abs(p.X) <= 46 && Math.Abs(p.Z) <= 32 && p.Y >= 0 && p.Y <= 40))
                    return Fail("Mantén el punto sobre la base y entre 0 y 40 m de altura.");
                var before = i == 0 ? Vector3.Zero : p - knots[i - 1].Position;
                var after = i == last ? Vector3.Zero : knots[i + 1].Position - p;
                if (i > 0 && before.Length() < 2) return Fail("Separa los puntos al menos 2 m.");
                if (point.Explicit) continue;
                var axis = i == 0 || (closed && i == last) ? Vector3.UnitZ : before + after;
                if (axis.LengthSquared() < 1e-8f) axis = before;
                axis = Vector3.Normalize(axis);
                knots[i] = new TrackPoint(point.Id, p, -axis * (before.Length() / 3),
                    axis * (after.Length() / 3));
            }
            return new Design(knots.ToArray(), closed);
        }

        public bool Demo()
        {
            var knots = Empty().Copy();
            var path = new[]
            {
                new Vector3(-25, 4, 18), new Vector3(-13, 6, 23), new Vector3(12, 9, 23),
                new Vector3(25, 8, 17), new Vector3(30, 6, 0), new Vector3(25, 4, -17),
                new Vector3(12, 3, -23), new Vector3(-13, 3, -23), new Vector3(-25, 3, -18)
            };
            foreach (var p in path) knots.Insert(knots.Count - 1, new TrackPoint(_nextId++, p));
            return Commit(Prepare(knots, true));
        }

        // Flat float triples avoid depending on a serializer's support for System.Numerics.
        public TrackData Export()
        {
            var knots = Current.Knots;
            var data = new TrackData
            {
                version = 1, designId = _designId, revision = Revision, width = 92, depth = 64,
                closed = Closed, ids = new int[knots.Length], pinned = new bool[knots.Length],
                coordinates = new float[9 * knots.Length]
            };
            int n = 0;
            void Write(Vector3 v)
            {
                data.coordinates[n++] = v.X;
                data.coordinates[n++] = v.Y;
                data.coordinates[n++] = v.Z;
            }
            for (int i = 0; i < knots.Length; i++)
            {
                data.ids[i] = knots[i].Id;
                data.pinned[i] = knots[i].Explicit;
                Write(knots[i].Position);
                Write(knots[i].Incoming);
                Write(knots[i].Outgoing);
            }
            return data;
        }

        public bool Load(TrackData data)
        {
            Error = "Diseño incompatible o dañado.";
            int count = data?.ids?.Length ?? 0;
            if (count < 2 || count > MaxPoints + 2 || data.version != 1 || data.width != 92 ||
                data.depth != 64 || !Guid.TryParseExact(data.designId, "N", out _) ||
                data.revision < 0 || data.revision > int.MaxValue / 2 || data.pinned?.Length != count ||
                data.coordinates?.Length != 9 * count || data.ids[0] != 0 || data.ids[count - 1] != -1)
                return false;

            var knots = new List<TrackPoint>(count);
            var ids = new HashSet<int>();
            var xyz = data.coordinates;
            int n = 0, next = 1;
            Vector3 Read() => new Vector3(xyz[n++], xyz[n++], xyz[n++]);
            for (int i = 0; i < count; i++)
            {
                int id = data.ids[i];
                if (!ids.Add(id) || (i > 0 && i < count - 1 && id <= 0) || id > int.MaxValue / 2)
                    return false;
                var knot = new TrackPoint(id, Read(), Read(), Read(), data.pinned[i]);
                if (!(knot.Incoming.Length() <= 64 && knot.Outgoing.Length() <= 64)) return false;
                knots.Add(knot);
                next = Math.Max(next, id + 1);
            }
            if (knots[0].Position != Exit || knots[count - 1].Position != Entry) return false;
            // Explicit connector handles can only be shortened by a subdivision.
            if (knots[0].Explicit && !(knots[0].Outgoing.Z > 0 &&
                Math.Abs(knots[0].Outgoing.X) < .0001f && Math.Abs(knots[0].Outgoing.Y) < .0001f)) return false;
            var arrival = knots[count - 1];
            if (arrival.Explicit && !(arrival.Incoming.Z < 0 &&
                Math.Abs(arrival.Incoming.X) < .0001f && Math.Abs(arrival.Incoming.Y) < .0001f)) return false;
            var design = Prepare(knots, data.closed);
            if (design == null) return false;
            _history.Clear();
            _history.Add(design);
            _designId = data.designId;
            _nextId = next;
            Revision = Math.Max(Revision, data.revision);
            return Select(0);
        }
    }
}
