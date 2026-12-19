using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.PunchingBall;
using Fairground.ViewModel.Attractions;

namespace Fairground.ViewModel.Attractions.PunchingBall
{
    /// <summary>
    /// Publishes punch-match state. The match owns the counters.
    /// </summary>
    public sealed class PunchingBallViewModel : BoothMatchViewModel
    {
        PunchingBallMatch _match;
        PunchingBallRules _rules;

        public PunchingBallViewModel()
            : this(new PunchingBallRules())
        {
        }

        public PunchingBallViewModel(PunchingBallRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _match = new PunchingBallMatch(_rules);
        }

        public PunchingBallViewModel(
            int startingPunches,
            int winScoreThreshold,
            int maxScore,
            float maxImpactSpeed)
            : this(new PunchingBallRules(startingPunches, winScoreThreshold, maxScore, maxImpactSpeed))
        {
        }

        public AttractionId AttractionId => AttractionId.PunchingBall;

        public MatchPhase Phase => _match.Phase;
        public int BestScore => _match.BestScore;
        public int LastPunchPower => _match.LastPunchPower;
        public int PunchesRemaining => Phase == MatchPhase.NotStarted
            ? _rules.StartingPunches
            : _match.PunchesRemaining;
        public int WinScoreThreshold => _rules.WinScoreThreshold;
        public int MaxScore => _rules.MaxScore;
        public bool WaitingForArm { get; private set; }
        public bool IsPlaying => Phase == MatchPhase.Playing;
        public bool CanPunch => IsPlaying && _match.PunchesRemaining > 0 && !WaitingForArm;

        public void LoadProfile(AttractionDifficulty difficulty)
        {
            if (IsPlaying || WaitingForArm)
                return;

            PunchingBallProfile profile = PunchingBallBalance.Profile(difficulty);
            _rules = new PunchingBallRules(
                profile.StartingPunches,
                profile.WinScoreThreshold,
                PunchingBallBalance.MaxScore,
                PunchingBallBalance.MaxImpactSpeed);
            if (Phase == MatchPhase.Won || Phase == MatchPhase.Lost)
                return;

            _match = new PunchingBallMatch(_rules);
            Notify();
        }

        /// <summary>START was pressed and the bag is still coming forward. Punches do not count yet.</summary>
        public void BeginArmWait()
        {
            if (IsPlaying)
                return;

            // Keep the previous result visible until START commits the selected profile.
            if (Phase == MatchPhase.Won || Phase == MatchPhase.Lost)
                _match = new PunchingBallMatch(_rules);

            WaitingForArm = true;
            Notify();
        }

        /// <summary>The bag is in front. This is the active round.</summary>
        public void ArmIsOut()
        {
            WaitingForArm = false;
            if (!IsPlaying)
                StartMatch();
            else
                Notify();
        }

        public override void StartMatch()
        {
            _match.Start();
            Notify();
        }

        public bool TryRegisterPunch(float impactSpeed) => Apply(() => _match.TryRegisterPunch(impactSpeed));

        public override void Restart()
        {
            WaitingForArm = false;
            _match = new PunchingBallMatch(_rules);
            _match.Restart();
            Notify();
        }
    }
}
