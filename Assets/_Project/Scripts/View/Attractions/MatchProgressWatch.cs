using System;
using Fairground.Core.Attractions;
using Fairground.Model;
using Fairground.Model.Attractions;
using Fairground.ViewModel;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Writes a finished round once. Leaving while the round is still open writes nothing.
    /// A second notice for the same finish is ignored.
    /// </summary>
    public sealed class MatchProgressWatch : MonoBehaviour
    {
        AttractionId _attraction;
        Func<MatchPhase> _phase;
        Func<int> _score;
        bool _roundOpen;
        bool _reported;

        public static void Attach(MonoBehaviour host, AttractionId attraction, Func<MatchPhase> phase, Func<int> score)
        {
            if (host == null || phase == null || score == null)
                return;

            MatchProgressWatch watch = host.GetComponent<MatchProgressWatch>();
            if (watch == null)
                watch = host.gameObject.AddComponent<MatchProgressWatch>();
            watch._attraction = attraction;
            watch._phase = phase;
            watch._score = score;
        }

        void Update()
        {
            if (_phase == null)
                return;

            MatchPhase phase = _phase();
            if (phase == MatchPhase.Playing)
            {
                _roundOpen = true;
                _reported = false;
                MatchResultBanner.Hide();
                return;
            }

            if (!_roundOpen || _reported)
                return;

            if (phase != MatchPhase.Won && phase != MatchPhase.Lost)
                return;

            _reported = true;
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null)
                return;

            AttractionDifficulty mode = visit.PendingDifficulty == AttractionDifficulty.Hard
                ? AttractionDifficulty.Hard
                : AttractionDifficulty.Easy;
            if (mode == AttractionDifficulty.Hard && !visit.Progress.IsHardUnlocked(_attraction))
                mode = AttractionDifficulty.Easy;

            ProgressNotice notice = visit.Progress.RecordMatch(
                _attraction,
                mode,
                phase == MatchPhase.Won,
                _score());
            FairgroundProgressStore.Save(visit.Progress);
            if (notice.Announce)
                MatchResultBanner.Show(_attraction, notice, phase == MatchPhase.Won);
        }
    }
}
