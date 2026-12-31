using System;
using Fairground.Core.Attractions;
using Fairground.Model;
using Fairground.Model.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Writes a finished round once. Leaving while the round is still open writes nothing.
    /// The mode is the one captured when the round opened, even if the panel moves later.
    /// A second notice for that same finish is a duplicate; the next round is a new match.
    /// </summary>
    public sealed class MatchProgressWatch : MonoBehaviour
    {
        AttractionId _attraction;
        Func<MatchPhase> _phase;
        Func<int> _score;
        bool _roundOpen;
        bool _reported;
        bool _wasPlaying;
        AttractionDifficulty _locked = AttractionDifficulty.Easy;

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
                if (!_wasPlaying)
                {
                    Capture();
                    FairFeedback.Play(FairCue.Start);
                    _roundOpen = true;
                    _reported = false;
                }

                _wasPlaying = true;
                return;
            }

            _wasPlaying = false;
            if (!_roundOpen || _reported)
                return;

            if (phase != MatchPhase.Won && phase != MatchPhase.Lost)
                return;

            _reported = true;
            FairFeedback.Play(phase == MatchPhase.Won ? FairCue.Win : FairCue.End);
            _roundOpen = false;
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null)
                return;

            ProgressNotice notice = visit.Progress.RecordMatch(
                _attraction,
                _locked,
                phase == MatchPhase.Won,
                _score());
            visit.EndRound();
            FairgroundProgressStore.Save(visit.Progress);
            string sentence = ProgressNoticeText.From(notice);
            if (!string.IsNullOrEmpty(sentence))
                PlaneDetectionStatusView.Transition(sentence, 4f);
        }

        void Capture()
        {
            if (!FairgroundVisit.TryReceive(out FairgroundVisitState visit) || visit == null)
            {
                _locked = AttractionDifficulty.Easy;
                return;
            }

            visit.Progress.OpenRound();
            _locked = visit.RoundOpen && visit.LockedDifficulty == AttractionDifficulty.Hard
                ? AttractionDifficulty.Hard
                : AttractionDifficulty.Easy;
        }
    }
}
