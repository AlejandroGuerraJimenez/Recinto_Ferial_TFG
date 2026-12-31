namespace Fairground.Model.Attractions.DuckFishing
{
    /// <summary>
    /// Physical pond limits used by duck motion. The tank, path and duck sizes match the booth layout.
    /// </summary>
    public static class DuckPondLimits
    {
        public const int DuckCount = 6;

        /// <summary>Inner radius of the tank wall.</summary>
        public const float TankRadius = 0.90f;

        /// <summary>Rest circle. Easy ducks stay on this ring.</summary>
        public const float PathRadius = 0.60f;

        /// <summary>Easy angular speed, in radians per second.</summary>
        public const float PathSpeed = 0.8f;

        /// <summary>Half-width of a duck body, used as the radial clearance.</summary>
        public const float DuckHalfWidth = 0.20f;

        /// <summary>Half-length of a duck body, including the beak.</summary>
        public const float DuckHalfLength = 0.31f;

        public const float RingRadius = 0.065f;

        /// <summary>Largest centre radius that still keeps a duck and its ring inside the tank.</summary>
        public const float MaxCentreRadius = 0.68f;

        /// <summary>Smallest centre radius used when a radial correction would pull a duck inward.</summary>
        public const float MinCentreRadius = 0.50f;

        /// <summary>Minimum distance between neighbouring duck centres.</summary>
        public const float MinCentreSeparation = 0.52f;

        /// <summary>Minimum gap between sampled duck bodies.</summary>
        public const float MinBodyGap = 0.02f;
    }
}
