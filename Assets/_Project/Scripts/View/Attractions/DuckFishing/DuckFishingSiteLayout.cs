namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Puerta del Sol. The booth stands in the square, looking south at the Real Casa de Correos clock.
    /// </summary>
    public static class DuckFishingSiteLayout
    {
        /// <summary>Wikipedia coordinate of the Real Casa de Correos, on the south side of the square.</summary>
        public const double CorreosLatitude = 40.4164056;
        public const double CorreosLongitude = -3.7038000;

        /// <summary>Kilómetro cero, the plaque in the pavement in front of the main door.</summary>
        public const double KilometreZeroLatitude = 40.4166310;
        public const double KilometreZeroLongitude = -3.7038170;

        /// <summary>
        /// 25 m north of that plaque, in the open square. The clock building is the backdrop.
        /// </summary>
        public const double Latitude = 40.4168556;
        public const double Longitude = -3.7038170;

        /// <summary>
        /// Ellipsoid height of the square. The IGN plaque on the facade reads 650.7 m, and EGM2008 is about +51 m.
        /// The tileset sample replaces this once the mesh reports a height.
        /// </summary>
        public const double GroundHeightMeters = 702.0;

        /// <summary>Degrees east of north. South, toward the clock.</summary>
        public const float YawDegrees = 180f;

        /// <summary>The stall sits three metres under the sampled pavement. The square stays put.</summary>
        public const float LiftMeters = -3f;

        /// <summary>
        /// Unity plane is 10 m at scale 1. 1.1 covers the pond and the player
        /// and leaves the square visible around the stall.
        /// </summary>
        public const float GroundScale = 1.1f;

        /// <summary>
        /// The stall is about 4.8 m wide. The pond sits in front of the back wall.
        /// Tiles are left out only inside this rectangle, in booth-local metres.
        /// </summary>
        public const float CutoutHalfWidth = 2.7f;
        public const float CutoutHalfDepth = 2.1f;
        public const float CutoutCenterZ = 2.7f;

        public static readonly BoothSite Site = new BoothSite(
            DuckFishingBoothLayout.LogTag,
            "Puerta del Sol",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            GroundScale,
            CutoutHalfWidth,
            CutoutHalfDepth,
            CutoutCenterZ,
            "BoothBack");
    }
}
