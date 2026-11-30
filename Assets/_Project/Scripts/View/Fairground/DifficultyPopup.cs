using System.Collections.Generic;
using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Difficulty card laid flat above one parcel, same facing as the name label.
    /// The lay-flat rotation points local +Z down, so the buttons sit on local -Z,
    /// the side a reader sees when looking down at the map. Glyphs yaw 180 so that
    /// readable face points up instead of into the board.
    /// </summary>
    sealed class DifficultyPopup : MonoBehaviour
    {
        const float CardScale = 0.24f;
        const float CardLift = 0.95f;
        const float AimScale = 1.1f;

        static readonly Color EasyColor = new Color(0.18f, 0.55f, 0.28f, 1f);
        static readonly Color MediumColor = new Color(0.85f, 0.62f, 0.16f, 1f);
        static readonly Color HardColor = new Color(0.62f, 0.18f, 0.18f, 1f);
        static readonly Color BoardColor = new Color(0.08f, 0.1f, 0.16f, 1f);

        readonly List<Material> _fontMaterials = new List<Material>();
        readonly List<Choice> _choices = new List<Choice>();

        public static DifficultyPopup Create(Transform pad, float modelTop)
        {
            var root = new GameObject("DifficultyPopup");
            root.transform.SetParent(pad, false);
            var popup = root.AddComponent<DifficultyPopup>();
            popup.Build(modelTop);
            root.SetActive(false);
            return popup;
        }

        public void Show(AttractionDifficulty aimed)
        {
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            for (var i = 0; i < _choices.Count; i++)
            {
                var choice = _choices[i];
                bool on = choice.Difficulty == aimed;
                choice.Root.localScale = on ? choice.RestScale * AimScale : choice.RestScale;
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            for (var i = 0; i < _fontMaterials.Count; i++)
            {
                if (_fontMaterials[i] != null)
                    Destroy(_fontMaterials[i]);
            }
        }

        void Build(float modelTop)
        {
            float cardY = modelTop + CardLift;
            var card = new GameObject("Card");
            card.transform.SetParent(transform, false);
            card.transform.localPosition = new Vector3(0f, cardY, 0f);
            card.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            card.transform.localScale = Vector3.one * CardScale;

            Board(card.transform);
            Label(card.transform, "Title", new Vector3(0f, 1.2f, -0.22f), new Vector2(8f, 1.15f), "Dificultad");
            Button(card.transform, "Easy", "Fácil", new Vector3(-3.05f, -0.85f, -0.16f), EasyColor, AttractionDifficulty.Easy);
            Button(card.transform, "Medium", "Media", new Vector3(0f, -0.85f, -0.16f), MediumColor, AttractionDifficulty.Medium);
            Button(card.transform, "Hard", "Difícil", new Vector3(3.05f, -0.85f, -0.16f), HardColor, AttractionDifficulty.Hard);
            Bridge(modelTop, cardY);
        }

        static void Board(Transform card)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(card, false);
            board.transform.localScale = new Vector3(9.2f, 4.3f, 0.08f);
            PrimitiveMaterialApplier.Apply(board, BoardColor);
        }

        void Button(Transform card, string name, string caption, Vector3 localPosition, Color color, AttractionDifficulty difficulty)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = name;
            button.transform.SetParent(card, false);
            button.transform.localPosition = localPosition;
            button.transform.localScale = new Vector3(2.7f, 1.55f, 0.2f);
            PrimitiveMaterialApplier.Apply(button, color);
            var pick = button.AddComponent<DifficultyButton>();
            pick.Difficulty = difficulty;
            _choices.Add(new Choice(button.transform, button.transform.localScale, difficulty));
            Label(card, name + "Label", localPosition + new Vector3(0f, 0f, -0.22f), new Vector2(2.5f, 1.2f), caption);
        }

        void Label(Transform parent, string name, Vector3 localPosition, Vector2 size, string value)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.4f;
            text.fontSizeMax = 3.2f;
            _fontMaterials.Add(text.fontMaterial);
        }

        void Bridge(float modelTop, float cardY)
        {
            float top = cardY - 0.05f;
            if (top <= modelTop)
                return;

            var bridge = new GameObject("HoverBridge");
            bridge.transform.SetParent(transform, false);
            var box = bridge.AddComponent<BoxCollider>();
            float height = top - modelTop;
            box.center = new Vector3(0f, modelTop + height * 0.5f, 0f);
            box.size = new Vector3(0.85f, height, 0.85f);
        }

        sealed class Choice
        {
            public Choice(Transform root, Vector3 restScale, AttractionDifficulty difficulty)
            {
                Root = root;
                RestScale = restScale;
                Difficulty = difficulty;
            }

            public Transform Root { get; }

            public Vector3 RestScale { get; }

            public AttractionDifficulty Difficulty { get; }
        }
    }

    /// <summary>
    /// Collider marker for one difficulty button. The parcel that owns it is the attraction.
    /// </summary>
    sealed class DifficultyButton : MonoBehaviour
    {
        public AttractionDifficulty Difficulty;
    }
}
