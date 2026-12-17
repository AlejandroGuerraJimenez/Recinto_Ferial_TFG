using Fairground.Core.Attractions;
using Fairground.Model;
using TMPro;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Result, record, and a line when the record was beaten. One banner per finish.
    /// </summary>
    public sealed class MatchResultBanner : MonoBehaviour
    {
        static MatchResultBanner _active;

        TextMeshPro _label;

        public static void Show(AttractionId attraction, ProgressNotice notice, bool won)
        {
            if (!notice.Announce || !notice.HasRecord)
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            if (_active == null)
            {
                var root = new GameObject("MatchResult");
                _active = root.AddComponent<MatchResultBanner>();
                var textObject = new GameObject("Text");
                textObject.transform.SetParent(root.transform, false);
                _active._label = textObject.AddComponent<TextMeshPro>();
                _active._label.font = TmpFontResolver.Font();
                _active._label.alignment = TextAlignmentOptions.Center;
                _active._label.color = Color.white;
                _active._label.fontSize = 0.35f;
                _active._label.rectTransform.sizeDelta = new Vector2(0.9f, 0.55f);
            }

            string recordLine = notice.NewRecord
                ? "Récord " + notice.Record + "\n¡Nuevo récord!"
                : "Récord " + notice.Record;
            _active._label.text = AttractionCatalog.DisplayName(attraction)
                + "\n" + (won ? "Ganaste" : "Fin de la partida")
                + "\n" + notice.Score
                + "\n" + recordLine;

            Transform eyes = camera.transform;
            Vector3 forward = eyes.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 position = eyes.position + forward * 1.15f - Vector3.up * 0.05f;
            _active.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
            _active.gameObject.SetActive(true);
        }

        public static void Hide()
        {
            if (_active != null)
                _active.gameObject.SetActive(false);
        }
    }
}
