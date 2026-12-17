using System;

namespace Fairground.Core.Planes
{
    /// <summary>
    /// Marker size on the world map. The preferred size follows the map width, then shrinks
    /// so two neighbouring cities (Chicago and New York on a small plane) keep a gap.
    /// </summary>
    public static class ParcelMarkerFit
    {
        public const float Fraction = 0.06f;
        public const float MinPreferred = 0.06f;
        public const float MaxPreferred = 0.16f;
        public const float NeighborFraction = 0.38f;
        public const float AbsoluteMin = 0.004f;

        public static float Size(float longitudeSpan, float nearestNeighborMeters)
        {
            float preferred = longitudeSpan * Fraction;
            if (preferred < MinPreferred)
                preferred = MinPreferred;
            if (preferred > MaxPreferred)
                preferred = MaxPreferred;

            if (nearestNeighborMeters > 0f)
            {
                float cap = nearestNeighborMeters * NeighborFraction;
                if (preferred > cap)
                    preferred = cap;
            }

            if (preferred < AbsoluteMin)
                preferred = AbsoluteMin;

            return preferred;
        }

        /// <summary>
        /// Unit offset from a marker toward open map, away from its nearest neighbour.
        /// </summary>
        public static void Away(
            double x,
            double z,
            double otherX,
            double otherZ,
            out double east,
            out double north)
        {
            double dx = x - otherX;
            double dz = z - otherZ;
            double length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 1e-8d)
            {
                east = 0d;
                north = 1d;
                return;
            }

            east = dx / length;
            north = dz / length;
        }
    }
}
