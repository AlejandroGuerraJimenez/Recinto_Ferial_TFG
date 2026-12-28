using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.View.Attractions.FerrisWheel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Labels sit on the landmark. The reading card sits beside the rider.
    /// Only labels in front, and not stacked on a nearer one, stay visible.
    /// </summary>
    public sealed class LondonLandmarkGuide : MonoBehaviour
    {
        const float MaxDistanceMeters = 1500f;
        const float MinDot = 0.15f;
        const float Overlap = 0.08f;

        struct Pin
        {
            public LondonLandmark Landmark;
            public Transform Anchor;
            public BoxCollider Target;
            public TextMeshPro Label;
            public float Distance;
            public bool InFront;
            public Vector2 Viewport;
        }

        Pin[] _pins = System.Array.Empty<Pin>();
        Transform _reading;
        TextMeshPro _readingText;
        GameObject _toggle;
        Camera _headset;
        bool _hidden;
        internal bool LabelsHidden => _hidden;
        bool _readingOpen;
        InputAction _select;

        public static void Attach(Transform georeference, GameObject xrOrigin, double originLongitude, double originLatitude, double originHeight)
        {
            if (georeference == null)
                return;

            var root = new GameObject("LondonLandmarks");
            root.transform.SetParent(georeference, false);
            var guide = root.AddComponent<LondonLandmarkGuide>();
            guide._headset = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            guide.BuildPins(originLongitude, originLatitude, originHeight);
            guide.BuildReading(xrOrigin);
        }

        public static void FollowCabin(Transform cabin)
        {
            if (cabin == null)
                return;

            LondonLandmarkGuide guide = Object.FindAnyObjectByType<LondonLandmarkGuide>();
            if (guide == null)
                return;

            Camera eyes = guide._headset != null ? guide._headset : Camera.main;
            if (eyes != null) guide.PlaceControls(cabin, eyes, true);
        }

        void OnEnable()
        {
            _select = new InputAction("LandmarkSelect", InputActionType.Button);
            QuestSelect.AddTriggerBindings(_select);
            _select.AddBinding("<Mouse>/leftButton");
            _select.Enable();
        }

        void OnDisable()
        {
            _select?.Disable();
            _select?.Dispose();
            _select = null;
        }

        void LateUpdate()
        {
            Camera camera = _headset != null ? _headset : Camera.main;
            if (camera == null)
                return;

            Vector3 forward = camera.transform.forward;
            for (int i = 0; i < _pins.Length; i++)
            {
                Transform anchor = _pins[i].Anchor;
                Vector3 to = anchor.position - camera.transform.position;
                _pins[i].Distance = to.magnitude;
                _pins[i].InFront = LandmarkVisibility.InFront(
                    forward.x, forward.y, forward.z, to.x, to.y, to.z, MinDot, MaxDistanceMeters);
                _pins[i].Viewport = camera.WorldToViewportPoint(anchor.position);
                Face(anchor, camera.transform.position);
            }

            for (int i = 0; i < _pins.Length; i++)
            {
                bool show = !_hidden && _pins[i].InFront && !CoveredByNearer(i);
                if (_pins[i].Target != null && _pins[i].Target.enabled != show)
                    _pins[i].Target.enabled = show;
                if (_pins[i].Label != null)
                    _pins[i].Label.gameObject.SetActive(show);
            }

            if (!ExitPrompt.BlocksPlay && QuestSelect.WasPressed(_select))
                TrySelect();

            if (_toggle != null)
                _toggle.SetActive(true);
        }

        bool CoveredByNearer(int index)
        {
            if (!_pins[index].InFront)
                return false;

            for (int i = 0; i < _pins.Length; i++)
            {
                if (i == index || !_pins[i].InFront)
                    continue;

                if (_pins[i].Distance >= _pins[index].Distance)
                    continue;

                if (LandmarkVisibility.ScreensOverlap(
                    _pins[index].Viewport.x,
                    _pins[index].Viewport.y,
                    _pins[i].Viewport.x,
                    _pins[i].Viewport.y,
                    Overlap))
                    return true;
            }

            return false;
        }

        void TrySelect()
        {
            if (QuestUiAim.Hits(_toggle != null ? _toggle.transform : null, 8f))
            {
                _hidden = !_hidden;
                if (_hidden)
                    CloseReading();
                return;
            }

            if (_hidden) return;
            if (_readingOpen && QuestUiAim.Hits(_reading, 8f))
            {
                CloseReading();
                return;
            }

            for (int i = 0; i < _pins.Length; i++)
            {
                if (!_pins[i].InFront || !QuestUiAim.Hits(_pins[i].Anchor, MaxDistanceMeters))
                    continue;

                OpenReading(_pins[i].Landmark);
                return;
            }
        }

        void OpenReading(LondonLandmark landmark)
        {
            if (_readingText == null)
                return;

            _readingText.text = landmark.Name + "\n" + landmark.Reading + "\nCerrar";
            _reading.gameObject.SetActive(true);
            _readingOpen = true;
        }

        void CloseReading()
        {
            _readingOpen = false;
            if (_reading != null)
                _reading.gameObject.SetActive(false);
        }

        void BuildPins(double originLongitude, double originLatitude, double originHeight)
        {
            LondonLandmark[] landmarks = LondonLandmarks.Prototype;
            _pins = new Pin[landmarks.Length];
            for (int i = 0; i < landmarks.Length; i++)
            {
                LondonLandmark landmark = landmarks[i];
                GeoOffset.LocalEnu(
                    originLongitude,
                    originLatitude,
                    originHeight,
                    landmark.Longitude,
                    landmark.Latitude,
                    landmark.AnchorHeightMeters,
                    out double east,
                    out double north,
                    out double up);

                var anchor = new GameObject(landmark.Id);
                anchor.transform.SetParent(transform, false);
                anchor.transform.localPosition = new Vector3((float)east, (float)up, (float)north);
                var box = anchor.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 8f, 0f);
                box.size = new Vector3(40f, 9f, 1f);

                var textObject = new GameObject("Label");
                textObject.transform.SetParent(anchor.transform, false);
                textObject.transform.localPosition = new Vector3(0f, 8f, 0f);
                var label = textObject.AddComponent<TextMeshPro>();
                label.font = TmpFontResolver.Font();
                label.text = landmark.Name;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.75f, 0.95f, 1f, 1f);
                label.fontSize = 6f;
                label.rectTransform.sizeDelta = new Vector2(40f, 8f);
                _pins[i] = new Pin { Landmark = landmark, Anchor = anchor.transform, Target = box, Label = label };
            }
        }

        void BuildReading(GameObject xrOrigin)
        {
            Camera camera = _headset != null ? _headset : Camera.main;
            _reading = new GameObject("LandmarkReading").transform;
            var body = new GameObject("Body");
            body.transform.SetParent(_reading, false);
            body.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            _readingText = body.AddComponent<TextMeshPro>();
            _readingText.font = TmpFontResolver.Font();
            _readingText.alignment = TextAlignmentOptions.Center;
            _readingText.color = Color.white;
            _readingText.enableAutoSizing = true;
            _readingText.fontSizeMin = .2f;
            _readingText.fontSizeMax = .48f;
            _readingText.rectTransform.sizeDelta = new Vector2(0.7f, 0.45f);
            var box = _reading.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.72f, 0.48f, 0.04f);
            _reading.gameObject.SetActive(false);

            _toggle = new GameObject("Lugares");
            var toggleTextObject = new GameObject("Label");
            toggleTextObject.transform.SetParent(_toggle.transform, false);
            toggleTextObject.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            var toggleText = toggleTextObject.AddComponent<TextMeshPro>();
            toggleText.font = TmpFontResolver.Font();
            toggleText.text = "Lugares";
            toggleText.alignment = TextAlignmentOptions.Center;
            toggleText.color = Color.white;
            toggleText.fontSize = 0.55f;
            toggleText.rectTransform.sizeDelta = new Vector2(0.4f, 0.16f);
            var toggleBox = _toggle.AddComponent<BoxCollider>();
            toggleBox.size = new Vector3(0.42f, 0.18f, 0.04f);

            if (camera != null && xrOrigin != null)
                PlaceControls(xrOrigin.transform, camera, false);
        }

        void PlaceControls(Transform space, Camera eyes, bool riding)
        {
            if (!_reading || !_toggle) return;
            var card = MovablePanel.PlaceBeside(_reading.gameObject, space, eyes, 1f, .9f);
            var tab = MovablePanel.PlaceBeside(_toggle, space, eyes, 1f, .9f);
            card.Bind(_reading);
            tab.Bind(_toggle.transform);
            card.VerticalOffset = .14f;
            tab.VerticalOffset = -.25f;
            card.Recenter(eyes);
            tab.Recenter(eyes);
            if (!riding) return;
            _reading.SetParent(space, true);
            _toggle.transform.SetParent(space, true);
        }

        static void Face(Transform anchor, Vector3 cameraPosition)
        {
            Vector3 away = anchor.position - cameraPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
                return;

            anchor.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }
    }
}
