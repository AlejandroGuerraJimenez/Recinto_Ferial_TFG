using System;
using System.Collections.Generic;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model;
using Fairground.View.Attractions.BalloonThrow;
using Fairground.View.Attractions.Rendering;
using Fairground.View.Attractions.BasketballHoop;
using Fairground.View.Attractions.DuckFishing;
using Fairground.View.Attractions.FerrisWheel;
using Fairground.View.Attractions.PunchingBall;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View
{
    /// <summary>
    /// Draws a world map on the proposed flat surface, with one model per attraction at its site.
    /// </summary>
    public sealed class FairgroundParcelPads
    {
        const float Lift = 0.03f;
        const float MarkerHeight = 0.024f;
        const float FallbackWidth = 2f;
        const float FallbackDepth = 1f;
        const string MapResource = "Maps/WorldMap";

        readonly List<ParcelPad> _pads = new List<ParcelPad>();
        Transform _root;
        Transform _map;
        Material _mapMaterial;
        readonly FairgroundMapDressing _dressing = new FairgroundMapDressing();
        string _planeId;
        bool _pinned;
        bool _hasLayout;
        int _boundaryStamp;
        Vector3 _surfacePosition;
        Quaternion _surfaceRotation;
        float _boardWidth;
        float _boardDepth;

        const float MoveEpsilonSqr = 0.0001f;
        const float TurnEpsilon = 0.25f;
        const int PickHitBufferSize = 32;

        static readonly RaycastHit[] PickHits = new RaycastHit[PickHitBufferSize];
        static readonly HitDistanceComparer PickHitOrder = new HitDistanceComparer();

        public bool Show(PlaneSurfaceVisual surface, Ray? aim, FairgroundProgress progress)
        {
            if (_pinned)
                return Highlight(aim, progress);

            if (surface == null)
            {
                Hide();
                return false;
            }

            var id = surface.Snapshot.Id;
            if (_root == null || _planeId != id || _root.parent != surface.transform)
            {
                CreatePads(surface);
                Layout(surface);
                RememberLayout(surface);
            }
            else if (LayoutChanged(surface))
            {
                Layout(surface);
                RememberLayout(surface);
            }

            return Highlight(aim, progress);
        }

        /// <summary>
        /// Stops moving the map and keeps it on <paramref name="surface"/>.
        /// </summary>
        public void PinTo(PlaneSurfaceVisual surface)
        {
            if (surface != null && (_root == null || _planeId != surface.Snapshot.Id || _root.parent != surface.transform))
                Show(surface, null, null);

            _pinned = _root != null;
        }

        public void Release()
        {
            _pinned = false;
            Hide();
        }

        public bool TryPick(Ray ray, out AttractionId attractionId, out bool confirmed)
        {
            attractionId = AttractionId.None;
            confirmed = false;
            int count = Physics.RaycastNonAlloc(
                ray,
                PickHits,
                16f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            if (count <= 0)
                return false;

            System.Array.Sort(PickHits, 0, count, PickHitOrder);
            ParcelPad hover = null;
            for (var i = 0; i < count; i++)
            {
                var hit = PickHits[i];
                var pad = hit.collider.GetComponentInParent<ParcelPad>();
                if (pad != null)
                {
                    // This volume surrounds the button. Only use it if no visible target was hit.
                    if (hit.collider.TryGetComponent<HoverBridge>(out _))
                    {
                        if (hover == null) hover = pad;
                        continue;
                    }
                    attractionId = pad.AttractionId;
                    confirmed = hit.collider.GetComponentInParent<EntryButton>() != null;
                    return true;
                }

                if (hit.collider.GetComponentInParent<PlaneSurfaceVisual>() != null)
                    continue;

                break;
            }

            if (hover == null) return false;
            attractionId = hover.AttractionId;
            return true;
        }

        public void Hide()
        {
            ClearVisuals();
            _pinned = false;
        }

        void ClearVisuals()
        {
            if (_root != null)
                UnityEngine.Object.Destroy(_root.gameObject);

            _dressing.ReleaseFonts();
            Release(_mapMaterial);
            _root = null;
            _map = null;
            _mapMaterial = null;
            _planeId = null;
            _pads.Clear();
            _hasLayout = false;
            _boardWidth = 0f;
            _boardDepth = 0f;
        }

        public Transform Root => _root;

        public bool TryBoardSize(out float width, out float depth)
        {
            width = _boardWidth;
            depth = _boardDepth;
            return _root != null && width > 0.05f && depth > 0.05f;
        }

        void CreatePads(PlaneSurfaceVisual surface)
        {
            ClearVisuals();
            _planeId = surface.Snapshot.Id;
            _root = new GameObject("Parcels").transform;
            _root.SetParent(surface.transform, false);
            _root.localRotation = Quaternion.identity;
            _map = CreateMap(_root);
            _dressing.Build(_root);

            var attractions = AttractionCatalog.Playable;
            for (var i = 0; i < attractions.Length; i++)
            {
                try
                {
                    Site(attractions[i].Id, out double latitude, out double longitude);
                    _pads.Add(ParcelPad.Create(_root, attractions[i], latitude, longitude));
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
            }

            Debug.Log("[Parcelas] " + attractions.Length + " sobre " + _planeId);
        }

        Transform CreateMap(Transform parent)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "WorldMap";
            quad.transform.SetParent(parent, false);
            quad.transform.localRotation = MapRotation(true);

            var collider = quad.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _mapMaterial = MapMaterial();
            if (_mapMaterial != null)
                renderer.sharedMaterial = _mapMaterial;

            return quad.transform;
        }

        static Material MapMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null)
                return null;

            var material = new Material(shader);
            var texture = Resources.Load<Texture2D>(MapResource);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", texture);
                material.SetTexture("_MainTex", texture);
            }

            var color = texture != null
                ? new Color(0.55f, 0.62f, 0.68f, 1f)
                : new Color(0.04f, 0.10f, 0.16f, 1f);
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            material.color = color;
            if (material.HasProperty("_Cull"))
                material.SetFloat("_Cull", 0f);
            return material;
        }

        bool LayoutChanged(PlaneSurfaceVisual surface)
        {
            if (!_hasLayout)
                return true;

            if (BoundaryStamp(surface.HasSnapshot ? surface.Snapshot.Boundary : null) != _boundaryStamp)
                return true;

            if ((surface.transform.position - _surfacePosition).sqrMagnitude > MoveEpsilonSqr)
                return true;

            return Quaternion.Angle(surface.transform.rotation, _surfaceRotation) > TurnEpsilon;
        }

        void RememberLayout(PlaneSurfaceVisual surface)
        {
            _hasLayout = true;
            _boundaryStamp = BoundaryStamp(surface.HasSnapshot ? surface.Snapshot.Boundary : null);
            _surfacePosition = surface.transform.position;
            _surfaceRotation = surface.transform.rotation;
        }

        static int BoundaryStamp(IReadOnlyList<PlanePoint> boundary)
        {
            if (boundary == null)
                return 0;

            var hash = boundary.Count;
            for (var i = 0; i < boundary.Count; i++)
            {
                hash = unchecked(hash * 31 + boundary[i].X.GetHashCode());
                hash = unchecked(hash * 31 + boundary[i].Y.GetHashCode());
            }

            return hash;
        }

        void Layout(PlaneSurfaceVisual surface)
        {
            var center = Vector3.zero;
            double longitudeSpan = FallbackWidth;
            double latitudeSpan = FallbackDepth;
            var alongX = true;
            if (TryBounds(surface.HasSnapshot ? surface.Snapshot.Boundary : null, out var min, out var max)
                && ParcelWorldMap.TryFit(max.x - min.x, max.y - min.y, out longitudeSpan, out latitudeSpan, out alongX))
            {
                center = new Vector3((min.x + max.x) * 0.5f, 0f, (min.y + max.y) * 0.5f);
            }

            _root.localPosition = center + new Vector3(0f, Lift, 0f);
            _root.localRotation = Quaternion.identity;
            if (_map != null)
            {
                _map.localRotation = MapRotation(alongX);
                _map.localPosition = new Vector3(0f, 0.006f, 0f);
                _map.localScale = new Vector3((float)longitudeSpan * 0.94f, (float)latitudeSpan * 0.94f, 1f);
            }

            _boardWidth = alongX ? (float)longitudeSpan : (float)latitudeSpan;
            _boardDepth = alongX ? (float)latitudeSpan : (float)longitudeSpan;
            _dressing.Layout((float)longitudeSpan, (float)latitudeSpan, alongX);

            var placed = new Vector2[_pads.Count];
            float nearest = float.MaxValue;
            for (var i = 0; i < _pads.Count; i++)
            {
                ParcelWorldMap.Place(
                    _pads[i].Longitude,
                    _pads[i].Latitude,
                    longitudeSpan,
                    latitudeSpan,
                    alongX,
                    out double x,
                    out double z);
                placed[i] = new Vector2((float)x, (float)z);
                _pads[i].transform.localPosition = new Vector3((float)x, MarkerHeight, (float)z);
            }

            for (var i = 0; i < placed.Length; i++)
            {
                for (var j = i + 1; j < placed.Length; j++)
                {
                    float distance = Vector2.Distance(placed[i], placed[j]);
                    if (distance < nearest)
                        nearest = distance;
                }
            }

            float marker = ParcelMarkerFit.Size((float)longitudeSpan, nearest == float.MaxValue ? 0f : nearest);
            for (var i = 0; i < _pads.Count; i++)
            {
                _pads[i].SetSize(marker);
                int neighbor = Nearest(placed, i);
                if (neighbor < 0)
                    continue;

                ParcelMarkerFit.Away(
                    placed[i].x,
                    placed[i].y,
                    placed[neighbor].x,
                    placed[neighbor].y,
                    out double awayX,
                    out double awayZ);
                _pads[i].SetClearance((float)awayX * 1.8f, (float)awayZ * 1.8f);
            }
        }

        static int Nearest(Vector2[] placed, int index)
        {
            int neighbor = -1;
            float best = float.MaxValue;
            for (int i = 0; i < placed.Length; i++)
            {
                if (i == index)
                    continue;

                float distance = Vector2.Distance(placed[index], placed[i]);
                if (distance < best)
                {
                    best = distance;
                    neighbor = i;
                }
            }

            return neighbor;
        }

        /// <summary>
        /// Lays the quad on the plane. Local X is east and local Y is north. The face points down.
        /// </summary>
        static Quaternion MapRotation(bool alongX)
        {
            var north = alongX ? Vector3.forward : Vector3.left;
            return Quaternion.LookRotation(Vector3.down, north);
        }

        bool Highlight(Ray? aim, FairgroundProgress progress)
        {
            var aimed = AttractionId.None;
            var confirmed = false;
            if (aim.HasValue && TryPick(aim.Value, out var hit, out var picked))
            {
                aimed = hit;
                confirmed = picked;
            }

            bool summary = aim.HasValue && AimingSummary(aim.Value);
            for (var i = 0; i < _pads.Count; i++)
            {
                var pad = _pads[i];
                bool on = pad.AttractionId == aimed;
                pad.SetHovered(on, on && confirmed);
                pad.SetExplored(progress != null && progress.IsExplored(pad.AttractionId));
            }

            _dressing.BindProgress(progress);
            return _dressing.Apply(progress, summary);
        }

        bool AimingSummary(Ray ray)
        {
            if (!Physics.Raycast(ray, out var hit, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            return hit.collider.GetComponentInParent<SummaryTab>() != null;
        }

        static void Site(AttractionId attractionId, out double latitude, out double longitude)
        {
            switch (attractionId)
            {
                case AttractionId.BalloonThrow:
                    latitude = BalloonThrowSiteLayout.Latitude;
                    longitude = BalloonThrowSiteLayout.Longitude;
                    return;
                case AttractionId.DuckFishing:
                    latitude = DuckFishingSiteLayout.Latitude;
                    longitude = DuckFishingSiteLayout.Longitude;
                    return;
                case AttractionId.PunchingBall:
                    latitude = PunchingBallSiteLayout.Latitude;
                    longitude = PunchingBallSiteLayout.Longitude;
                    return;
                case AttractionId.FerrisWheel:
                    latitude = FerrisWheelSiteLayout.Latitude;
                    longitude = FerrisWheelSiteLayout.Longitude;
                    return;
                case AttractionId.BasketballHoop:
                    latitude = BasketballHoopSiteLayout.Latitude;
                    longitude = BasketballHoopSiteLayout.Longitude;
                    return;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(attractionId),
                        attractionId,
                        "Attraction site is missing.");
            }
        }

        static bool TryBounds(IReadOnlyList<PlanePoint> boundary, out Vector2 min, out Vector2 max)
        {
            min = max = default;
            if (boundary == null || boundary.Count == 0)
                return false;

            min = max = new Vector2(boundary[0].X, boundary[0].Y);
            for (var i = 1; i < boundary.Count; i++)
            {
                var point = new Vector2(boundary[i].X, boundary[i].Y);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            return max.x - min.x > 0.05f && max.y - min.y > 0.05f;
        }

        static void Release(UnityEngine.Object asset)
        {
            if (asset == null)
                return;

            if (Application.isPlaying)
                UnityEngine.Object.Destroy(asset);
            else
                UnityEngine.Object.DestroyImmediate(asset);
        }

        sealed class HitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public int Compare(RaycastHit left, RaycastHit right)
            {
                return left.distance.CompareTo(right.distance);
            }
        }
    }

    sealed class ParcelPad : MonoBehaviour
    {
        const float AimScale = 1.18f;
        const float MinPickHeight = 0.65f;

        static readonly Color RingIdle = new Color(0.08f, 0.42f, 0.48f, 1f);
        static readonly Color RingAimed = new Color(0.25f, 0.92f, 1f, 1f);
        static readonly Color RingVisited = new Color(0.93f, 0.72f, 0.22f, 1f);

        float _size = 1f;
        bool _aimed;
        bool _explored;
        Material _labelMaterial;
        EntryPopup _popup;
        Transform _ring;
        TextMeshPro _visited;

        public AttractionId AttractionId { get; private set; }

        public double Latitude { get; private set; }

        public double Longitude { get; private set; }

        public static ParcelPad Create(
            Transform parent,
            AttractionDescriptor attraction,
            double latitude,
            double longitude)
        {
            var root = new GameObject(attraction.DisplayName);
            root.transform.SetParent(parent, false);

            var pad = root.AddComponent<ParcelPad>();
            pad.AttractionId = attraction.Id;
            pad.Latitude = latitude;
            pad.Longitude = longitude;
            ParcelAvatarFactory.Create(attraction.Id, root.transform);
            pad.BuildRing();
            pad.FitCollider();
            float top = pad.ContentTop();
            pad.BuildLabel(attraction.DisplayName, top);
            pad.BuildVisited(top);
            pad._popup = EntryPopup.Create(root.transform, top, attraction.Id);
            return pad;
        }

        public void SetSize(float size)
        {
            _size = size;
            ApplyScale();
        }

        public void SetClearance(float x, float z)
        {
            if (_popup != null)
                _popup.SetClearance(x, z);
        }

        public void SetExplored(bool explored)
        {
            if (_explored == explored && _visited != null)
                return;

            _explored = explored;
            if (_visited != null)
                _visited.gameObject.SetActive(explored);
            PaintRing();
        }

        public void SetHovered(bool aimed, bool confirmAimed)
        {
            if (_aimed != aimed)
            {
                _aimed = aimed;
                ApplyScale();
                PaintRing();
            }

            if (_popup == null)
                return;

            if (aimed)
                _popup.Show(confirmAimed);
            else
                _popup.Hide();
        }

        void BuildRing()
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            ring.transform.localScale = new Vector3(1.35f, 0.015f, 1.35f);
            Collider collider = ring.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
            _ring = ring.transform;
            PaintRing();
        }

        void PaintRing()
        {
            if (_ring == null)
                return;

            Color color = _aimed ? RingAimed : _explored ? RingVisited : RingIdle;
            PrimitiveMaterialApplier.Apply(_ring.gameObject, color);
        }

        void BuildVisited(float top)
        {
            var mark = new GameObject("Visited");
            mark.transform.SetParent(transform, false);
            mark.transform.localPosition = new Vector3(0.42f, top + 0.28f, 0f);
            mark.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mark.transform.localScale = Vector3.one * 0.35f;
            _visited = mark.AddComponent<TextMeshPro>();
            _visited.font = TmpFontResolver.Font();
            _visited.text = "✓";
            _visited.fontSize = 4f;
            _visited.alignment = TextAlignmentOptions.Center;
            _visited.color = new Color(0.98f, 0.82f, 0.28f, 1f);
            _visited.rectTransform.sizeDelta = new Vector2(2f, 2f);
            mark.SetActive(false);
        }

        void OnDestroy()
        {
            if (_labelMaterial != null)
                Destroy(_labelMaterial);
        }

        void ApplyScale()
        {
            transform.localScale = Vector3.one * (_aimed ? _size * AimScale : _size);
        }

        void FitCollider()
        {
            var box = gameObject.AddComponent<BoxCollider>();
            if (!TryRendererBounds(out Vector3 min, out Vector3 max))
            {
                box.center = new Vector3(0f, 0.5f, 0f);
                box.size = new Vector3(1.2f, 1f, 1.2f);
                return;
            }

            var size = max - min;
            var center = (min + max) * 0.5f;
            if (size.y < MinPickHeight)
            {
                var extra = MinPickHeight - size.y;
                size.y += extra;
                center.y += extra * 0.5f;
            }

            box.center = center;
            box.size = size;
        }

        bool TryRendererBounds(out Vector3 min, out Vector3 max)
        {
            min = max = Vector3.zero;
            var renderers = GetComponentsInChildren<Renderer>();
            var any = false;
            for (var i = 0; i < renderers.Length; i++)
            {
                var local = renderers[i].localBounds;
                if (local.size.sqrMagnitude < 0.0000001f)
                    continue;

                var ext = local.extents;
                for (var x = -1; x <= 1; x += 2)
                {
                    for (var y = -1; y <= 1; y += 2)
                    {
                        for (var z = -1; z <= 1; z += 2)
                        {
                            var corner = renderers[i].transform.TransformPoint(
                                local.center + Vector3.Scale(ext, new Vector3(x, y, z)));
                            var at = transform.InverseTransformPoint(corner);
                            if (!any)
                            {
                                min = max = at;
                                any = true;
                            }
                            else
                            {
                                min = Vector3.Min(min, at);
                                max = Vector3.Max(max, at);
                            }
                        }
                    }
                }
            }

            return any;
        }

        float ContentTop()
        {
            if (TryRendererBounds(out _, out Vector3 max))
                return max.y;

            return 1f;
        }

        void BuildLabel(string displayName, float top)
        {
            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            label.transform.localPosition = new Vector3(0f, top + 0.12f, 0f);
            label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f);
            label.transform.localScale = Vector3.one * 0.22f;

            var text = label.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = displayName;
            text.fontSize = 3.2f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.rectTransform.sizeDelta = new Vector2(8f, 1.4f);
            _labelMaterial = text.fontMaterial;
        }
    }
}
