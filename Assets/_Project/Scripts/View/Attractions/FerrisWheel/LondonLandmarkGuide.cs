using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Cabin panel lists the London places. World labels only mark the landscape.
    /// The rider opens a reading from the panel, without aiming at a distant sign.
    /// </summary>
    public sealed class LondonLandmarkGuide : MonoBehaviour
    {
        const float MaxDistanceMeters = 1500f;
        const float MinDot = 0.15f;
        const float Overlap = 0.08f;
        const float LabelWidthMeters = 18f;
        const float LabelHeightMeters = 4.2f;
        const float LabelScaleDistance = 220f;
        const float LabelMinScale = 0.45f;
        const float LabelMaxScale = 4f;
        const float PlacesWidthMeters = 0.78f;
        const float HeaderHeightMeters = 0.16f;
        const float RowHeightMeters = 0.15f;
        const float ReadingWidthMeters = 0.72f;
        const float ReadingHeightMeters = 0.48f;
        const float PanelDistanceMeters = 0.55f;
        const float SelectReachMeters = 8f;

        struct Pin
        {
            public LondonLandmark Landmark;
            public Transform Anchor;
            public Transform LabelRoot;
            public float Distance;
            public bool InFront;
            public Vector2 Viewport;
        }

        struct PlaceRow
        {
            public LondonLandmark Landmark;
            public Transform Root;
            public Transform Sign;
        }

        Pin[] _pins = System.Array.Empty<Pin>();
        PlaceRow[] _rows = System.Array.Empty<PlaceRow>();
        Transform _reading;
        Transform _readingSign;
        TextMeshPro _readingText;
        GameObject _toggle;
        Transform _toggleSign;
        TextMeshPro _headerText;
        GameObject _waiting;
        Camera _headset;
        ActivePhotorealisticCity _city;
        bool _riding;
        bool _hidden;
        internal bool LabelsHidden => _hidden;
        internal bool ReadingOpen => _readingOpen;
        internal Transform PlacesTab => _toggle != null ? _toggle.transform : null;
        internal Transform PlacesHit => _toggleSign;
        internal Transform ReadingCard => _reading;
        bool _readingOpen;
        InputAction _select;

        internal Transform PlaceHit(string landmarkId)
        {
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i].Landmark != null && _rows[i].Landmark.Id == landmarkId)
                    return _rows[i].Sign;
            }

            return null;
        }

        public static void Attach(
            Transform georeference,
            GameObject xrOrigin,
            double originLongitude,
            double originLatitude,
            double originHeight,
            ActivePhotorealisticCity city = null)
        {
            if (georeference == null)
                return;

            var root = new GameObject("LondonLandmarks");
            root.transform.SetParent(georeference, false);
            var guide = root.AddComponent<LondonLandmarkGuide>();
            guide._headset = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            guide._city = city != null ? city : georeference.GetComponent<ActivePhotorealisticCity>();
            guide.BuildPins(originLongitude, originLatitude, originHeight);
            guide.BuildReading(xrOrigin);
            guide.ConcealGuide();
        }

        public static void FollowCabin(Transform cabin)
        {
            if (cabin == null)
                return;

            LondonLandmarkGuide guide = Object.FindAnyObjectByType<LondonLandmarkGuide>();
            if (guide == null)
                return;

            Camera eyes = guide._headset != null ? guide._headset : Camera.main;
            guide._riding = true;
            if (eyes != null) guide.PlaceControls(cabin, eyes, true);
            guide.RefreshCabin();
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

            if (!CityReady())
            {
                ConcealLandmarks();
                RefreshCabin();
                TryPress();
                return;
            }

            Vector3 forward = camera.transform.forward;
            for (int i = 0; i < _pins.Length; i++)
            {
                Transform anchor = _pins[i].Anchor;
                Vector3 to = anchor.position - camera.transform.position;
                _pins[i].Distance = to.magnitude;
                _pins[i].InFront = LandmarkVisibility.InFront(
                    forward.x, forward.y, forward.z, to.x, to.y, to.z, MinDot, MaxDistanceMeters);
                Transform mark = _pins[i].LabelRoot != null ? _pins[i].LabelRoot : anchor;
                _pins[i].Viewport = camera.WorldToViewportPoint(mark.position);
                Face(anchor, camera.transform.position);
                ScaleLabel(i);
            }

            for (int i = 0; i < _pins.Length; i++)
            {
                bool show = !_hidden && _pins[i].InFront && !CoveredByNearer(i);
                SetPinVisible(i, show);
            }

            TryPress();
            RefreshCabin();
        }

        bool CityReady()
        {
            return _city != null
                && ActivePhotorealisticCity.Current == _city
                && _city.MeshVisible
                && !_city.PlayingPlain;
        }

        void ConcealGuide()
        {
            ConcealLandmarks();
            RefreshCabin();
        }

        void ConcealLandmarks()
        {
            for (int i = 0; i < _pins.Length; i++)
                SetPinVisible(i, false);

            if (_readingOpen)
                CloseReading();
        }

        void RefreshCabin()
        {
            if (_toggle == null)
                return;

            bool show = CityReady() || _riding;
            if (_toggle.activeSelf != show)
                _toggle.SetActive(show);

            bool rows = show && CityReady();
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i].Root != null && _rows[i].Root.gameObject.activeSelf != rows)
                    _rows[i].Root.gameObject.SetActive(rows);
            }

            if (_waiting != null && _waiting.activeSelf == rows)
                _waiting.SetActive(!rows && show);

            if (_headerText != null)
                _headerText.text = _hidden ? "Lugares · marcas ocultas" : "Lugares";
        }

        void TryPress()
        {
            if (!ExitPrompt.BlocksPlay && QuestSelect.WasPressed(_select))
                TrySelect();
        }

        internal void TrySelectForTest()
        {
            TrySelect();
        }

        void SetPinVisible(int index, bool show)
        {
            if (_pins[index].LabelRoot != null && _pins[index].LabelRoot.gameObject.activeSelf != show)
                _pins[index].LabelRoot.gameObject.SetActive(show);
        }

        void ScaleLabel(int index)
        {
            if (_pins[index].LabelRoot == null)
                return;

            float scale = Mathf.Clamp(
                _pins[index].Distance / LabelScaleDistance,
                LabelMinScale,
                LabelMaxScale);
            _pins[index].LabelRoot.localScale = new Vector3(scale, scale, scale);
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
            Transform readingHit = _readingSign != null ? _readingSign : _reading;
            if (_readingOpen && (Aimed(readingHit) || Aimed(_reading)))
            {
                CloseReading();
                return;
            }

            if (Aimed(_toggleSign))
            {
                _hidden = !_hidden;
                if (_hidden)
                    CloseReading();
                RefreshCabin();
                return;
            }

            if (!CityReady())
                return;

            for (int i = 0; i < _rows.Length; i++)
            {
                if (!Aimed(_rows[i].Sign) && !Aimed(_rows[i].Root))
                    continue;

                OpenReading(_rows[i].Landmark);
                return;
            }
        }

        static bool Aimed(Transform target)
        {
            return target != null && QuestUiAim.HitsAny(target, SelectReachMeters);
        }

        internal void OpenReadingForTest()
        {
            if (_pins.Length == 0)
                return;

            OpenReading(_pins[0].Landmark);
        }

        void OpenReading(LondonLandmark landmark)
        {
            if (_readingText == null || landmark == null)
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

                var labelRoot = new GameObject("LabelRoot");
                labelRoot.transform.SetParent(anchor.transform, false);
                labelRoot.transform.localPosition = new Vector3(0f, 8f, 0f);
                Transform sign = HudSignPanel.Create(
                    labelRoot.transform,
                    new Vector2(LabelWidthMeters, LabelHeightMeters));
                BoxCollider mark = sign.GetComponent<BoxCollider>();
                if (mark != null)
                    mark.enabled = false;
                AddCaption(
                    labelRoot.transform,
                    landmark.Name,
                    new Vector2(LabelWidthMeters * 0.9f, LabelHeightMeters * 0.75f),
                    0.4f,
                    3.2f);
                _pins[i] = new Pin
                {
                    Landmark = landmark,
                    Anchor = anchor.transform,
                    LabelRoot = labelRoot.transform,
                };
            }
        }

        void BuildReading(GameObject xrOrigin)
        {
            Camera camera = _headset != null ? _headset : Camera.main;
            _reading = new GameObject("LandmarkReading").transform;
            _readingSign = HudSignPanel.Create(
                _reading,
                new Vector2(ReadingWidthMeters, ReadingHeightMeters));
            _readingText = AddCaption(
                _reading,
                "",
                new Vector2(ReadingWidthMeters * 0.88f, ReadingHeightMeters * 0.82f),
                0.08f,
                0.22f);
            _reading.gameObject.SetActive(false);

            _toggle = new GameObject("Lugares");
            Transform header = CreatePlate(
                _toggle.transform,
                "Header",
                new Vector3(0f, 0.18f, 0f),
                new Vector2(PlacesWidthMeters, HeaderHeightMeters));
            _toggleSign = header.Find("Sign");
            _headerText = AddCaption(
                header,
                "Lugares",
                new Vector2(PlacesWidthMeters * 0.86f, HeaderHeightMeters * 0.7f),
                0.08f,
                0.28f);

            LondonLandmark[] landmarks = LondonLandmarks.Prototype;
            _rows = new PlaceRow[landmarks.Length];
            for (int i = 0; i < landmarks.Length; i++)
            {
                float y = 0.01f - i * (RowHeightMeters + 0.02f);
                Transform row = CreatePlate(
                    _toggle.transform,
                    "Place-" + landmarks[i].Id,
                    new Vector3(0f, y, 0f),
                    new Vector2(PlacesWidthMeters, RowHeightMeters));
                AddCaption(
                    row,
                    landmarks[i].Name,
                    new Vector2(PlacesWidthMeters * 0.86f, RowHeightMeters * 0.7f),
                    0.06f,
                    0.22f);
                row.gameObject.SetActive(false);
                _rows[i] = new PlaceRow
                {
                    Landmark = landmarks[i],
                    Root = row,
                    Sign = row.Find("Sign"),
                };
            }

            _waiting = new GameObject("Waiting");
            _waiting.transform.SetParent(_toggle.transform, false);
            _waiting.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            AddCaption(
                _waiting.transform,
                "Londres se está cargando.",
                new Vector2(PlacesWidthMeters * 0.9f, 0.12f),
                0.05f,
                0.16f);
            _waiting.SetActive(false);
            _toggle.SetActive(false);

            if (camera != null && xrOrigin != null)
                PlaceControls(xrOrigin.transform, camera, false);
        }

        static Transform CreatePlate(Transform parent, string name, Vector3 local, Vector2 size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            HudSignPanel.Create(root.transform, size);
            return root.transform;
        }

        static TextMeshPro AddCaption(
            Transform parent,
            string caption,
            Vector2 size,
            float fontMin,
            float fontMax)
        {
            var textObject = new GameObject("Label");
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = caption;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontMin;
            text.fontSizeMax = fontMax;
            text.rectTransform.sizeDelta = size;
            return text;
        }

        void PlaceControls(Transform space, Camera eyes, bool riding)
        {
            if (!_reading || !_toggle) return;
            var card = MovablePanel.PlaceBeside(_reading.gameObject, space, eyes, 1f, PanelDistanceMeters);
            var tab = MovablePanel.PlaceBeside(_toggle, space, eyes, 1f, PanelDistanceMeters);
            card.Bind(_readingSign != null ? _readingSign : _reading);
            tab.Bind(_toggleSign != null ? _toggleSign : _toggle.transform);
            card.VerticalOffset = .28f;
            tab.VerticalOffset = -.08f;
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
