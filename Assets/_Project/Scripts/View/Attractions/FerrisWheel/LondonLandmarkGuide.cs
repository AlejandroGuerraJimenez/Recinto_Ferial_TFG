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

            if (guide._reading != null)
                guide._reading.SetParent(cabin, true);
            if (guide._toggle != null)
                guide._toggle.transform.SetParent(cabin, true);

            GameObject exit = GameObject.Find("ExitButton");
            if (exit != null)
                exit.transform.SetParent(cabin, true);
        }

        void OnEnable()
        {
            _select = new InputAction("LandmarkSelect", InputActionType.Button);
            _select.AddBinding("<XRController>{RightHand}/triggerPressed");
            _select.AddBinding("<XRController>{LeftHand}/triggerPressed");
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
                if (_pins[i].Label != null)
                    _pins[i].Label.gameObject.SetActive(show);
            }

            if (_select != null && _select.WasPressedThisFrame() && !_hidden)
                TrySelect(camera);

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

        void TrySelect(Camera camera)
        {
            if (Aiming(_toggle != null ? _toggle.transform : null, camera))
            {
                _hidden = !_hidden;
                if (_hidden)
                    CloseReading();
                return;
            }

            if (_readingOpen && Aiming(_reading, camera))
            {
                CloseReading();
                return;
            }

            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, MaxDistanceMeters, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            for (int i = 0; i < _pins.Length; i++)
            {
                if (hit.transform != _pins[i].Anchor && !hit.transform.IsChildOf(_pins[i].Anchor))
                    continue;

                if (!_pins[i].InFront)
                    return;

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
                box.size = new Vector3(18f, 12f, 18f);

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
                _pins[i] = new Pin { Landmark = landmark, Anchor = anchor.transform, Label = label };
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
            _readingText.fontSize = 0.22f;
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
            toggleText.fontSize = 0.22f;
            toggleText.rectTransform.sizeDelta = new Vector2(0.4f, 0.16f);
            var toggleBox = _toggle.AddComponent<BoxCollider>();
            toggleBox.size = new Vector3(0.42f, 0.18f, 0.04f);

            if (camera != null && xrOrigin != null)
            {
                MovablePanel.PlaceBeside(_reading.gameObject, xrOrigin.transform, camera, 1f);
                MovablePanel.PlaceBeside(_toggle, xrOrigin.transform, camera, -1f);
                _toggle.transform.position += Vector3.down * 0.55f;
            }
        }

        static void Face(Transform anchor, Vector3 cameraPosition)
        {
            Vector3 away = anchor.position - cameraPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
                return;

            anchor.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
        }

        static bool Aiming(Transform target, Camera camera)
        {
            if (target == null || !target.gameObject.activeInHierarchy)
                return false;

            Ray ray = new Ray(camera.transform.position, camera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return hit.transform == target || hit.transform.IsChildOf(target);
        }
    }
}
