using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.Model.Attractions.DuckFishing;

namespace Fairground.ViewModel.Attractions.DuckFishing
{
    /// <summary>
    /// Timed duck round. The score is how many ducks have been pulled out.
    /// </summary>
    public sealed class DuckFishingViewModel : BoothMatchViewModel
    {
        static readonly DuckFishingRules Default = new DuckFishingRules();

        DuckFishingMatch _match;
        DuckFishingRules _rules;
        int _shownSeconds;

        public DuckFishingViewModel()
            : this(Default)
        {
        }

        public DuckFishingViewModel(DuckFishingRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _match = new DuckFishingMatch(_rules);
        }

        public DuckFishingViewModel(int roundSeconds, int duckCount)
            : this(new DuckFishingRules(roundSeconds, duckCount))
        {
        }

        public AttractionId AttractionId => AttractionId.DuckFishing;
        public MatchPhase Phase => _match.Phase;
        public int Score => _match.Score;
        public int DucksCaught => _match.DucksCaught;
        public int DuckCount => _match.DuckCount;
        public int SecondsLeft => (int)Math.Ceiling(_match.SecondsRemaining);
        public float SpeedScale => _rules.SpeedScale;
        public DuckMotionProfile Motion => DuckMotionBalance.ForSpeedScale(SpeedScale);
        public bool IsPlaying => Phase == MatchPhase.Playing;
        public bool CanFish => IsPlaying;

        public void LoadProfile(AttractionDifficulty difficulty)
        {
            if (IsPlaying)
                return;

            DuckFishingProfile profile = DuckFishingBalance.Profile(difficulty);
            _rules = new DuckFishingRules(profile.RoundSeconds, DuckFishingBalance.DuckCount, profile.SpeedScale);
            if (Phase == MatchPhase.Won || Phase == MatchPhase.Lost)
                return;

            _match = new DuckFishingMatch(_rules);
            _shownSeconds = SecondsLeft;
            Notify();
        }

        public override void StartMatch()
        {
            _match.Start();
            _shownSeconds = SecondsLeft;
            Notify();
        }

        public override void Restart()
        {
            _match = new DuckFishingMatch(_rules);
            _match.Restart();
            _shownSeconds = SecondsLeft;
            Notify();
        }

        public bool TryRegisterCatch() => Apply(_match.TryRegisterCatch);

        public void Tick(float deltaSeconds)
        {
            if (!IsPlaying)
                return;

            _match.Tick(deltaSeconds);
            if (!IsPlaying || SecondsLeft != _shownSeconds)
            {
                _shownSeconds = SecondsLeft;
                Notify();
            }
        }
    }
}
