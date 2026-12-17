using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Fairground.Core.Attractions;

namespace Fairground.Model
{
    /// <summary>
    /// Text form of <see cref="FairgroundProgress"/>. The floor of the room is not in it.
    /// A missing mode is "Sin jugar". A stored zero is a finished round.
    /// </summary>
    public static class ProgressCodec
    {
        public static string Encode(FairgroundProgress progress)
        {
            var marks = new List<ProgressMark>();
            var explored = new List<AttractionId>();
            progress.Export(marks, explored);

            var builder = new StringBuilder();
            builder.Append("v1\n");
            builder.Append(progress.CelebrationPlayed ? "C 1\n" : "C 0\n");
            for (int i = 0; i < marks.Count; i++)
            {
                ProgressMark mark = marks[i];
                builder.Append("M ");
                builder.Append((int)mark.Attraction);
                builder.Append(' ');
                builder.Append((int)mark.Difficulty);
                builder.Append(' ');
                builder.Append(mark.Score);
                builder.Append(' ');
                builder.Append(mark.Won ? '1' : '0');
                builder.Append('\n');
            }

            for (int i = 0; i < explored.Count; i++)
            {
                builder.Append("E ");
                builder.Append((int)explored[i]);
                builder.Append('\n');
            }

            return builder.ToString();
        }

        public static void Decode(string text, FairgroundProgress progress)
        {
            var marks = new List<ProgressMark>();
            var explored = new List<AttractionId>();
            bool celebrated = false;
            if (!string.IsNullOrEmpty(text))
            {
                string[] lines = text.Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.Length == 0 || line == "v1")
                        continue;

                    string[] parts = line.Split(' ');
                    if (parts.Length == 2 && parts[0] == "C")
                    {
                        celebrated = parts[1] == "1";
                        continue;
                    }

                    if (parts.Length == 2 && parts[0] == "E" && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int exploredId))
                    {
                        explored.Add((AttractionId)exploredId);
                        continue;
                    }

                    if (parts.Length == 5
                        && parts[0] == "M"
                        && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int attraction)
                        && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int difficulty)
                        && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int score))
                    {
                        marks.Add(new ProgressMark
                        {
                            Attraction = (AttractionId)attraction,
                            Difficulty = (AttractionDifficulty)difficulty,
                            Score = score,
                            Won = parts[4] == "1",
                        });
                    }
                }
            }

            progress.CopyFrom(marks, explored, celebrated);
        }
    }
}
