using System;
using System.Numerics;

namespace Fairground.Model.Attractions.RollerCoaster
{
    public readonly struct TrackPoint
    {
        public readonly int Id;
        public readonly Vector3 Position, Incoming, Outgoing;
        public readonly bool Explicit;

        internal TrackPoint(int id, Vector3 position, Vector3 incoming = default,
            Vector3 outgoing = default, bool pinned = false)
        {
            Id = id;
            Position = position;
            Incoming = incoming;
            Outgoing = outgoing;
            Explicit = pinned;
        }

        internal TrackPoint Pin(Vector3 incoming, Vector3 outgoing) =>
            new TrackPoint(Id, Position, incoming, outgoing, true);
    }

    // Handles are offsets from the knot. The same polynomial drives editing and validation.
    public readonly struct TrackCurve
    {
        public readonly Vector3 A, B, C, D;

        internal TrackCurve(TrackPoint start, TrackPoint end)
            : this(start.Position, start.Position + start.Outgoing, end.Position + end.Incoming, end.Position) { }

        TrackCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            A = a;
            B = b;
            C = c;
            D = d;
        }

        public Vector3 Position(float t)
        {
            float s = 1 - t;
            return s*s*s*A + 3*s*s*t*B + 3*s*t*t*C + t*t*t*D;
        }

        internal Vector3 Derivative(float t)
        {
            float s = 1 - t;
            return 3 * (s*s*(B-A) + 2*s*t*(C-B) + t*t*(D-C));
        }

        internal Vector3 SecondDerivative(float t) =>
            6 * ((1-t)*(C-2*B+A) + t*(D-2*C+B));

        internal void Split(float t, out TrackCurve left, out TrackCurve right)
        {
            var ab = Vector3.Lerp(A, B, t);
            var bc = Vector3.Lerp(B, C, t);
            var cd = Vector3.Lerp(C, D, t);
            var abc = Vector3.Lerp(ab, bc, t);
            var bcd = Vector3.Lerp(bc, cd, t);
            var p = Vector3.Lerp(abc, bcd, t);
            left = new TrackCurve(A, ab, abc, p);
            right = new TrackCurve(p, bcd, cd, D);
        }
    }
}
