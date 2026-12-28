using System.Runtime.CompilerServices;
using CesiumForUnity;
using Fairground.View.Attractions.Rendering;
using Fairground.Core.Attractions;
using Fairground.View;
using Fairground.ViewModel;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

[assembly: InternalsVisibleTo("Fairground.Tests.PlayMode")]

namespace Fairground.View.Attractions
{
    /// <summary>
    /// The city that is loaded right now. Leaving unregisters the play camera and drops the
    /// tileset before another destination can open. A late callback from the previous city is ignored.
    /// One missing tile does not block the booth. Salir stays available the whole time.
    /// </summary>
    public sealed class ActivePhotorealisticCity : MonoBehaviour
    {
        public static ActivePhotorealisticCity Current { get; private set; }
        internal static bool RecoveryOpen => Current != null && Current._card != null && Current._card.activeInHierarchy;
        readonly Plane[] _frustum = new Plane[6];
        readonly System.Collections.Generic.List<MeshRenderer> _renderers = new();

        readonly CityRequestGate _gate = new CityRequestGate();
        readonly CityLoadSignals _signals = new CityLoadSignals();

        string _place = "";
        Cesium3DTileset _tileset;
        CesiumCameraManager _cameras;
        Camera _headset;
        GameObject _plainCourt;
        GameObject _card;
        TextMeshPro _label;
        Transform _retry;
        Transform _map;
        Transform _plain;
        InputAction _select;
        bool _released;
        bool _ride;
        System.Func<Cesium3DTileset> _createTileset;
        Cesium3DTileset.TilesetLoadFailureDelegate _failureHandler;
        System.Action<GameObject> _tileHandler;
        internal const int TileChecksPerFrame = 4;
        internal const int RendererChecksPerFrame = 32;
        int _nextRenderer;
        readonly System.Collections.Generic.Queue<GameObject> _pendingTiles = new();
        bool _playingPlain;
        bool _cardPlaced;
        float _openedAt;
        bool? _network;

        /// <summary>PlayMode holds the request open so a tile can arrive without a live tileset.</summary>
        internal bool HoldForTest;

        public CityFault Fault { get; private set; }

        public bool PlayingPlain => _playingPlain;

        internal bool LoadBusy => _gate.Busy;

        internal int LoadGeneration => _gate.Generation;

        internal bool MeshVisible => _signals.MeshVisible;

        internal int HeightMisses => _signals.HeightMisses;

        internal void AssumeNetwork(bool up) => _network = up;

        internal void AssumeElapsed(float seconds) => _openedAt = Time.unscaledTime - seconds;

        public static bool Owns(Cesium3DTileset tileset)
        {
            return Current != null && !Current._released && Current._tileset == tileset;
        }

        public static void Open(
            GameObject host,
            string place,
            System.Func<Cesium3DTileset> createTileset,
            CesiumCameraManager cameras,
            Camera headset,
            bool ride = false)
        {
            if (host == null)
                return;

            if (Current != null && Current.gameObject != host)
                Current.Release();

            ActivePhotorealisticCity city = host.GetComponent<ActivePhotorealisticCity>();
            if (city == null)
                city = host.AddComponent<ActivePhotorealisticCity>();

            city._place = place ?? "";
            city.DropTileset();
            city._createTileset = createTileset;
            city._cameras = cameras;
            city._headset = headset;
            city._ride = ride;
            city._released = false;
            city._playingPlain = false;
            city._cardPlaced = false;
            city.EnsureCard();
            city._gate.Cancel();

            Current = city;
            city.Retry();
            Debug.Log("[Fairground] City " + city._place);
        }

        public static void ReleaseCurrent()
        {
            if (Current == null)
                return;

            Current.Release();
        }

        // A terrain probe can succeed before any part of the city is on screen.
        // Wait for an active renderable tile, including on the London ride.
        void CheckReady()
        {
            if (_signals.TilesetFailed || _signals.MeshVisible)
                return;

            if (_pendingTiles.Count == 0 || _headset == null) return;
            GeometryUtility.CalculateFrustumPlanes(_headset, _frustum);
            int budget = Mathf.Min(TileChecksPerFrame, _pendingTiles.Count);
            int remaining = RendererChecksPerFrame;
            while (budget-- > 0 && remaining > 0)
            {
                // Continue a large tile next frame without fetching its hierarchy again.
                if (_renderers.Count == 0)
                {
                    GameObject tile = _pendingTiles.Dequeue();
                    if (tile == null) continue;
                    _pendingTiles.Enqueue(tile);
                    if (!tile.activeInHierarchy) continue;
                    tile.GetComponentsInChildren(false, _renderers);
                    _nextRenderer = 0;
                }
                while (_nextRenderer < _renderers.Count && remaining > 0)
                {
                    var mesh = _renderers[_nextRenderer++];
                    remaining--;
                    if (!mesh || !mesh.gameObject.activeInHierarchy || !mesh.enabled || mesh.forceRenderingOff ||
                        (_headset.cullingMask & (1 << mesh.gameObject.layer)) == 0 ||
                        !GeometryUtility.TestPlanesAABB(_frustum, mesh.bounds)) continue;
                    _signals.NoteMesh();
                    _renderers.Clear();
                    _pendingTiles.Clear();
                    _gate.Finish(_gate.Generation);
                    return;
                }
                if (_nextRenderer >= _renderers.Count) _renderers.Clear();
            }
        }

        /// <summary>A street sample missed. The city stays on its estimate and the slow warning is unchanged.</summary>
        public void NoteHeightMiss()
        {
            if (_released)
                return;

            _signals.NoteHeightMiss();
        }

        internal void AcceptTile(int generation, Cesium3DTileset source, GameObject tile)
        {
            if (_released || _signals.MeshVisible || _signals.TilesetFailed || tile == null)
                return;

            if (source != null && !Owns(source))
                return;

            if (!_gate.IsCurrent(generation))
                return;

            _pendingTiles.Enqueue(tile);
        }

        internal void AcceptFailure(int generation, Cesium3DTileset source)
        {
            if (_released || source == null || !Owns(source) || !_gate.IsCurrent(generation))
                return;

            NoteTilesetFailed();
        }

        void NoteTilesetFailed()
        {
            _signals.NoteTilesetFailed();
            _renderers.Clear();
            _pendingTiles.Clear();
            _gate.Finish(_gate.Generation);
        }

        public void Retry()
        {
            if (_released || _playingPlain || !_gate.TryBegin())
                return;

            // A distinct source per attempt also isolates Cesium's static failure event.
            DropTileset();
            _signals.Reset();
            _cardPlaced = false;
            _openedAt = Time.unscaledTime;
            int generation = _gate.Generation;
            if (HoldForTest)
                return;

            try
            {
                var source = _tileset = _createTileset();
                if (source == null)
                {
                    NoteTilesetFailed();
                    return;
                }

                _failureHandler = details => AcceptFailure(generation, details.tileset == source ? source : null);
                _tileHandler = tile => AcceptTile(generation, source, tile);
                Cesium3DTileset.OnCesium3DTilesetLoadFailure += _failureHandler;
                source.OnTileGameObjectCreated += _tileHandler;
                source.gameObject.SetActive(true);
            }
            catch (System.Exception error)
            {
                DropTileset();
                NoteTilesetFailed();
                Debug.LogException(error);
            }
        }

        void DropTileset()
        {
            _renderers.Clear();
            _pendingTiles.Clear();
            Cesium3DTileset.OnCesium3DTilesetLoadFailure -= _failureHandler;
            _failureHandler = null;
            if (_tileset != null)
            {
                _tileset.OnTileGameObjectCreated -= _tileHandler;
                _tileset.gameObject.SetActive(false);
                Destroy(_tileset.gameObject);
            }
            _tileHandler = null;
            _tileset = null;
        }

        public void PlayWithoutCity()
        {
            if (_released || _ride || _playingPlain)
                return;

            _playingPlain = true;
            _signals.Reset();
            _gate.Cancel();
            DropTileset();
            EnsurePlainCourt();
        }

        public void Release()
        {
            if (_released)
                return;

            _released = true;
            _gate.Cancel();
            DropTileset();
            _createTileset = null;

            int cameras = 0;
            if (_cameras != null && _headset != null && _cameras.additionalCameras.Contains(_headset))
            {
                _cameras.additionalCameras.Remove(_headset);
                cameras = 1;
            }

            if (_plainCourt != null)
                Destroy(_plainCourt);

            _tileset = null;
            _cameras = null;
            _headset = null;
            _plainCourt = null;
            if (ReferenceEquals(Current, this))
                Current = null;

            Debug.Log("[Fairground] Release " + _place + " tileset=0 cameras=" + cameras);
        }

        void OnEnable()
        {
            if (_select != null)
            {
                _select.Enable();
                return;
            }
            _select = new InputAction("CityRecovery", InputActionType.Button);
            QuestSelect.AddTriggerBindings(_select);
            _select.AddBinding("<Mouse>/leftButton");
            _select.Enable();
        }

        void OnDisable()
        {
            _select?.Disable();
        }

        void OnDestroy()
        {
            _select?.Dispose();
            _select = null;
            Release();
        }

        void LateUpdate()
        {
            if (_released)
                return;

            bool network = _network ?? Application.internetReachability != NetworkReachability.NotReachable;
            CheckReady();
            float elapsed = Time.unscaledTime - _openedAt;
            if (_gate.Busy && (!network || elapsed >= CityRecovery.SlowAfterSeconds))
                _gate.Finish(_gate.Generation);
            Fault = _playingPlain ? CityFault.None : _signals.Fault(network, elapsed);

            bool show = Fault != CityFault.None;
            if (_card != null && _card.activeSelf != show)
                _card.SetActive(show);

            if (!show)
            {
                _cardPlaced = false;
                return;
            }

            if (_headset == null || _label == null)
                return;

            _label.text = CityRecovery.Message(Fault) + "\nSalir sigue disponible.";
            if (_plain != null)
                _plain.gameObject.SetActive(CityRecovery.OffersPlainCourt(_ride));

            // Place once. Chasing the gaze every frame slides the buttons off the ray.
            if (!_cardPlaced)
            {
                Place(_card.transform);
                _cardPlaced = true;
            }

            if (!ExitPrompt.BlocksPlay && QuestSelect.WasPressed(_select))
                Pick();
        }

        void Pick()
        {
            if (QuestUiAim.Hits(_retry, 3f, QueryTriggerInteraction.Collide))
                Retry();
            else if (QuestUiAim.Hits(_map, 3f, QueryTriggerInteraction.Collide))
                BackToMap();
            else if (_plain != null && _plain.gameObject.activeSelf
                && QuestUiAim.Hits(_plain, 3f, QueryTriggerInteraction.Collide))
                PlayWithoutCity();
        }

        void BackToMap()
        {
            FairgroundVisit.TryReceive(out FairgroundVisitState visit);
            AttractionExit.ReturnToFairground(visit);
        }

        void EnsureCard()
        {
            if (_card != null)
                return;

            _card = new GameObject("CityRecovery");
            _card.transform.SetParent(transform, false);
            var textObject = new GameObject("Text");
            textObject.transform.SetParent(_card.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _label = textObject.AddComponent<TextMeshPro>();
            _label.font = TmpFontResolver.Font();
            _label.alignment = TextAlignmentOptions.Center;
            _label.color = new Color(1f, 0.86f, 0.45f, 1f);
            _label.fontSize = 0.22f;
            _label.rectTransform.sizeDelta = new Vector2(1.4f, 0.4f);
            _retry = Choice(_card.transform, "Reintentar", new Vector3(-0.34f, -0.05f, 0f));
            _map = Choice(_card.transform, "Volver al mapa", new Vector3(0.34f, -0.05f, 0f));
            _plain = Choice(_card.transform, "Jugar sin ciudad", new Vector3(0f, -0.22f, 0f));
            _plain.gameObject.SetActive(CityRecovery.OffersPlainCourt(_ride));
            _card.SetActive(false);
        }

        void EnsurePlainCourt()
        {
            if (_plainCourt != null)
            {
                _plainCourt.SetActive(true);
                return;
            }

            _plainCourt = GameObject.CreatePrimitive(PrimitiveType.Plane);
            _plainCourt.name = "PlainCourt";
            PrimitiveMaterialApplier.Apply(_plainCourt, new Color(0.18f, 0.25f, 0.3f));
            _plainCourt.transform.SetParent(transform, false);
            _plainCourt.transform.localScale = new Vector3(4f, 1f, 4f);
        }

        void Place(Transform card)
        {
            Transform eyes = _headset.transform;
            Vector3 forward = eyes.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 position = eyes.position + forward * 1.35f - Vector3.up * 0.15f;
            card.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        }

        static Transform Choice(Transform parent, string caption, Vector3 local)
        {
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = caption;
            PrimitiveMaterialApplier.Apply(plate, new Color(0.04f, 0.18f, 0.26f));
            plate.transform.SetParent(parent, false);
            plate.transform.localPosition = local;
            plate.transform.localScale = new Vector3(0.46f, 0.1f, 0.02f);
            var textObject = new GameObject("Caption");
            textObject.transform.SetParent(plate.transform, false);
            textObject.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.fontSize = 1.8f;
            text.text = caption;
            text.rectTransform.sizeDelta = new Vector2(1f, 1f);
            return plate.transform;
        }
    }
}
