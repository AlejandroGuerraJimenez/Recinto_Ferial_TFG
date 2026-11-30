namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// Forecourt by Man O'War Steps, the wharf on the Opera House podium.
    /// The booth looks up at the sails. The harbour stays open to the east.
    /// </summary>
    public static class DuckFishingSiteLayout
    {
        /// <summary>OpenStreetMap centre of the Sydney Opera House relation.</summary>
        public const double OperaHouseLatitude = -33.8571980;
        public const double OperaHouseLongitude = 151.2151234;

        /// <summary>
        /// OpenStreetMap node of the Man O'War Steps memorial, on the open forecourt
        /// beside the wharf. The sails are 118 m north and 45 m west of this point.
        /// </summary>
        public const double Latitude = -33.8582571;
        public const double Longitude = 151.2156112;

        /// <summary>
        /// Ellipsoid height of the forecourt. Open-meteo elevation is 9 m here, and EGM2008 is +22.4 m.
        /// The tileset sample replaces this once the mesh reports a height.
        /// </summary>
        public const double GroundHeightMeters = 31.4;

        /// <summary>Degrees east of north. The sails sit up and to the west.</summary>
        public const float YawDegrees = -20.9f;

        /// <summary>The stall sits half a metre above the sampled pavement. The map stays whole under it.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        /// <summary>
        /// Unity plane is 10 m at scale 1. 1.1 covers the pond and the player
        /// and leaves the forecourt visible around the stall.
        /// </summary>
        public const float GroundScale = 1.1f;

        public static readonly BoothSite Site = new BoothSite(
            DuckFishingBoothLayout.LogTag,
            "Opera House",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            GroundScale,
            "BoothBack");
    }
}
