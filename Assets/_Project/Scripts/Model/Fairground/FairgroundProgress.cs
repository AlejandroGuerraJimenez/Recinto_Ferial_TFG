using System;
using System.Collections.Generic;
using Fairground.Core.Attractions;

namespace Fairground.Model
{
    /// <summary>
    /// What one finished visit changed. A repeat of the same finish does not raise the
    /// record, add a destination, or ask for another banner.
    /// </summary>
    public readonly struct ProgressNotice
    {
        public ProgressNotice(
            bool accepted,
            bool repeat,
            bool newRecord,
            bool firstVisit,
            bool unlockedHard,
            bool mapJustCompleted,
            int score,
            bool hasRecord,
            int record)
        {
            Accepted = accepted;
            Repeat = repeat;
            NewRecord = newRecord;
            FirstVisit = firstVisit;
            UnlockedHard = unlockedHard;
            MapJustCompleted = mapJustCompleted;
            Score = score;
            HasRecord = hasRecord;
            Record = record;
        }

        public static ProgressNotice Ignored => new ProgressNotice(
            false, false, false, false, false, false, 0, false, 0);

        public bool Accepted { get; }
        public bool Repeat { get; }
        public bool NewRecord { get; }
        public bool FirstVisit { get; }
        public bool UnlockedHard { get; }
        public bool MapJustCompleted { get; }
        public int Score { get; }
        public bool HasRecord { get; }
        public int Record { get; }

        /// <summary>The end banner. A duplicate finish notification stays quiet.</summary>
        public bool Announce => Accepted && !Repeat;
    }

    public struct ProgressMark
    {
        public AttractionId Attraction;
        public AttractionDifficulty Difficulty;
        public int Score;
        public bool Won;
    }

    /// <summary>
    /// Records, easy-win unlocks and explored destinations. Fair points are rebuilt from the
    /// records, so a worse replay cannot lower them and a repeated visit cannot add a city.
    /// </summary>
    public sealed class FairgroundProgress
    {
        readonly struct ModeKey : IEquatable<ModeKey>
        {
            public readonly AttractionId Attraction;
            public readonly AttractionDifficulty Difficulty;

            public ModeKey(AttractionId attraction, AttractionDifficulty difficulty)
            {
                Attraction = attraction;
                Difficulty = difficulty;
            }

            public bool Equals(ModeKey other)
            {
                return Attraction == other.Attraction && Difficulty == other.Difficulty;
            }

            public override bool Equals(object obj)
            {
                return obj is ModeKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((int)Attraction * 397) ^ (int)Difficulty;
                }
            }
        }

        struct Mark
        {
            public int Score;
            public bool Won;
        }

        readonly Dictionary<ModeKey, Mark> _marks = new Dictionary<ModeKey, Mark>();
        readonly HashSet<AttractionId> _explored = new HashSet<AttractionId>();
        bool _celebrated;

        /// <summary>Disk was already applied to this instance. A later load must not replace the visit.</summary>
        public bool Restored { get; private set; }

        public void MarkRestored() => Restored = true;

        public int DestinationCount => AttractionCatalog.Playable.Length;

        public int ExploredCount => _explored.Count;

        public bool MapComplete => DestinationCount > 0 && ExploredCount >= DestinationCount;

        public bool CelebrationPlayed => _celebrated;

        public int FairPoints => SumFairPoints();

        public bool IsExplored(AttractionId attractionId)
        {
            return _explored.Contains(attractionId);
        }

        public bool IsHardUnlocked(AttractionId attractionId)
        {
            if (!AttractionPlaces.KeepsScore(attractionId))
                return false;

            return _marks.TryGetValue(new ModeKey(attractionId, AttractionDifficulty.Easy), out Mark mark) && mark.Won;
        }

        public bool TryGetRecord(AttractionId attractionId, AttractionDifficulty difficulty, out int score)
        {
            if (_marks.TryGetValue(new ModeKey(attractionId, difficulty), out Mark mark))
            {
                score = mark.Score;
                return true;
            }

            score = 0;
            return false;
        }

        /// <summary>Leaving mid-round writes nothing.</summary>
        public ProgressNotice NoteAbandon()
        {
            return ProgressNotice.Ignored;
        }

        public ProgressNotice RecordMatch(AttractionId attractionId, AttractionDifficulty difficulty, bool won, int score)
        {
            if (!AttractionPlaces.KeepsScore(attractionId))
                return ProgressNotice.Ignored;

            if (difficulty != AttractionDifficulty.Easy && difficulty != AttractionDifficulty.Hard)
                return ProgressNotice.Ignored;

            if (difficulty == AttractionDifficulty.Hard && !IsHardUnlocked(attractionId))
                return ProgressNotice.Ignored;

            var key = new ModeKey(attractionId, difficulty);
            bool had = _marks.TryGetValue(key, out Mark previous);
            bool newRecord = had && score > previous.Score;
            bool firstMark = !had;
            int stored = had ? previous.Score : score;
            if (!had || score > previous.Score)
                stored = score;

            bool wonNow = (had && previous.Won) || won;
            bool wasUnlocked = IsHardUnlocked(attractionId);
            _marks[key] = new Mark { Score = stored, Won = wonNow };

            bool firstVisit = _explored.Add(attractionId);
            bool unlockedHard = !wasUnlocked && IsHardUnlocked(attractionId);
            bool repeat = had && score <= previous.Score && !unlockedHard && !firstVisit;
            bool mapJustCompleted = firstVisit && MapComplete;

            return new ProgressNotice(
                true,
                repeat,
                newRecord,
                firstVisit,
                unlockedHard,
                mapJustCompleted,
                score,
                true,
                stored);
        }

        public ProgressNotice RecordRide(AttractionId attractionId)
        {
            if (!AttractionPlaces.IsRide(attractionId))
                return ProgressNotice.Ignored;

            bool firstVisit = _explored.Add(attractionId);
            return new ProgressNotice(
                true,
                !firstVisit,
                false,
                firstVisit,
                false,
                firstVisit && MapComplete,
                0,
                false,
                0);
        }

        public bool TryBeginCelebration()
        {
            if (!MapComplete || _celebrated)
                return false;

            _celebrated = true;
            return true;
        }

        public void CopyFrom(IReadOnlyList<ProgressMark> marks, IReadOnlyList<AttractionId> explored, bool celebrated)
        {
            _marks.Clear();
            _explored.Clear();
            _celebrated = celebrated;

            if (marks != null)
            {
                for (int i = 0; i < marks.Count; i++)
                {
                    ProgressMark mark = marks[i];
                    if (!AttractionPlaces.KeepsScore(mark.Attraction))
                        continue;
                    if (mark.Difficulty != AttractionDifficulty.Easy && mark.Difficulty != AttractionDifficulty.Hard)
                        continue;

                    _marks[new ModeKey(mark.Attraction, mark.Difficulty)] = new Mark
                    {
                        Score = mark.Score,
                        Won = mark.Won,
                    };
                }
            }

            if (explored != null)
            {
                for (int i = 0; i < explored.Count; i++)
                {
                    if (explored[i] != AttractionId.None)
                        _explored.Add(explored[i]);
                }
            }
        }

        public void Export(List<ProgressMark> marks, List<AttractionId> explored)
        {
            marks.Clear();
            explored.Clear();
            foreach (KeyValuePair<ModeKey, Mark> pair in _marks)
            {
                marks.Add(new ProgressMark
                {
                    Attraction = pair.Key.Attraction,
                    Difficulty = pair.Key.Difficulty,
                    Score = pair.Value.Score,
                    Won = pair.Value.Won,
                });
            }

            foreach (AttractionId id in _explored)
                explored.Add(id);
        }

        int SumFairPoints()
        {
            int sum = 0;
            AttractionDescriptor[] playable = AttractionCatalog.Playable;
            for (int i = 0; i < playable.Length; i++)
            {
                AttractionId id = playable[i].Id;
                if (!AttractionPlaces.KeepsScore(id))
                    continue;

                sum += ModePoints(id, AttractionDifficulty.Easy);
                if (IsHardUnlocked(id))
                    sum += ModePoints(id, AttractionDifficulty.Hard);
            }

            return sum;
        }

        int ModePoints(AttractionId attractionId, AttractionDifficulty difficulty)
        {
            if (!TryGetRecord(attractionId, difficulty, out int record))
                return 0;

            return FairScore.Contribution(
                record,
                FairScore.Reference(attractionId, difficulty),
                FairScore.Weight(difficulty));
        }
    }
}
