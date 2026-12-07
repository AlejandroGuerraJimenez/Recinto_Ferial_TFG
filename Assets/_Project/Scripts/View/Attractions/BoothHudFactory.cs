using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// World-space HUD canvas. Line count and world position come from the attraction.
    /// </summary>
    public sealed class BoothHudStyle
    {
        public float WorldScale = 0.0025f;
        public float FontSize = 48f;
        public float FontSizeMin = 48f;
        public float LineStep = 80f;
        public float LabelWidth = 700f;
        public float LabelHeight = 70f;
        public float CanvasWidth = 800f;
        public bool AutoSize;
        public bool Bold;

        /// <summary>Shows every line in capitals, as an LED scoreboard does. The ViewModel's text is not touched.</summary>
        public bool UpperCase;

        public Color Color = Color.white;

        /// <summary>Paints the first line in <see cref="Accent"/>: the score on a scoreboard.</summary>
        public bool AccentFirstLine;

        public Color Accent = Color.yellow;
    }

    public sealed class BoothHudFactory
    {
        public BoothHudView Create(Vector3 worldPosition, string[] initialLines, BoothHudStyle style = null)
        {
            BoothHudStyle metrics = style ?? new BoothHudStyle();
            string[] lines = initialLines ?? System.Array.Empty<string>();
            var canvasGo = CreateCanvas(worldPosition, lines.Length, metrics);
            var labels = new TextMeshProUGUI[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                float y = ((lines.Length - 1) * 0.5f - i) * metrics.LineStep;
                labels[i] = CreateLabel(canvasGo.transform, "Line" + i, new Vector2(0f, y), lines[i], metrics, i);
            }

            var hud = canvasGo.AddComponent<BoothHudView>();
            hud.AssignLines(labels);
            return hud;
        }

        static GameObject CreateCanvas(Vector3 worldPosition, int lineCount, BoothHudStyle style)
        {
            var canvasGo = new GameObject("HUD");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.AddComponent<CanvasScaler>();

            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(style.CanvasWidth, style.LineStep * (lineCount + 1));
            canvasGo.transform.position = worldPosition;
            canvasGo.transform.rotation = Quaternion.identity;
            canvasGo.transform.localScale = Vector3.one * style.WorldScale;
            return canvasGo;
        }

        static TextMeshProUGUI CreateLabel(
            Transform parent,
            string name,
            Vector2 position,
            string value,
            BoothHudStyle style,
            int index)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = TmpFontResolver.Font();
            text.fontSize = style.FontSize;
            FontStyles fontStyle = style.Bold ? FontStyles.Bold : FontStyles.Normal;
            if (style.UpperCase)
                fontStyle |= FontStyles.UpperCase;

            text.fontStyle = fontStyle;
            text.alignment = TextAlignmentOptions.Center;
            text.color = style.AccentFirstLine && index == 0 ? style.Accent : style.Color;
            text.text = value;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            if (style.AutoSize)
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = style.FontSizeMin;
                text.fontSizeMax = style.FontSize;
            }

            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(style.LabelWidth, style.LabelHeight);
            rect.anchoredPosition = position;
            return text;
        }
    }
}
