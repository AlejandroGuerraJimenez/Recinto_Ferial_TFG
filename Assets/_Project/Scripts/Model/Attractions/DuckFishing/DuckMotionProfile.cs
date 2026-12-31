using Fairground.Core.Attractions;

namespace Fairground.Model.Attractions.DuckFishing
{
    /// <summary>
    /// One difficulty's pond motion. Easy stays a constant circle. Hard adds a shared
    /// speed swell plus per-duck radial and angular oscillations.
    /// </summary>
    public readonly struct DuckMotionProfile
    {
        public DuckMotionProfile(
            float speedScale,
            float speedModulation,
            float speedModulationRate,
            float radialAmplitude,
            float angularWobble,
            float maxRadialOffset)
        {
            SpeedScale = speedScale;
            SpeedModulation = speedModulation;
            SpeedModulationRate = speedModulationRate;
            RadialAmplitude = radialAmplitude;
            AngularWobble = angularWobble;
            MaxRadialOffset = maxRadialOffset;
        }

        public float SpeedScale { get; }
        public float SpeedModulation { get; }
        public float SpeedModulationRate { get; }
        public float RadialAmplitude { get; }
        public float AngularWobble { get; }
        public float MaxRadialOffset { get; }

        public bool IsEasyCircle =>
            SpeedModulation <= 0f && RadialAmplitude <= 0f && AngularWobble <= 0f;
    }

    /// <summary>
    /// Shipped easy and hard motion. Hard is more than a speed-up of the easy circle.
    /// </summary>
    public static class DuckMotionBalance
    {
        public static readonly DuckMotionProfile Easy = new DuckMotionProfile(
            DuckFishingBalance.SpeedScale,
            0f,
            0f,
            0f,
            0f,
            0f);

        public static readonly DuckMotionProfile Hard = new DuckMotionProfile(
            DuckFishingBalance.HardSpeedScale,
            0.35f,
            0.55f,
            0.055f,
            0.018f,
            0.075f);

        public static DuckMotionProfile For(AttractionDifficulty difficulty) =>
            difficulty == AttractionDifficulty.Hard ? Hard : Easy;

        public static DuckMotionProfile ForSpeedScale(float speedScale) =>
            speedScale > DuckFishingBalance.SpeedScale ? Hard : Easy;
    }
}
