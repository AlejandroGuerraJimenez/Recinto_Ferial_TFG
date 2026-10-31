using TMPro;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall
{
    /// <summary>
    /// Cabinet readouts: last punch, score needed to win, and the best of the match.
    /// </summary>
    public sealed class PunchScoreScreenView : MonoBehaviour
    {
        [SerializeField] TextMeshPro score;
        [SerializeField] TextMeshPro target;
        [SerializeField] TextMeshPro best;

        public void Assign(TextMeshPro scoreLabel, TextMeshPro targetLabel, TextMeshPro bestLabel)
        {
            score = scoreLabel;
            target = targetLabel;
            best = bestLabel;
            Show(0);
            ShowBest(0);
        }

        public void Show(int value) => Write(score, value);

        public void ShowTarget(int value) => Write(target, value);

        public void ShowBest(int value) => Write(best, value);

        static void Write(TextMeshPro label, int value)
        {
            if (label == null)
                return;

            if (value < 0)
                value = 0;
            if (value > 999)
                value = 999;

            label.text = value.ToString("000");
        }
    }
}
