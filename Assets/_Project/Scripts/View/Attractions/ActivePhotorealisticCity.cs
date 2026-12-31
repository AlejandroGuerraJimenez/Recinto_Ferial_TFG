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
        Vector3 _retryScale;
        Vector3 _mapScale;
        Vector3 _plainScale;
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

        public CityPhase Phase { get; private set; }

        public bool Available => Phase == CityPhase.Available;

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
        // LoadScene finishing is also not proof. Wait for a usable urban mesh in view.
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
                        !GeometryUtility.TestPlanesAABB(_frustum, mesh.bounds) ||
                        !HasUsableMesh(mesh)) continue;
                    _signals.NoteMesh();
                    Phase = CityPhase.Available;
                    Fault = CityFault.None;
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
            Phase = CityPhase.Failed;
            Fault = CityFault.TilesetFailed;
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
            Phase = CityPhase.WaitingForMesh;
            Fault = CityFault.None;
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
            Phase = CityPhase.Idle;
            Fault = CityFault.None;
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
            Phase = CityPhase.Idle;
            Fault = CityFault.None;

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
            Phase = _playingPlain ? CityPhase.Idle : _signals.Phase(network, elapsed);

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
            // If the player turns away, put the card back in front.
            if (!_cardPlaced || Behind(_card.transform))
            {
                Place(_card.transform);
                _cardPlaced = true;
            }

            Paint(_retry, _retryScale, QuestUiAim.Hits(_retry, 3f, QueryTriggerInteraction.Collide));
            Paint(_map, _mapScale, QuestUiAim.Hits(_map, 3f, QueryTriggerInteraction.Collide));
            if (_plain != null && _plain.gameObject.activeSelf)
                Paint(_plain, _plainScale, QuestUiAim.Hits(_plain, 3f, QueryTriggerInteraction.Collide));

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
            HudSignPanel.Create(_card.transform, new Vector2(1.28f, 0.76f), "Board", false);
            _label = HudSignPanel.Caption(
                _card.transform,
                "",
                new Vector2(1.16f, 0.28f),
                0.05f,
                0.12f,
                new Color(1f, 0.86f, 0.45f, 1f),
                new Vector3(0f, 0.22f, 0f));
            _retry = Choice(_card.transform, "Reintentar", new Vector3(-0.30f, -0.04f, 0f));
            _map = Choice(_card.transform, "Volver al mapa", new Vector3(0.30f, -0.04f, 0f));
            _plain = Choice(_card.transform, "Jugar sin ciudad", new Vector3(0f, -0.24f, 0f));
            _retryScale = _retry.localScale;
            _mapScale = _map.localScale;
            _plainScale = _plain.localScale;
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

        static bool HasUsableMesh(MeshRenderer renderer)
        {
            if (renderer == null)
                return false;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null)
                return false;

            Vector3 size = renderer.bounds.size;
            return CityMeshRules.IsUsable(mesh.vertexCount, size.x, size.y, size.z);
        }

        bool Behind(Transform card)
        {
            if (_headset == null || card == null)
                return false;

            Vector3 toCard = card.position - _headset.transform.position;
            toCard.y = 0f;
            Vector3 forward = _headset.transform.forward;
            forward.y = 0f;
            if (toCard.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
                return false;

            return Vector3.Dot(forward.normalized, toCard.normalized) < 0.15f;
        }

        static void Paint(Transform button, Vector3 rest, bool aimed)
        {
            if (button == null)
                return;

            button.localScale = aimed ? rest * 1.08f : rest;
            HudSignPanel.SetAimed(button, aimed);
        }

        static Transform Choice(Transform parent, string caption, Vector3 local)
        {
            Transform plate = HudSignPanel.CreateButton(parent, HudSignPanel.WideButtonSize, caption);
            plate.localPosition = local;
            HudSignPanel.CaptionOnSign(plate, caption, 0.05f, 0.11f);
            return plate;
        }
    }
}
