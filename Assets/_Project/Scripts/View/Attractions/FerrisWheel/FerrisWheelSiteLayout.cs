namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Site of the ferris wheel in Cesium's local frame: X east, Y up, Z north.
    /// The numbers are the London Eye bank. The ride aggregate stays <c>FerrisWheel</c>.
    /// </summary>
    public static class FerrisWheelSiteLayout
    {
        /// <summary>Hub, centre of the OpenStreetMap footprint of the wheel.</summary>
        public const double Latitude = 51.5033416;
        public const double Longitude = -0.1196765;

        /// <summary>
        /// Ellipsoid height of the hub. Ground here is about 50 m (terrain plus geoid),
        /// and the platform sits 73 m below the hub, so 123 m puts that floor on the bank.
        /// </summary>
        public const double HubHeightMeters = 123.0;

        /// <summary>
        /// Metres from the hub down to the walkable slab. The wheel model's A-frame feet stand on it.
        /// </summary>
        public const float FootBelowHubMeters = FerrisWheelLayout.FloorBelowHub;

        public const float FloorThicknessMeters = 0.4f;
        public const float PlatformHalfAlongMeters = 70f;
        public const float PlatformHalfAxleMeters = 52f;
        public const float EyeHeightMeters = 1.7f;

        /// <summary>Player spawn on the platform, on the land side of the axle. The booth stands just in front.</summary>
        public static float PlayerLocalZ => -(PlatformHalfAxleMeters - 8f);

        public const float TicketReachMeters = 12f;

        /// <summary>Half-length of the tileset hole, along the wheel, in metres.</summary>
        public const float CutoutHalfLengthMeters = 80f;

        /// <summary>Half-width of the tileset hole, along the axle, in metres.</summary>
        public const float CutoutHalfWidthMeters = 28f;

        /// <summary>
        /// Yaw of the axle, in degrees. Zero points the axle north.
        /// The real wheel stands in a north-south plane, so the axle runs east-west.
        /// -82.7 points the window west, toward Westminster Bridge.
        /// </summary>
        public const float AxisYawDegrees = -82.7f;

        public const int CabinCount = FerrisWheelLayout.PodCount;

        public const long GooglePhotorealisticAssetId = 2275207;
        public const float EditorMaximumScreenSpaceError = 16f;
        public const float QuestMaximumScreenSpaceError = 32f;
        public const long EditorMaximumCachedBytes = 512L * 1024L * 1024L;
        public const long QuestMaximumCachedBytes = 128L * 1024L * 1024L;

        /// <summary>
        /// Headset far clip for London. Kept at the XR Origin inherited 1000 m until a
        /// Quest capture measures the T5 landmark and the cabin margin.
        /// </summary>
        public const float HeadsetFarClipMeters = 1000f;

        /// <summary>Conservative simultaneous tile loads. Cesium's default is 20.</summary>
        public const uint MaximumSimultaneousTileLoads = 10;
    }
}
