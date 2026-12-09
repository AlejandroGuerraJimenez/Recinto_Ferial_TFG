namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Open water in Guanabara Bay, in front of Aterro do Flamengo. Sugarloaf stands
    /// across the bay to the southeast.
    /// </summary>
    public static class BalloonThrowSiteLayout
    {
        /// <summary>OpenStreetMap node of Sugarloaf Mountain, Pão de Açúcar.</summary>
        public const double SugarloafLatitude = -22.9494891;
        public const double SugarloafLongitude = -43.1561568;

        /// <summary>
        /// About 50 m off the shore, clear of the marina and the piers.
        /// </summary>
        public const double Latitude = -22.9231285;
        public const double Longitude = -43.1676296;

        /// <summary>
        /// Ellipsoid height of the bay. Open-meteo elevation is 0 m here, and EGM2008 is -5.8 m.
        /// </summary>
        public const double GroundHeightMeters = -5.8;

        /// <summary>
        /// Degrees east of north. The peak is 2934 m south and 1176 m east of the stall.
        /// </summary>
        public const float YawDegrees = 158.2f;

        /// <summary>The stall sits the standard 2 m above the sampled water. The bay stays put.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        public static readonly BoothSite Site = new BoothSite(
            BalloonThrowBoothLayout.LogTag,
            "Flamengo",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            0f);
    }
}
