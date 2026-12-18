namespace Fairground.Core.Attractions
{
    /// <summary>
    /// One booth's easy or hard round. The ceiling used by the fair score is shared;
    /// winning a round is a separate, smaller bar.
    /// </summary>
    public readonly struct BalloonThrowProfile
    {
        public BalloonThrowProfile(int startingThrows, bool targetsMove)
        {
            StartingThrows = startingThrows;
            TargetsMove = targetsMove;
        }

        public int StartingThrows { get; }
        public bool TargetsMove { get; }
    }

    public readonly struct DuckFishingProfile
    {
        public DuckFishingProfile(int roundSeconds, float speedScale)
        {
            RoundSeconds = roundSeconds;
            SpeedScale = speedScale;
        }

        public int RoundSeconds { get; }
        public float SpeedScale { get; }
    }

    public readonly struct PunchingBallProfile
    {
        public PunchingBallProfile(int startingPunches, int winScoreThreshold)
        {
            StartingPunches = startingPunches;
            WinScoreThreshold = winScoreThreshold;
        }

        public int StartingPunches { get; }
        public int WinScoreThreshold { get; }
    }

    public readonly struct BasketballHoopProfile
    {
        public BasketballHoopProfile(int basketsToWin)
        {
            BasketsToWin = basketsToWin;
        }

        public int BasketsToWin { get; }
    }

    /// <summary>
    /// Shipped booth numbers. Rules are built from <see cref="Profile"/> when a round starts.
    /// </summary>
    public static class BalloonThrowBalance
    {
        public const int PointsPerBalloon = 10;
        public const int BombPenalty = 5;
        public const int StartingThrows = 8;
        public const int HardThrows = 7;
        public const int BalloonCount = 6;

        /// <summary>Six balloons and no bomb. Penalties can only lower a round below this.</summary>
        public const int FairReference = 60;

        /// <summary>
        /// How far a hard-mode balloon drifts from its cell, in metres.
        /// Two neighbours still clear each other's hit spheres.
        /// </summary>
        public const float HardDriftMeters = 0.04f;

        /// <summary>True when a hard-mode wobble stays inside its cell and clear of the neighbour.</summary>
        public static bool DriftClearsNeighbours(float cellPitch, float targetRadius)
        {
            float reach = HardDriftMeters + targetRadius;
            return cellPitch > 0f && reach * 2f < cellPitch;
        }

        public static BalloonThrowProfile Profile(AttractionDifficulty difficulty)
        {
            bool hard = difficulty == AttractionDifficulty.Hard;
            return new BalloonThrowProfile(hard ? HardThrows : StartingThrows, hard);
        }
    }

    public static class DuckFishingBalance
    {
        public const int RoundSeconds = 45;
        public const int HardRoundSeconds = 30;
        public const int DuckCount = 6;
        public const float SpeedScale = 1f;
        public const float HardSpeedScale = 1.5f;
        public const int FairReference = 6;

        public static DuckFishingProfile Profile(AttractionDifficulty difficulty)
        {
            bool hard = difficulty == AttractionDifficulty.Hard;
            return new DuckFishingProfile(
                hard ? HardRoundSeconds : RoundSeconds,
                hard ? HardSpeedScale : SpeedScale);
        }
    }

    public static class BasketballHoopBalance
    {
        public const int PointsPerBasket = 2;
        public const int RoundSeconds = 40;
        public const int EasyBasketsToWin = 3;
        public const int HardBasketsToWin = 6;
        public const int FairBaskets = 10;

        /// <summary>
        /// Reachable round used as the fair-score reference: ten baskets.
        /// Throws are not capped, so a better local record is kept and the ratio stops at 1.
        /// Winning the round (three or six baskets) is not this ceiling.
        /// </summary>
        public const int FairTargetScore = FairBaskets * PointsPerBasket;

        public static BasketballHoopProfile Profile(AttractionDifficulty difficulty)
        {
            bool hard = difficulty == AttractionDifficulty.Hard;
            return new BasketballHoopProfile(hard ? HardBasketsToWin : EasyBasketsToWin);
        }
    }

    public static class PunchingBallBalance
    {
        public const int StartingPunches = 5;
        public const int HardStartingPunches = 3;
        public const int WinScoreThreshold = 700;
        public const int HardWinScoreThreshold = 850;
        public const int MaxScore = 999;
        public const float MaxImpactSpeed = 8f;
        public const int FairReference = MaxScore;

        public static PunchingBallProfile Profile(AttractionDifficulty difficulty)
        {
            bool hard = difficulty == AttractionDifficulty.Hard;
            return new PunchingBallProfile(
                hard ? HardStartingPunches : StartingPunches,
                hard ? HardWinScoreThreshold : WinScoreThreshold);
        }
    }

    public static class FerrisWheelBalance
    {
        public const float DegreesPerSecond = 6f;
    }
}
