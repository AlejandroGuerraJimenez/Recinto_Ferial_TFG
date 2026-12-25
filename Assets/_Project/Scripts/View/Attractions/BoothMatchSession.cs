using System;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Previews the selected difficulty and locks it when a round starts.
    /// Each host keeps its own match rules. The ferris wheel and the workshop stay out.
    /// </summary>
    public sealed class BoothMatchSession
    {
        AttractionDifficulty _shown = AttractionDifficulty.Easy;
        bool _primed;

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
    }
}
