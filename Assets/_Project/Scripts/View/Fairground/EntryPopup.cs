using System.Collections.Generic;
using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Upright entry card above one parcel. The pad scales the miniature, so this card
    /// keeps a world size and faces the headset.
    /// </summary>
    sealed class EntryPopup : MonoBehaviour
    {
        const float CardWidth = 0.48f;
        const float CardHeight = 0.40f;
        const float CardLift = 0.22f;
        const float AimScale = 1.08f;

        static readonly Color EnterColor = new Color(0.18f, 0.45f, 0.72f, 1f);
        static readonly Color BoardColor = new Color(0.08f, 0.1f, 0.16f, 1f);

        readonly List<Material> _fontMaterials = new List<Material>();

        Transform _card;
        Transform _bridge;
        Transform _button;
        Vector3 _buttonScale;
        TextMeshPro _title;
        TextMeshPro _body;
        AttractionId _attraction;
        float _modelTop;
        string _shownTitle;
        string _shownBody;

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

            FaceHeadset();
            if (_button == null)
                return;

            _button.localScale = aimedAtButton ? _buttonScale * AimScale : _buttonScale;
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            FaceHeadset();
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
            _modelTop = modelTop;
            var card = new GameObject("Card");
            card.transform.SetParent(transform, false);
            _card = card.transform;

            Board(card.transform);
            _title = Label(card.transform, "Title", new Vector3(0f, 0.12f, -0.012f), new Vector2(0.42f, 0.08f), EntryCardText.Title(_attraction));
            _body = Label(card.transform, "Body", new Vector3(0f, 0.01f, -0.012f), new Vector2(0.42f, 0.16f), "");
            Button(card.transform);
            Bridge();
            Refresh();
            FaceHeadset();
        }

        void FaceHeadset()
        {
            if (_card == null)
                return;

            float padScale = transform.parent != null ? Mathf.Abs(transform.parent.localScale.x) : 1f;
            if (padScale < 0.0001f)
                padScale = 1f;

            transform.localScale = Vector3.one;
            _card.localScale = Vector3.one / padScale;
            _card.localPosition = new Vector3(0f, _modelTop + CardLift / padScale, 0f);
            FitBridge(padScale);

            Camera camera = QuestUiAim.MainCamera;
            if (camera == null)
            {
                _card.localRotation = Quaternion.identity;
                return;
            }

            Vector3 away = _card.position - camera.transform.position;
            if (away.sqrMagnitude < 0.0001f)
                return;

            _card.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        void Refresh()
        {
            if (_title != null)
            {
                string title = EntryCardText.Title(_attraction);
                if (_shownTitle != title)
                {
                    _title.text = title;
                    _shownTitle = title;
                }
            }

            if (_body == null)
                return;

            FairgroundVisit.TryReceive(out var visit);
            string body = EntryCardText.Body(_attraction, visit != null ? visit.Progress : null);
            if (_shownBody == body)
                return;

            _body.text = body;
            _shownBody = body;
        }

        static void Board(Transform card)
        {
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(card, false);
            board.transform.localScale = new Vector3(CardWidth, CardHeight, 0.012f);
            PrimitiveMaterialApplier.Apply(board, BoardColor);
        }

        void Button(Transform card)
        {
            var button = GameObject.CreatePrimitive(PrimitiveType.Cube);
            button.name = "Enter";
            button.transform.SetParent(card, false);
            button.transform.localPosition = new Vector3(0f, -0.13f, -0.014f);
            button.transform.localScale = new Vector3(0.28f, 0.09f, 0.02f);
            PrimitiveMaterialApplier.Apply(button, EnterColor);
            button.AddComponent<EntryButton>();
            _button = button.transform;
            _buttonScale = _button.localScale;
            Label(card, "EnterLabel", _button.localPosition + new Vector3(0f, 0f, -0.016f), new Vector2(0.24f, 0.07f), "Entrar");
        }

        TextMeshPro Label(Transform parent, string name, Vector3 localPosition, Vector2 size, string value)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.outlineWidth = 0.2f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.04f;
            text.fontSizeMax = 0.18f;
            _fontMaterials.Add(text.fontMaterial);
            return text;
        }

        void Bridge()
        {
            var bridge = new GameObject("HoverBridge");
            bridge.transform.SetParent(transform, false);
            bridge.AddComponent<BoxCollider>();
            bridge.AddComponent<HoverBridge>();
            _bridge = bridge.transform;
            FitBridge(1f);
        }

        void FitBridge(float padScale)
        {
            if (_bridge == null)
                return;

            var box = _bridge.GetComponent<BoxCollider>();
            if (box == null)
                return;

            float height = _modelTop + (CardLift + CardHeight) / padScale;
            float width = 0.55f / padScale;
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(width, height, width);
        }
    }

    // The invisible bridge keeps a card open while crossing the gap to its button.
    sealed class HoverBridge : MonoBehaviour { }

    sealed class EntryButton : MonoBehaviour
    {
    }
}
