using System.Collections.Generic;
using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Entry card laid flat above one parcel, same facing as the name label.
    /// The lay-flat rotation points local +Z down, so the button sits on local -Z,
    /// the side a reader sees when looking down at the map. Glyphs yaw 180 so that
    /// readable face points up instead of into the board.
    /// </summary>
    sealed class EntryPopup : MonoBehaviour
    {
        const float CardScale = 0.24f;
        const float CardLift = 0.95f;
        const float AimScale = 1.1f;

        static readonly Color EnterColor = new Color(0.18f, 0.45f, 0.72f, 1f);
        static readonly Color BoardColor = new Color(0.08f, 0.1f, 0.16f, 1f);

        readonly List<Material> _fontMaterials = new List<Material>();

        Transform _button;
        Vector3 _buttonScale;
        TextMeshPro _title;
        TextMeshPro _body;
        AttractionId _attraction;

        public static EntryPopup Create(Transform pad, float modelTop, AttractionId attractionId)
        {
            var root = new GameObject("EntryPopup");
            root.transform.SetParent(pad, false);
            var popup = root.AddComponent<EntryPopup>();
            popup._attraction = attractionId;
            popup.Build(modelTop);
            root.SetActive(false);
            return popup;
        }

        public void SetClearance(float x, float z)
        {
            transform.localPosition = new Vector3(x, 0f, z);
        }

        public void Show(bool aimedAtButton)
        {
            Refresh();
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            if (_button == null)
                return;

            _button.localScale = aimedAtButton ? _buttonScale * AimScale : _buttonScale;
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
            _title = Label(card.transform, "Title", new Vector3(0f, 1.85f, -0.22f), new Vector2(4.4f, 0.9f), EntryCardText.Title(_attraction));
            _body = Label(card.transform, "Body", new Vector3(0f, 0.45f, -0.22f), new Vector2(4.2f, 2.2f), "");
            Button(card.transform);
            Bridge(modelTop, cardY);
            Refresh();
        }

        void Refresh()
        {
            if (_title != null)
                _title.text = EntryCardText.Title(_attraction);

            if (_body == null)
                return;

            FairgroundVisit.TryReceive(out var visit);
            _body.text = EntryCardText.Body(_attraction, visit != null ? visit.Progress : null);
        }

        static void Board(Transform card)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(card, false);
            board.transform.localScale = new Vector3(4.6f, 5.2f, 0.08f);
            PrimitiveMaterialApplier.Apply(board, BoardColor);
        }

        void Button(Transform card)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Enter";
            button.transform.SetParent(card, false);
            button.transform.localPosition = new Vector3(0f, -1.55f, -0.16f);
            button.transform.localScale = new Vector3(2.8f, 1.35f, 0.2f);
            PrimitiveMaterialApplier.Apply(button, EnterColor);
            button.AddComponent<EntryButton>();
            _button = button.transform;
            _buttonScale = _button.localScale;
            Label(card, "EnterLabel", _button.localPosition + new Vector3(0f, 0f, -0.22f), new Vector2(2.5f, 1.1f), "Entrar");
        }

        TextMeshPro Label(Transform parent, string name, Vector3 localPosition, Vector2 size, string value)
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
            return text;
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
    }

    /// <summary>
    /// Collider marker for the entry button. The parcel that owns it is the attraction.
    /// </summary>
    sealed class EntryButton : MonoBehaviour
    {
    }
}
