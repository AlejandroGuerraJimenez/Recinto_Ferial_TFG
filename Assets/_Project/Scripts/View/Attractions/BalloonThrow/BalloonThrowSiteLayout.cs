namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Plaça del Tibidabo, the square of the amusement park. The Temple Expiatori del Sagrat Cor
    /// stands just north of the square, and the rides are around it.
    /// </summary>
    public static class BalloonThrowSiteLayout
    {
        /// <summary>OpenStreetMap node of the Temple Expiatori del Sagrat Cor.</summary>
        public const double TempleLatitude = 41.4220642;
        public const double TempleLongitude = 2.1188794;

        /// <summary>OpenStreetMap centre of Plaça del Tibidabo.</summary>
        public const double Latitude = 41.4215920;
        public const double Longitude = 2.1190832;

        /// <summary>
        /// Ellipsoid height of the square. Open-meteo elevation is 493 m here, and EGM2008 is +49.9 m.
        /// </summary>
        public const double GroundHeightMeters = 542.9;

        /// <summary>
        /// Degrees east of north. The temple is 53 m north and 17 m west of the square.
        /// </summary>
        public const float YawDegrees = -17.9f;

        /// <summary>A little above the halfway lift, still under the 10 m that cleared the roofs.</summary>
        public const float LiftMeters = 7f;

        /// <summary>
        /// The gallery is about 3.2 m wide and runs from the posts to the back wall.
        /// Tiles are left out only inside this rectangle, in booth-local metres.
        /// </summary>
        public const float CutoutHalfWidth = 2f;
        public const float CutoutHalfDepth = 1.3f;
        public const float CutoutCenterZ = 4f;

        public static readonly BoothSite Site = new BoothSite(
            BalloonThrowBoothLayout.LogTag,
            "Tibidabo",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            0f,
            CutoutHalfWidth,
            CutoutHalfDepth,
            CutoutCenterZ,
            "BackWall");
    }
}
