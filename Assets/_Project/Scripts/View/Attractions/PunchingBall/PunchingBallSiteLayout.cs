namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Viewpoint on West Madison Street, south of the United Center.
    /// Google Photorealistic 3D Tiles are the outside of the building. The court is not in the mesh.
    /// </summary>
    public static class PunchingBallSiteLayout
    {
        /// <summary>OpenStreetMap centre of the United Center.</summary>
        public const double ArenaLatitude = 41.8806831;
        public const double ArenaLongitude = -87.6741851;

        /// <summary>
        /// 85 m south of that centre, past the south wall (about 63 m from the centre).
        /// The player looks north, so the facade is the backdrop.
        /// </summary>
        public const double Latitude = 41.8799195;
        public const double Longitude = -87.6741851;

        /// <summary>
        /// Ellipsoid height of the street. SRTM is about 194 m here, and GEOID18 is -33.6 m.
        /// </summary>
        public const double GroundHeightMeters = 160.4;

        public const long GooglePhotorealisticAssetId = 2275207;
        public const float EditorMaximumScreenSpaceError = 16f;
        public const float QuestMaximumScreenSpaceError = 32f;
        public const long EditorMaximumCachedBytes = 512L * 1024L * 1024L;
        public const long QuestMaximumCachedBytes = 128L * 1024L * 1024L;
    }
}
