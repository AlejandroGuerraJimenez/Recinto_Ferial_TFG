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

        /// <summary>The lane sits half a metre under the sampled street. The city stays put.</summary>
        public const float LiftMeters = -0.5f;

        /// <summary>
        /// The cabinet is about 2 m wide and runs from the front posts to the backboard.
        /// Tiles are left out only inside this rectangle, in booth-local metres.
        /// </summary>
        public const float CutoutHalfWidth = 1.4f;
        public const float CutoutHalfDepth = 1.7f;
        public const float CutoutCenterZ = 2.45f;

        public static readonly BoothSite Site = new BoothSite(
            BasketballHoopBoothLayout.LogTag,
            "United Center",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            0f,
            CutoutHalfWidth,
            CutoutHalfDepth,
            CutoutCenterZ,
            "BackStop");
    }
}
