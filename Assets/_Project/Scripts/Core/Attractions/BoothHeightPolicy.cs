using System;

namespace Fairground.Core.Attractions
{
    /// <summary>
    /// The booth stands on the researched ellipsoid height until the tiles report a street.
    /// A sample that is still the empty ellipsoid, or tens of metres off the estimate,
    /// is the mesh not being ready yet. The estimate stays until a plausible sample arrives.
    /// </summary>
    public static class BoothHeightPolicy
    {
        public const double MaxCorrectionMeters = 40.0;

        public static bool TryAccept(double estimateMeters, double sampledMeters, out double accepted)
        {
            accepted = estimateMeters;
            if (double.IsNaN(sampledMeters) || double.IsInfinity(sampledMeters))
                return false;

            if (Math.Abs(sampledMeters - estimateMeters) > MaxCorrectionMeters)
                return false;

            accepted = sampledMeters;
            return true;
        }
    }
}
