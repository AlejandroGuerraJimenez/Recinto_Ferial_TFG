namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Viewpoint on General Araneta Avenue, 45 m south of the Smart Araneta Coliseum.
    /// The player looks north, so the dome is the backdrop and the street stays around the machine.
    /// </summary>
    public static class PunchingBallSiteLayout
    {
        /// <summary>OpenStreetMap node of the Smart Araneta Coliseum.</summary>
        public const double ArenaLatitude = 14.6207157;
        public const double ArenaLongitude = 121.0533557;

        /// <summary>
        /// 45 m due south, on General Araneta Avenue in front of the dome.
        /// The previous point sat by the parking garage, so the surroundings read as a flat roof.
        /// </summary>
        public const double Latitude = 14.6203115;
        public const double Longitude = 121.0533557;

        /// <summary>
        /// Ellipsoid height of the avenue. Open-meteo elevation is 48 m here, and EGM2008 is +43.9 m.
        /// </summary>
        public const double GroundHeightMeters = 91.9;

        /// <summary>The dome is due north of this avenue point.</summary>
        public const float YawDegrees = 0f;

        /// <summary>The machine sits the standard 2 m above the sampled avenue. The map stays whole under it.</summary>
        public const float LiftMeters = BoothSite.AboveMapMeters;

        /// <summary>
        /// Unity plane is 10 m at scale 1. 0.6 leaves a 6 m pad under the machine
        /// so the street and the dome stay visible around it.
        /// </summary>
        public const float GroundScale = 0.6f;

        public static readonly BoothSite Site = new BoothSite(
            PunchingBallBoothLayout.LogTag,
            "Araneta Coliseum",
            Latitude,
            Longitude,
            GroundHeightMeters,
            YawDegrees,
            LiftMeters,
            GroundScale,
            "BoothBack");
    }
}
