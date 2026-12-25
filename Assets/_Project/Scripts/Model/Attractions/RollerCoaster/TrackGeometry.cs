using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fairground.Model.Attractions.RollerCoaster
{
    public readonly struct TrackIssue
    {
        public readonly string Code, Message;
        public readonly bool Warning;
        public readonly Vector3 Position;
        public readonly int Segment, Revision;
        public readonly float Observed, Limit;

        internal TrackIssue(string code, string message, TrackSample sample, int revision,
            float observed, float limit, bool warning)
        {
            Code = code;
            Message = message;
            Warning = warning;
            Position = sample.Position;
            Segment = sample.Segment;
            Revision = revision;
            Observed = observed;
            Limit = limit;
        }
    }

    public readonly struct TrackSample
    {
        public readonly Vector3 Position, Tangent, Right, Up;
        public readonly int Segment;
        public readonly float T, Distance, Slope, Curvature;
        public float Radius => Curvature > 0 ? 1 / Curvature : float.PositiveInfinity;

        internal TrackSample(Vector3 position, Vector3 tangent, Vector3 right, int segment,
            float t, float distance, float curvature)
        {
            Position = position;
            Tangent = tangent;
            Right = right;
            Up = Vector3.Cross(tangent, right);
            Segment = segment;
            T = t;
            Distance = distance;
            Curvature = curvature;
            Slope = (float)(Math.Asin(Math.Clamp(tangent.Y, -1, 1)) * 180 / Math.PI);
        }
    }

    public sealed partial class TrackGeometry
    {
        public const float MinRadius = 2.5f;
        public const float TightRadius = 3f;
        public const float MinClearance = 1.3f;
        public const float MaxUphillDegrees = 55f;
        public const float MaxDownhillDegrees = -70f;
        public const float BoardHalfWidth = 46f;
        public const float BoardHalfDepth = 32f;

        readonly List<TrackSample> _samples = new List<TrackSample>();
        readonly List<TrackIssue> _issues = new List<TrackIssue>();
        readonly List<TrackSample> _ties = new List<TrackSample>();
        readonly List<TrackSample> _supports = new List<TrackSample>();
        readonly HashSet<(int, string)> _reported = new HashSet<(int, string)>();
        readonly bool _preview;
        readonly bool _closed;

        public IReadOnlyList<TrackSample> Samples { get; }
        public IReadOnlyList<TrackSample> Supports { get; }
        public IReadOnlyList<TrackSample> Ties { get; }
        public IReadOnlyList<TrackIssue> Issues { get; }
        public int Revision { get; }
        public bool Valid { get; private set; }
        public float MaxHeight { get; private set; }
        public float MaxSlope { get; private set; }
        public float EditableLength { get; private set; }
        public float Length => _samples[_samples.Count - 1].Distance;

        readonly int _prefix;
        readonly TrackSample[] _prefixSamples;
        readonly TrackIssue[] _prefixIssues;

        internal TrackGeometry(TrackPoint[] points, bool closed, int revision, bool preview, int prefix = 0)
        {
            _closed = closed;
            _preview = preview;
            Revision = revision;
            Valid = !preview;
            Samples = _samples.AsReadOnly();
            Supports = _supports.AsReadOnly();
            Ties = _ties.AsReadOnly();
            Issues = _issues.AsReadOnly();
            _prefix = prefix;
            if (prefix > 0)
            {
                // Store uncorrected frames. Closing the track distributes twist along the whole path.
                SampleSegments(points, 0, prefix);
                _prefixSamples = _samples.ToArray();
                _prefixIssues = _issues.ToArray();
            }
            Finish(points);
        }

        internal void RefreshDrag(TrackPoint[] points)
        {
            _samples.Clear();
            _issues.Clear();
            _reported.Clear();
            MaxHeight = MaxSlope = 0;
            if (_prefix > 0)
            {
                _samples.AddRange(_prefixSamples);
                _issues.AddRange(_prefixIssues);
                foreach (var issue in _prefixIssues) _reported.Add((issue.Segment, issue.Code));
            }
            Finish(points);
        }

        void SampleSegments(TrackPoint[] points, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                var curve = new TrackCurve(points[i], points[i+1]);
                Append(curve, i, 0);
                Subdivide(curve, curve, i, 0, 1, 0);
            }
        }

        void Finish(TrackPoint[] points)
        {
            bool closed = _closed;
            int segments = points.Length - (closed ? 1 : 2);
            if (segments == 0)
                _samples.Add(new TrackSample(TrackEditor.Exit, Vector3.UnitZ, Vector3.UnitX, 0, 0, 0, 0));
            SampleSegments(points, _prefix, segments);
            EditableLength = Length;
            if (closed)
            {
                var last = _samples[_samples.Count - 1];
                if (_samples[0].Tangent.Z < .9999f || last.Tangent.Z < .9999f)
                    Report("station", "Alinea los conectores con la estación.", last);
                CorrectTwist(last);
                for (int i = 1; i <= 12; i++)
                    _samples.Add(new TrackSample(TrackEditor.Entry + i * Vector3.UnitZ, Vector3.UnitZ,
                        Vector3.UnitX, -1, i / 12f, EditableLength + i, 0));
            }
            else Report("open", "Conecta el extremo a la llegada.", _samples[_samples.Count - 1]);

            foreach (var s in _samples)
            {
                MaxHeight = Math.Max(MaxHeight, s.Position.Y);
                MaxSlope = Math.Max(MaxSlope, Math.Abs(s.Slope));
                if (s.Position.Y > 40)
                    Report("bounds", "Reduce la altura máxima de la curva.", s, s.Position.Y, 40);
                if (Math.Abs(s.Position.X) > BoardHalfWidth)
                    Report("bounds", "Acerca la curva al centro de la base.", s, Math.Abs(s.Position.X), BoardHalfWidth);
                if (Math.Abs(s.Position.Z) > BoardHalfDepth)
                    Report("bounds", "Acerca la curva al centro de la base.", s, Math.Abs(s.Position.Z), BoardHalfDepth);
                if (s.Position.Y < MinClearance)
                    Report("clearance", "Eleva la vía para dejar espacio bajo la viga.", s, s.Position.Y, MinClearance);
                if (s.Slope > MaxUphillDegrees || s.Slope < MaxDownhillDegrees)
                    Report("slope", "Suaviza el desnivel.", s, s.Slope, s.Slope > 0 ? MaxUphillDegrees : MaxDownhillDegrees);
                if (s.Up.Y <= 0) Report("inversion", "Elimina la inversión de la vía.", s);
            }
            if (_preview || segments == 0) return;
            int intervals = (int)Math.Round(EditableLength);
            for (int i = 1; i < intervals; i++) _ties.Add(At(i * EditableLength / intervals));
            CheckClearanceAndPlaceSupports();
        }

        void Report(string code, string message, TrackSample sample, float value = 0,
            float limit = 0, bool warning = false)
        {
            if (!warning) Valid = false;
            if (_reported.Add((sample.Segment, code)))
                _issues.Add(new TrackIssue(code, message, sample, Revision, value, limit, warning));
        }

        static bool Aligned(Vector3 a, Vector3 b) =>
            Vector3.Dot(a, b) >= .9986f * a.Length() * b.Length();

        void Subdivide(TrackCurve curve, TrackCurve piece, int segment, float from, float to, int depth)
        {
            var chord = piece.D - piece.A;
            float length = chord.Length();
            bool refine = length > (_preview ? 2 : .75f);
            if (!_preview)
            {
                float error = Math.Max(Vector3.Cross(chord, piece.B - piece.A).Length(),
                    Vector3.Cross(chord, piece.C - piece.A).Length());
                refine |= error > .005f * length || !Aligned(piece.B-piece.A, chord) ||
                    !Aligned(piece.C-piece.B, chord) || !Aligned(piece.D-piece.C, chord);
            }
            if (refine && depth < 11)
            {
                piece.Split(.5f, out var a, out var b);
                float mid = (from + to) / 2;
                Subdivide(curve, a, segment, from, mid, depth + 1);
                Subdivide(curve, b, segment, mid, to, depth + 1);
                return;
            }
            Append(curve, segment, to);
            if (refine) Report("precision", "Separa los puntos de la curva.", _samples[_samples.Count - 1]);
        }

        void Append(TrackCurve curve, int segment, float t)
        {
            var p = curve.Position(t);
            var v = curve.Derivative(t);
            var speed = v.Length();
            var previous = _samples.Count == 0
                ? new TrackSample(p, Vector3.UnitZ, Vector3.UnitX, 0, 0, 0, 0)
                : _samples[_samples.Count - 1];
            bool degenerate = speed < .0001f;
            var tangent = degenerate ? previous.Tangent : v / speed;
            float curvature = degenerate ? 0 : Vector3.Cross(v, curve.SecondDerivative(t)).Length() /
                (speed * speed * speed);
            float ds = Vector3.Distance(p, previous.Position);
            float dot = Vector3.Dot(previous.Tangent, tangent);
            // Minimal rotation taking the previous tangent to this one (Rodrigues).
            var axis = Vector3.Cross(previous.Tangent, tangent);
            var turn = Vector3.Cross(axis, previous.Right);
            var right = dot < -.999f ? previous.Right :
                previous.Right + turn + Vector3.Cross(axis, turn) / (1 + dot);
            right -= tangent * Vector3.Dot(tangent, right);
            if (right.LengthSquared() < .0001f)
                right = Vector3.Cross(Math.Abs(tangent.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, tangent);
            var sample = new TrackSample(p, tangent, Vector3.Normalize(right), segment, t,
                previous.Distance + ds, curvature);
            if (degenerate || dot < 0 || (t == 0 && dot < .9999f))
                Report("tangent", "Suaviza el cambio de dirección.", sample);
            if (sample.Radius < MinRadius)
                Report("radius", "Separa los puntos para ampliar el radio.", sample, sample.Radius, MinRadius);
            else if (sample.Radius < TightRadius)
                Report("tight", "Curva próxima al radio mínimo.", sample, sample.Radius, MinRadius, true);
            // Check both one-sided curvatures, share the joint in the output.
            if (_samples.Count == 0 || sample.Distance > previous.Distance) _samples.Add(sample);
        }

        void CorrectTwist(TrackSample last)
        {
            float angle = (float)Math.Atan2(Vector3.Dot(last.Up, Vector3.UnitX),
                Vector3.Dot(last.Right, Vector3.UnitX));
            for (int i = 1; i < _samples.Count; i++)
            {
                var s = _samples[i];
                float a = angle * s.Distance / EditableLength;
                var r = (float)Math.Cos(a) * s.Right + (float)Math.Sin(a) * s.Up;
                _samples[i] = new TrackSample(s.Position, s.Tangent, r, s.Segment, s.T, s.Distance, s.Curvature);
            }
        }

        public TrackSample At(float distance)
        {
            if (float.IsNaN(distance) || float.IsInfinity(distance))
                throw new ArgumentOutOfRangeException(nameof(distance));
            if (distance <= 0) return _samples[0];
            if (distance >= Length) return _samples[_samples.Count - 1];
            int lo = 0, hi = _samples.Count - 1;
            while (hi > lo + 1)
            {
                int mid = (lo + hi) / 2;
                if (_samples[mid].Distance <= distance) lo = mid;
                else hi = mid;
            }
            var a = _samples[lo];
            var b = _samples[hi];
            float f = (distance - a.Distance) / (b.Distance - a.Distance);
            float t = a.Segment == b.Segment ? a.T : 0;
            var tangent = Vector3.Lerp(a.Tangent, b.Tangent, f);
            tangent = tangent.LengthSquared() < .0001f ? a.Tangent : Vector3.Normalize(tangent);
            var r = Vector3.Lerp(a.Right, b.Right, f);
            r -= tangent * Vector3.Dot(tangent, r);
            return new TrackSample(Vector3.Lerp(a.Position, b.Position, f), tangent,
                r.LengthSquared() < .0001f ? a.Right : Vector3.Normalize(r), b.Segment,
                t + (b.T - t) * f, distance, a.Curvature + (b.Curvature - a.Curvature) * f);
        }
    }
}
