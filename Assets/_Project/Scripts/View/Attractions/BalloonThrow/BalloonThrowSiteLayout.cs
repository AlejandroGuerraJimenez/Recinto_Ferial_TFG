namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Open water at the mouth of Botafogo Bay, off Aterro do Flamengo. Sugarloaf stands
    /// about 1.1 km away to the southeast.
    /// </summary>
    public static class BalloonThrowSiteLayout
    {
        /// <summary>OpenStreetMap node of Sugarloaf Mountain, Pão de Açúcar.</summary>
        public const double SugarloafLatitude = -22.9494891;
        public const double SugarloafLongitude = -43.1561568;

        /// <summary>
        /// Open water, about 1.1 km northwest of the peak and clear of the shore.
        /// The previous point sat 50 m off Flamengo, 3.2 km from the peak, so the mountain was a speck.
        /// </summary>
        public const double Latitude = -22.9403;
        public const double Longitude = -43.1602;

        /// <summary>
        /// Ellipsoid height of the bay. Open-meteo elevation is 0 m here, and EGM2008 is -5.8 m.
        /// </summary>
        public const double GroundHeightMeters = -5.8;

        /// <summary>
        /// Degrees east of north. The peak is 1023 m south and 415 m east of the stall.
        /// </summary>
        public const float YawDegrees = 158f;

        /// <summary>The stall sits the standard 2 m above the sampled water. The bay stays put.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        /// <summary>The peak is 1.1 km away, so the map must render past it.</summary>
        public const float MapRenderDistanceMeters = 1600f;

        public static readonly BoothSite Site = new BoothSite(
            BalloonThrowBoothLayout.LogTag,
            "Flamengo",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            0f)
        {
            RenderDistanceMeters = MapRenderDistanceMeters,
        };
    }
}
