using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;
using Fairground.ViewModel;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Shared booth session: result-card callbacks, difficulty preview, hard unlock and leave.
    /// Each host keeps its own match rules. The ferris wheel and the workshop stay out.
    /// </summary>
    public sealed class BoothMatchSession
    {
        AttractionDifficulty _shown = AttractionDifficulty.Easy;
        bool _primed;

        public void Bind(
            MonoBehaviour host,
            AttractionId attraction,
            Func<MatchPhase> phase,
            Func<int> score,
            Action retry,
            Action leave,
            Action playHard)
        {
            MatchResultBanner.BindChoices(retry, leave, playHard);
            MatchProgressWatch.Attach(host, attraction, phase, score);
        }

        public void PrepareRound(Action<AttractionDifficulty> loadProfile)
        {
            AttractionDifficulty mode = RoundStart.Lock();
            loadProfile(mode);
            _shown = mode;
            _primed = true;
        }

        public bool TryPreview(MatchPhase phase, Action<AttractionDifficulty> loadProfile)
        {
            if (phase != MatchPhase.NotStarted)
                return false;

            AttractionDifficulty mode = _shown;
            if (RoundStart.TryPreview(out AttractionDifficulty selected))
                mode = selected;

            if (_primed && mode == _shown)
                return false;

            loadProfile(mode);
            _shown = mode;
            _primed = true;
            return true;
        }

        public static void PlayHard(Action pressStart)
        {
            if (FairgroundVisit.TryReceive(out FairgroundVisitState visit) && visit != null)
                visit.SetDifficulty(AttractionDifficulty.Hard);

            pressStart();
        }

        public static void Leave()
        {
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            AttractionExit.ReturnToFairground(visit);
        }
    }
}
