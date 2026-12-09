namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Viewpoint on West Madison Street, south of the United Center.
    /// Google Photorealistic 3D Tiles are the outside of the building. The court is not in the mesh.
    /// </summary>
    public static class BasketballHoopSiteLayout
    {
        /// <summary>OpenStreetMap centre of the United Center.</summary>
        public const double ArenaLatitude = 41.8806831;
        public const double ArenaLongitude = -87.6741851;

        /// <summary>
        /// 125 m south of that centre, about 62 m past the south wall (the wall is about 63 m from the centre).
        /// The player looks north, so the facade is the backdrop.
        /// </summary>
        public const double Latitude = 41.8795602;
        public const double Longitude = -87.6741851;

        /// <summary>
        /// Ellipsoid height of the street. Open-meteo elevation is 180 m here, and EGM2008 is -33.9 m.
        /// The older SRTM figure (160.4 m) sat the floor about 14 m above the mesh, so the plaza read as a flat plane.
        /// </summary>
        public const double GroundHeightMeters = 146.1;

        public const float YawDegrees = 0f;

        /// <summary>The lane sits the standard 2 m above the sampled street. The map stays whole under it.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        /// <summary>
        /// Unity plane is 10 m at scale 1. 0.9 gives a 9 m pad: the player at z = 0 and the machine at z = 2.3 to 4.2 stay on it,
        /// and the plaza and the arena stay visible around it.
        /// </summary>
        public const float GroundScale = 0.9f;

        public static readonly BoothSite Site = new BoothSite(
            BasketballHoopBoothLayout.LogTag,
            "United Center",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            GroundScale);
    }
}
