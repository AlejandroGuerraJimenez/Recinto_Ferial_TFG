using Fairground.Core.Attractions;
using Fairground.View.Attractions;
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
        const float CardWidth = 0.52f;
        const float CardHeight = 0.44f;
        const float CardLift = 0.22f;
        const float AimScale = 1.08f;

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
            HudSignPanel.SetAimed(_button, aimedAtButton);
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

        void Build(float modelTop)
        {
            _modelTop = modelTop;
            var card = new GameObject("Card");
            card.transform.SetParent(transform, false);
            _card = card.transform;

            Board(card.transform);
            _title = HudSignPanel.Caption(
                card.transform,
                EntryCardText.Title(_attraction),
                new Vector2(0.46f, 0.09f),
                0.055f,
                0.12f,
                Color.white,
                new Vector3(0f, 0.12f, 0f));
            _title.gameObject.name = "Title";
            _body = HudSignPanel.Caption(
                card.transform,
                "",
                new Vector2(0.46f, 0.18f),
                0.045f,
                0.09f,
                Color.white,
                new Vector3(0f, 0.01f, 0f));
            _body.gameObject.name = "Body";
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
            HudSignPanel.Create(card, new Vector2(CardWidth, CardHeight), "Board", false);
        }

        void Button(Transform card)
        {
            Transform button = HudSignPanel.CreateButton(card, new Vector2(0.30f, 0.10f), "Enter");
            button.localPosition = new Vector3(0f, -0.14f, -0.014f);
            button.gameObject.AddComponent<EntryButton>();
            _button = button;
            _buttonScale = _button.localScale;
            HudSignPanel.CaptionOnSign(button, "Entrar", 0.05f, 0.09f);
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
