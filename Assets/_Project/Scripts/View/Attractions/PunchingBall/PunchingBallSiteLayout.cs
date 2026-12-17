namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Viewpoint on West 31st Street, between the Eighth Avenue corner (Chase A entrance of Madison Square Garden)
    /// and the spot south of the arena. The player looks north-northeast at the arena, so it is the backdrop
    /// and the street stays around the machine.
    /// The Araneta Coliseum was dropped: its Google tiles come out flat, with no building height.
    /// </summary>
    public static class PunchingBallSiteLayout
    {
        /// <summary>OpenStreetMap way of Madison Square Garden (centre of its bounding box).</summary>
        public const double ArenaLatitude = 40.7505129;
        public const double ArenaLongitude = -73.9935159;

        /// <summary>
        /// On West 31st Street, halfway between the Eighth Avenue corner (40.75044, -73.99515) and the earlier
        /// spot south of the arena (40.75003, -73.99407). The point was placed from the map, not from the tiles.
        /// If the stall lands on a roof or inside a building, move it along the street.
        /// </summary>
        public const double Latitude = 40.750235;
        public const double Longitude = -73.99461;

        /// <summary>
        /// Ellipsoid height of the street. Street level is about 11 m and EGM2008 is about -33 m here.
        /// The tileset sample replaces this once the mesh reports a height.
        /// </summary>
        public const double GroundHeightMeters = -22.0;

        /// <summary>
        /// Degrees east of north. Halfway between 29 degrees (straight across West 31st Street) and 41 degrees
        /// (toward the arena centre from the earlier spot).
        /// </summary>
        public const float YawDegrees = 35f;

        /// <summary>The machine sits the standard 2 m above the sampled street. The map stays whole under it.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        /// <summary>
        /// Unity plane is 10 m at scale 1. 0.6 leaves a 6 m pad under the machine
        /// so the street and the arena stay visible around it.
        /// </summary>
        public const float GroundScale = 0.6f;

        public static readonly BoothSite Site = new BoothSite(
            PunchingBallBoothLayout.LogTag,
            "Madison Square Garden",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            GroundScale,
            "BoothBack");
    }
}
