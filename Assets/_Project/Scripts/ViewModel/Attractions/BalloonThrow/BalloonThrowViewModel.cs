using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.BalloonThrow;

namespace Fairground.ViewModel.Attractions.BalloonThrow
{
    /// <summary>
    /// Balloon verbs on a shared attempt match. The match owns the counters.
    /// </summary>
    public sealed class BalloonThrowViewModel : AttemptMatchViewModel
    {
        static readonly BalloonThrowRules Default = new BalloonThrowRules();

        BalloonThrowRules _rules;

        public BalloonThrowViewModel()
            : this(Default)
        {
        }

        public BalloonThrowViewModel(BalloonThrowRules rules)
            : base((rules ?? throw new ArgumentNullException(nameof(rules))).Attempt)
        {
            _rules = rules;
        }

        public BalloonThrowViewModel(int pointsPerBalloon, int startingThrows, int balloonCount)
            : this(new BalloonThrowRules(pointsPerBalloon, startingThrows, balloonCount))
        {
        }

        public AttractionId AttractionId => AttractionId.BalloonThrow;

        public int BalloonsRemaining => TargetsRemaining;
        public int BalloonsPopped => Successes;
        public int BalloonCount => _rules.BalloonCount;
        public int ConfiguredThrows => _rules.StartingThrows;
        public bool TargetsMove { get; private set; }
        public bool CanThrow => CanSpendAttempt;

        /// <summary>
        /// Swaps in the profile for the next round. A finished score stays on the board until restart.
        /// </summary>
        public void LoadProfile(AttractionDifficulty difficulty)
        {
            if (IsPlaying)
                return;

            BalloonThrowProfile profile = BalloonThrowBalance.Profile(difficulty);
            _rules = new BalloonThrowRules(
                BalloonThrowBalance.PointsPerBalloon,
                profile.StartingThrows,
                BalloonThrowBalance.BalloonCount,
                BalloonThrowBalance.BombPenalty);
            TargetsMove = profile.TargetsMove;
            if (Phase == MatchPhase.Won || Phase == MatchPhase.Lost)
                return;

            Use(_rules.Attempt);
            Notify();
        }

        public override void Restart()
        {
            Use(_rules.Attempt);
            base.Restart();
        }

        public bool TryRegisterThrow() => TrySpendAttempt();

        public bool TryRegisterPop() => TryRegisterSuccess();

        public bool TryRegisterBomb() => Apply(() => Match.TryRegisterPenalty(_rules.BombPenalty));

        public bool TryResolveThrow() => TryResolveAttempt();
    }
}
