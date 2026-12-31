using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Cabin panel lists the London places. The rider opens a reading from the panel.
    /// </summary>
    public sealed class LondonLandmarkGuide : MonoBehaviour
    {
        const float PlacesWidthMeters = 0.78f;
        const float HeaderHeightMeters = 0.16f;
        const float RowHeightMeters = 0.15f;
        const float ReadingWidthMeters = 0.78f;
        const float ReadingHeightMeters = 0.74f;
        const float PhotoWidthMeters = 0.66f;
        const float PhotoHeightMeters = 0.30f;
        const float PanelDistanceMeters = 0.55f;
        const float SelectReachMeters = 8f;

        struct Pin
        {
            public LondonLandmark Landmark;
            public Transform Anchor;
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
        Transform _readingPhoto;
        MeshRenderer _readingPhotoRenderer;
        Material _readingPhotoMaterial;
        TextMeshPro _readingText;
        TextMeshPro _readingCredit;
        GameObject _toggle;
        Transform _toggleSign;
        TextMeshPro _headerText;
        GameObject _waiting;
        Camera _headset;
        ActivePhotorealisticCity _city;
        bool _riding;
        bool _placesOpen = true;
        internal bool ReadingOpen => _readingOpen;
        internal bool PlacesOpen => _placesOpen;
        internal Transform PlacesTab => _toggle != null ? _toggle.transform : null;
        internal Transform PlacesHit => _toggleSign;
        internal Transform ReadingCard => _reading;
        internal Transform ReadingPhoto => _readingPhoto;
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

            LondonLandmarkGuide guide = FindLive();
            if (guide == null)
                return;

            Camera eyes = guide._headset != null ? guide._headset : Camera.main;
            guide._riding = true;
            if (eyes != null) guide.PlaceControls(cabin, eyes, true);
            guide.RefreshCabin();
        }

        static LondonLandmarkGuide FindLive()
        {
            LondonLandmarkGuide[] guides = Object.FindObjectsByType<LondonLandmarkGuide>(FindObjectsInactive.Exclude);
            LondonLandmarkGuide fallback = null;
            for (int i = 0; i < guides.Length; i++)
            {
                LondonLandmarkGuide guide = guides[i];
                if (guide == null)
                    continue;

                if (fallback == null)
                    fallback = guide;

                if (guide._city != null && guide._city == ActivePhotorealisticCity.Current)
                    return guide;
            }

            return fallback;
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

        void OnDestroy()
        {
            if (_readingPhotoMaterial == null)
                return;

            if (Application.isPlaying)
                Destroy(_readingPhotoMaterial);
            else
                DestroyImmediate(_readingPhotoMaterial);
            _readingPhotoMaterial = null;
        }

        void LateUpdate()
        {
            Camera camera = _headset != null ? _headset : Camera.main;
            if (camera == null)
                return;

            if (!CityReady())
                ConcealLandmarks();

            TryPress();
            RefreshCabin();
        }

        bool CityReady()
        {
            return _city != null
                && ActivePhotorealisticCity.Current == _city
                && _city.Available
                && !_city.PlayingPlain;
        }

        void ConcealGuide()
        {
            ConcealLandmarks();
            RefreshCabin();
        }

        void ConcealLandmarks()
        {
            if (_readingOpen)
                CloseReading();
        }

        void RefreshCabin()
        {
            if (_toggle == null)
                return;

            bool show = CityReady();
            if (_toggle.activeSelf != show)
                _toggle.SetActive(show);

            bool rows = show && _placesOpen;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i].Root != null && _rows[i].Root.gameObject.activeSelf != rows)
                    _rows[i].Root.gameObject.SetActive(rows);
                if (rows)
                    Paint(_rows[i].Sign, Aimed(_rows[i].Sign) || Aimed(_rows[i].Root));
            }

            if (show)
                Paint(_toggleSign, Aimed(_toggleSign));

            if (_waiting != null)
                _waiting.SetActive(false);

            if (_headerText != null)
                _headerText.text = "Lugares";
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
                _placesOpen = !_placesOpen;
                if (!_placesOpen)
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

        static void Paint(Transform sign, bool aimed)
        {
            if (sign == null)
                return;

            HudSignPanel.SetAimed(sign, aimed);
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
            ShowPhoto(landmark);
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
                _pins[i] = new Pin
                {
                    Landmark = landmark,
                    Anchor = anchor.transform,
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
            BuildPhoto();
            _readingText = HudSignPanel.Caption(
                _reading,
                "",
                new Vector2(ReadingWidthMeters * 0.88f, 0.26f),
                0.05f,
                0.12f,
                Color.white,
                new Vector3(0f, -0.17f, 0f));
            _readingCredit = HudSignPanel.Caption(
                _reading,
                "",
                new Vector2(ReadingWidthMeters * 0.88f, 0.05f),
                0.03f,
                0.05f,
                new Color(0.78f, 0.84f, 0.90f),
                new Vector3(0f, -0.34f, 0f));
            _reading.gameObject.SetActive(false);

            _toggle = new GameObject("Lugares");
            Transform header = CreatePlate(
                _toggle.transform,
                "Header",
                new Vector3(0f, 0.18f, 0f),
                new Vector2(PlacesWidthMeters, HeaderHeightMeters));
            _toggleSign = header.Find("Sign");
            _headerText = HudSignPanel.Caption(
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
                HudSignPanel.Caption(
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
            HudSignPanel.Caption(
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

        void BuildPhoto()
        {
            var photo = new GameObject("LandmarkPhoto");
            photo.transform.SetParent(_reading, false);
            photo.transform.localPosition = new Vector3(0f, 0.16f, -0.02f);
            photo.transform.localScale = new Vector3(PhotoWidthMeters, PhotoHeightMeters, 1f);

            var filter = photo.AddComponent<MeshFilter>();
            filter.sharedMesh = PhotoQuad();
            _readingPhotoRenderer = photo.AddComponent<MeshRenderer>();
            _readingPhotoRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _readingPhotoRenderer.receiveShadows = false;
            _readingPhotoMaterial = PhotoMaterial();
            if (_readingPhotoMaterial != null)
                _readingPhotoRenderer.sharedMaterial = _readingPhotoMaterial;

            _readingPhoto = photo.transform;
            photo.SetActive(false);
        }

        void ShowPhoto(LondonLandmark landmark)
        {
            Texture2D texture = landmark != null && !string.IsNullOrEmpty(landmark.PhotoResource)
                ? Resources.Load<Texture2D>(landmark.PhotoResource)
                : null;

            if (_readingCredit != null)
                _readingCredit.text = texture != null ? landmark.PhotoCredit : string.Empty;

            if (_readingPhoto == null || _readingPhotoRenderer == null)
                return;

            if (texture == null || _readingPhotoMaterial == null)
            {
                _readingPhoto.gameObject.SetActive(false);
                return;
            }

            _readingPhotoMaterial.SetTexture("_BaseMap", texture);
            _readingPhotoMaterial.SetTexture("_MainTex", texture);
            _readingPhoto.gameObject.SetActive(true);
        }

        static Mesh PhotoQuad()
        {
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            if (quad != null)
                return quad;

            quad = new Mesh { name = "LandmarkPhotoQuad" };
            quad.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
            };
            quad.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return quad;
        }

        static Material PhotoMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return null;

            var material = new Material(shader);
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            return material;
        }

        static Transform CreatePlate(Transform parent, string name, Vector3 local, Vector2 size)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = local;
            HudSignPanel.Create(root.transform, size);
            return root.transform;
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
    }
}
