using System;
using System.Collections.Generic;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.View.Attractions.BalloonThrow;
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
        const float Lift = 0.02f;
        const float MarkerHeight = 3f;
        const float MarkerFraction = 0.06f;
        const float MarkerMin = 0.06f;
        const float MarkerMax = 0.16f;
        const float FallbackWidth = 2f;
        const float FallbackDepth = 1f;
        const string MapResource = "Maps/WorldMap";

        readonly List<ParcelPad> _pads = new List<ParcelPad>();
        Transform _root;
        Transform _map;
        Material _mapMaterial;
        string _planeId;
        bool _pinned;
        bool _hasLayout;
        int _boundaryStamp;
        Vector3 _surfacePosition;
        Quaternion _surfaceRotation;

        const float MoveEpsilonSqr = 0.0001f;
        const float TurnEpsilon = 0.25f;

        public void Show(PlaneSurfaceVisual surface, Ray? aim)
        {
            if (_pinned)
            {
                Highlight(aim);
                return;
            }

            if (surface == null)
            {
                Hide();
                return;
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

            Highlight(aim);
        }

        /// <summary>
        /// Stops moving the map and keeps it on <paramref name="surface"/>.
        /// </summary>
        public void PinTo(PlaneSurfaceVisual surface)
        {
            if (surface != null && (_root == null || _planeId != surface.Snapshot.Id || _root.parent != surface.transform))
                Show(surface, null);

            _pinned = _root != null;
        }

        public void Release()
        {
            _pinned = false;
            Hide();
        }

        public bool TryPick(Ray ray, out AttractionId attractionId, out AttractionDifficulty difficulty)
        {
            attractionId = AttractionId.None;
            difficulty = AttractionDifficulty.None;
            if (!Physics.Raycast(ray, out var hit, 16f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;

            var pad = hit.collider.GetComponentInParent<ParcelPad>();
            if (pad == null)
                return false;

            attractionId = pad.AttractionId;
            var button = hit.collider.GetComponentInParent<DifficultyButton>();
            if (button != null)
                difficulty = button.Difficulty;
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

            Release(_mapMaterial);
            _root = null;
            _map = null;
            _mapMaterial = null;
            _planeId = null;
            _pads.Clear();
            _hasLayout = false;
        }

        void CreatePads(PlaneSurfaceVisual surface)
        {
            ClearVisuals();
            _planeId = surface.Snapshot.Id;
            _root = new GameObject("Parcels").transform;
            _root.SetParent(surface.transform, false);
            _root.localRotation = Quaternion.identity;
            _map = CreateMap(_root);

            var attractions = AttractionCatalog.Playable;
            for (var i = 0; i < attractions.Length; i++)
            {
                Site(attractions[i].Id, out double latitude, out double longitude);
                _pads.Add(ParcelPad.Create(_root, attractions[i], latitude, longitude));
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

            var color = texture != null ? Color.white : new Color(0.07f, 0.31f, 0.52f, 1f);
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
                _map.localScale = new Vector3((float)longitudeSpan, (float)latitudeSpan, 1f);
            }

            var marker = Mathf.Clamp((float)longitudeSpan * MarkerFraction, MarkerMin, MarkerMax);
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
                _pads[i].SetSize(marker);
                _pads[i].transform.localPosition = new Vector3((float)x, MarkerHeight, (float)z);
            }
        }

        /// <summary>
        /// Lays the quad on the plane. Local X is east and local Y is north. The face points down.
        /// </summary>
        static Quaternion MapRotation(bool alongX)
        {
            var north = alongX ? Vector3.forward : Vector3.left;
            return Quaternion.LookRotation(Vector3.down, north);
        }

        void Highlight(Ray? aim)
        {
            var aimed = AttractionId.None;
            var difficulty = AttractionDifficulty.None;
            if (aim.HasValue && TryPick(aim.Value, out var hit, out var picked))
            {
                aimed = hit;
                difficulty = picked;
            }

            for (var i = 0; i < _pads.Count; i++)
            {
                var pad = _pads[i];
                bool on = pad.AttractionId == aimed;
                pad.SetHovered(on, on ? difficulty : AttractionDifficulty.None);
            }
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
    }

    sealed class ParcelPad : MonoBehaviour
    {
        const float AimScale = 1.18f;
        const float MinPickHeight = 0.65f;

        float _size = 1f;
        bool _aimed;
        Material _labelMaterial;
        DifficultyPopup _popup;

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
            pad.FitCollider();
            float top = pad.ContentTop();
            pad.BuildLabel(attraction.DisplayName, top);
            if (attraction.Id != AttractionId.FerrisWheel)
                pad._popup = DifficultyPopup.Create(root.transform, top);
            return pad;
        }

        public void SetSize(float size)
        {
            _size = size;
            ApplyScale();
        }

        public void SetHovered(bool aimed, AttractionDifficulty difficulty)
        {
            if (_aimed != aimed)
            {
                _aimed = aimed;
                ApplyScale();
            }

            if (_popup == null)
                return;

            if (aimed)
                _popup.Show(difficulty);
            else
                _popup.Hide();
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
            if (!TryRendererBounds(out Vector3 min, out Vector3 max))
                return;

            var size = max - min;
            var center = (min + max) * 0.5f;
            if (size.y < MinPickHeight)
            {
                var extra = MinPickHeight - size.y;
                size.y += extra;
                center.y += extra * 0.5f;
            }

            var box = gameObject.AddComponent<BoxCollider>();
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
