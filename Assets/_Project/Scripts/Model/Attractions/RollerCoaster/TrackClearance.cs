using System;
using System.Collections.Generic;
using System.Numerics;

namespace Fairground.Model.Attractions.RollerCoaster
{
    public sealed partial class TrackGeometry
    {
        // A widened capsule approximates the space of the vehicle around each chord.
        const float Passage = 3.2f;
        const float PillarClearance = 2.2f;
        const float EdgeMarginX = 45.5f;
        const float EdgeMarginZ = 31.5f;
        const float MinPillarTop = .55f;

        float Separation(float a, float b)
        {
            float d = Math.Abs(a - b);
            return _closed ? Math.Min(d, Length - d) : d;
        }

        static float SegmentDistance(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var u = b - a;
            var v = d - c;
            var w = a - c;
            float uu = u.LengthSquared(), vv = v.LengthSquared();
            float uv = Vector3.Dot(u, v), uw = Vector3.Dot(u, w), vw = Vector3.Dot(v, w);
            float det = uu * vv - uv * uv;
            float s = det <= 0 ? 0 : Math.Clamp((uv * vw - vv * uw) / det, 0, 1);
            float t = vv == 0 ? 0 : Math.Clamp((uv * s + vw) / vv, 0, 1);
            s = uu == 0 ? 0 : Math.Clamp((uv * t - uw) / uu, 0, 1);
            return (w + s * u - t * v).Length();
        }

        static int Cell(float x) => (int)Math.Floor(x / 4);

        void CheckClearanceAndPlaceSupports()
        {
            // A 2D broad phase also serves vertical pillar queries across every elevation.
            var grid = new Dictionary<(int, int), List<int>>();
            var candidates = new HashSet<int>();
            void Query(Vector3 a, Vector3 b, float margin, int insert = -1)
            {
                candidates.Clear();
                for (int x = Cell(Math.Min(a.X, b.X) - margin); x <= Cell(Math.Max(a.X, b.X) + margin); x++)
                for (int z = Cell(Math.Min(a.Z, b.Z) - margin); z <= Cell(Math.Max(a.Z, b.Z) + margin); z++)
                {
                    if (!grid.TryGetValue((x, z), out var bucket))
                    {
                        if (insert < 0) continue;
                        grid[(x, z)] = bucket = new List<int>();
                    }
                    if (insert >= 0) bucket.Add(insert);
                    else candidates.UnionWith(bucket);
                }
            }

            for (int i = 1; i < _samples.Count; i++)
            {
                var a = _samples[i - 1];
                var b = _samples[i];
                var p = b.Position;
                if (Math.Abs(p.X) > EdgeMarginX || Math.Abs(p.Z) > EdgeMarginZ)
                    Report("margin", "Deja margen para el vagón en el borde.", b);
                Query(a.Position, p, Passage);
                foreach (int j in candidates)
                {
                    var c = _samples[j - 1];
                    var d = _samples[j];
                    if (Separation((a.Distance + b.Distance) / 2, (c.Distance + d.Distance) / 2) < 5) continue;
                    float gap = SegmentDistance(a.Position, p, c.Position, d.Position);
                    if (gap < Passage)
                    {
                        Report("crossing", "Separa las vías o aumenta el desnivel del cruce.",
                            b.Segment < 0 ? d : b, gap, Passage);
                        break;
                    }
                }
                Query(a.Position, p, 0, i);
            }

            bool Fits(TrackSample support)
            {
                var top = support.Position - .55f * support.Up;
                var bottom = new Vector3(top.X, 0, top.Z);
                if (top.Y <= MinPillarTop || Math.Abs(top.X) > 45.5f || Math.Abs(top.Z) > 31.5f) return false;
                Query(bottom, top, PillarClearance);
                foreach (int i in candidates)
                {
                    var a = _samples[i-1];
                    var b = _samples[i];
                    if (Separation((a.Distance + b.Distance) / 2, support.Distance) < 4) continue;
                    if (SegmentDistance(bottom, top, a.Position, b.Position) < PillarClearance) return false;
                }
                foreach (var other in _supports)
                {
                    var delta = top - (other.Position - .55f * other.Up);
                    if (delta.X * delta.X + delta.Z * delta.Z < 1) return false;
                }
                return true;
            }

            float last = 0;
            while (EditableLength - last > (_closed ? 8 : 4))
            {
                float radius = At(last + 4).Radius;
                float step = radius < 10 ? 4 : radius < 25 ? 6 : 8;
                float target = last + Math.Min(step, EditableLength - last - 2);
                bool resolved = false;
                // Search the full admissible span in half-metre steps, nearest first.
                for (int k = 0; k <= 24; k++)
                {
                    float d = target + ((k + 1) / 2) * (k % 2 == 0 ? .5f : -.5f);
                    if (d < last + 2 || d > last + 8 || d > EditableLength - 1.5f) continue;
                    var candidate = At(d);
                    if (!Fits(candidate)) continue;
                    _supports.Add(candidate);
                    last = d;
                    resolved = true;
                    break;
                }
                if (resolved) continue;
                Report("support", "Deja libre la zona bajo la vía para el pilar.", At(target));
                last = target;
            }
        }
    }
}
