using System;
using System.Collections;
using System.Collections.Generic;
using CesiumForUnity;
using Fairground.Core.Attractions;
using Fairground.View.Attractions.FerrisWheel;
using Unity.Mathematics;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// One booth planted on a real street. Google Photorealistic 3D Tiles are the city.
    /// The booth faces <see cref="YawDegrees"/>, measured east of north.
    /// </summary>
    public sealed class BoothSite
    {
        public BoothSite(
            string logTag,
            string placeName,
            double latitude,
            double longitude,
            double groundHeightMeters,
            float yawDegrees,
            float liftMeters,
            float groundScale,
            params string[] hiddenPieces)
        {
            LogTag = logTag;
            PlaceName = placeName;
            Latitude = latitude;
            Longitude = longitude;
            GroundHeightMeters = groundHeightMeters;
            YawDegrees = yawDegrees;
            LiftMeters = liftMeters;
            GroundScale = groundScale;
            HiddenPieces = hiddenPieces ?? new string[0];
        }

        public string LogTag { get; }

        public string PlaceName { get; }

        public double Latitude { get; }

        public double Longitude { get; }

        public double GroundHeightMeters { get; }

        public float YawDegrees { get; }

        /// <summary>
        /// Metres the booth floor sits above the sampled street. The map stays whole underneath.
        /// </summary>
        public const float AboveMapMeters = 2f;

        /// <summary>Metres the booth sits above the sampled street.</summary>
        public float LiftMeters { get; }

        /// <summary>Uniform scale for the booth Ground plane. Zero leaves the authored size.</summary>
        public float GroundScale { get; }

        public string[] HiddenPieces { get; }

        /// <summary>
        /// How far the headset camera renders the map from this booth. A site whose landmark is
        /// farther than the default raises it.
        /// </summary>
        public float RenderDistanceMeters { get; set; } = PhotorealisticBoothSiteFactory.MaximumRenderDistanceMeters;
    }

    /// <summary>
    /// Parents a booth and its rig under a Cesium georeference and loads the photorealistic tiles.
    /// </summary>
    public sealed class PhotorealisticBoothSiteFactory
    {
        public const string RootName = "CesiumGeoreference";
        public const long GooglePhotorealisticAssetId = 2275207;
        public const float EditorMaximumScreenSpaceError = 8f;
        /// <summary>
        /// Quest profile kept at screen-space error 32 and 128 MiB of cache per tileset.
        /// One-parameter variants (error only, then cache only) still have to be timed on the
        /// headset: time to play, time to recognise the landmark, memory and frame time, first
        /// visit and revisit. Camera clip, downloaded volume and the in-memory cache are
        /// separate, and the cache is not assumed to survive a scene change. Until those
        /// captures exist, this pair stays: it is the one that already lets a round start
        /// without dropping the landmark.
        /// </summary>
        public const float QuestMaximumScreenSpaceError = 32f;
        public const long EditorMaximumCachedBytes = 512L * 1024L * 1024L;
        public const long QuestMaximumCachedBytes = 128L * 1024L * 1024L;

        /// <summary>Conservative simultaneous tile loads. Cesium's default is 20.</summary>
        public const uint MaximumSimultaneousTileLoads = 10;

        /// <summary>
        /// How far the headset camera renders the map around a booth. The landmarks sit within about 130 m,
        /// so the city beyond this is not drawn and not streamed. A site can override it with
        /// <see cref="BoothSite.RenderDistanceMeters"/>. The ferris wheel has its own, larger view.
        /// </summary>
        public const float MaximumRenderDistanceMeters = 300f;

        public void Attach(GameObject xrOrigin, Transform[] boothRoots, BoothSite site)
        {
            if (site == null)
                return;

            CesiumGeoreference georeference = CreateGeoreference(site);
            Transform heading = CreateHeading(georeference.transform, site.YawDegrees);
            HideBackdrop(boothRoots, site.HiddenPieces);
            FitGround(boothRoots, site.GroundScale);
            Adopt(heading, boothRoots);
            Adopt(heading, xrOrigin != null ? xrOrigin.transform : null);
            Seat(xrOrigin);
            DisableSpawnAlign(xrOrigin);
            // The tileset must see the play camera before it loads. Otherwise the Editor
            // scene camera, zoomed out, keeps the coarse aerial tile and the city stays flat.
            RegisterHeadsetCamera(georeference, xrOrigin, site.RenderDistanceMeters);
            BindCity(georeference, xrOrigin, site);
        }

        static void BindCity(CesiumGeoreference georeference, GameObject xrOrigin, BoothSite site)
        {
            if (georeference == null)
                return;

            Camera camera = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            CesiumCameraManager manager = georeference.GetComponent<CesiumCameraManager>();
            ActivePhotorealisticCity.Open(georeference.gameObject, site.PlaceName,
                () => CreateTileset(georeference.transform, site), manager, camera);
        }

        static CesiumGeoreference CreateGeoreference(BoothSite site)
        {
            var root = new GameObject(RootName);
            var georeference = root.AddComponent<CesiumGeoreference>();
            georeference.SetOriginLongitudeLatitudeHeight(
                site.Longitude,
                site.Latitude,
                site.GroundHeightMeters + site.LiftMeters);
            return georeference;
        }

        /// <summary>
        /// Turns the booth toward the landmark. The tiles stay on the georeference, in true east/north,
        /// so a script that resets a prop's local rotation still faces the parent heading.
        /// </summary>
        static Transform CreateHeading(Transform georeference, float yawDegrees)
        {
            var heading = new GameObject("SiteHeading");
            heading.transform.SetParent(georeference, false);
            heading.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            return heading.transform;
        }

        static Cesium3DTileset CreateTileset(Transform parent, BoothSite site)
        {
            if (!CesiumIonToken.TryRead(out string token))
            {
                Debug.LogError(
                    site.LogTag + " No Cesium ion token. The booth still works, but the " + site.PlaceName +
                    " tiles were not created. Add the token to " + CesiumIonToken.ProjectAssetPath +
                    " or set the " + CesiumIonToken.EnvironmentVariable + " environment variable.");
                return null;
            }

            var tilesetObject = new GameObject("GooglePhotorealisticTiles");
            tilesetObject.SetActive(false);
            tilesetObject.transform.SetParent(parent, false);
            var tileset = tilesetObject.AddComponent<Cesium3DTileset>();
            bool quest = Application.platform == RuntimePlatform.Android;
            tileset.tilesetSource = CesiumDataSource.FromCesiumIon;
            tileset.ionAssetID = GooglePhotorealisticAssetId;
            tileset.ionAccessToken = token;
            tileset.showCreditsOnScreen = true;
            tileset.createPhysicsMeshes = false;
            tileset.maximumScreenSpaceError = quest
                ? QuestMaximumScreenSpaceError
                : EditorMaximumScreenSpaceError;
            tileset.maximumCachedBytes = quest
                ? QuestMaximumCachedBytes
                : EditorMaximumCachedBytes;
            tileset.maximumSimultaneousTileLoads = MaximumSimultaneousTileLoads;
            tileset.preloadSiblings = false;
            var align = tilesetObject.AddComponent<BoothPlaneAlign>();
            align.Begin(parent.GetComponent<CesiumGeoreference>(), tileset, site);
            return tileset;
        }

        /// <summary>
        /// Eye height in the Cesium frame. A camera left on the floor sits inside the
        /// photorealistic street and the city reads as a flat sheet.
        /// </summary>
        const float EyeHeightMeters = 1.7f;

        static void Seat(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            Camera camera = xrOrigin.GetComponentInChildren<Camera>(true);
            if (camera == null)
                return;

            Transform eyes = camera.transform;
            Vector3 local = eyes.localPosition;
            if (local.y < 0.5f)
                local.y = EyeHeightMeters;
            eyes.localPosition = local;
        }

        static void FitGround(Transform[] roots, float scale)
        {
            if (scale <= 0f || roots == null)
                return;

            for (int i = 0; i < roots.Length; i++)
            {
                Transform root = roots[i];
                if (root == null)
                    continue;

                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    if (children[c].name != "Ground")
                        continue;

                    Vector3 local = children[c].localScale;
                    children[c].localScale = new Vector3(scale, local.y, scale);
                }
            }
        }

        static void HideBackdrop(Transform[] roots, string[] names)
        {
            if (roots == null || names == null || names.Length == 0)
                return;

            for (int i = 0; i < roots.Length; i++)
            {
                Transform root = roots[i];
                if (root == null)
                    continue;

                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    for (int n = 0; n < names.Length; n++)
                    {
                        if (children[c].name != names[n])
                            continue;

                        MeshRenderer renderer = children[c].GetComponent<MeshRenderer>();
                        if (renderer != null)
                            renderer.enabled = false;
                    }
                }
            }
        }

        static void Adopt(Transform heading, params Transform[] roots)
        {
            if (heading == null || roots == null)
                return;

            for (int i = 0; i < roots.Length; i++)
            {
                Transform root = roots[i];
                if (root == null || root == heading || root.IsChildOf(heading))
                    continue;

                Vector3 localPosition = root.position;
                Quaternion localRotation = root.rotation;
                Vector3 localScale = root.lossyScale;
                root.SetParent(heading, false);
                root.localPosition = localPosition;
                root.localRotation = localRotation;
                root.localScale = localScale;
            }
        }

        static void DisableSpawnAlign(GameObject xrOrigin)
        {
            if (xrOrigin == null)
                return;

            AttractionSpawnAlign align = xrOrigin.GetComponent<AttractionSpawnAlign>();
            if (align != null)
                align.enabled = false;
        }

        static void RegisterHeadsetCamera(CesiumGeoreference georeference, GameObject xrOrigin, float renderDistanceMeters)
        {
            Camera camera = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            if (camera == null || georeference == null)
                return;

            camera.farClipPlane = HeadsetClip.Resolve(camera.farClipPlane, renderDistanceMeters);

            CesiumCameraManager manager = CesiumCameraManager.GetOrCreate(georeference.gameObject);
            manager.useMainCamera = true;
            manager.useSceneViewCameraInEditor = false;
            if (!manager.additionalCameras.Contains(camera))
                manager.additionalCameras.Add(camera);
        }
    }

    /// <summary>
    /// Seats the booth above the photorealistic street. The guessed ellipsoid height
    /// leaves a gap; the tileset's own surface is the height the stage clears.
    /// The map stays whole under the floor.
    /// </summary>
    public sealed class BoothPlaneAlign : MonoBehaviour
    {
        const double MetersPerDegreeLatitude = 111320.0;
        const double SampleRadiusMeters = 8.0;

        CesiumGeoreference _georeference;
        Cesium3DTileset _tileset;
        BoothSite _site;

        public void Begin(CesiumGeoreference georeference, Cesium3DTileset tileset, BoothSite site)
        {
            _georeference = georeference;
            _tileset = tileset;
            _site = site;
        }

        void Start()
        {
            StartCoroutine(Align());
        }

        IEnumerator Align()
        {
            // The booth is already standing on the researched estimate. Samples taken before
            // the street mesh exists come back empty or tens of metres off, so those are ignored
            // and the player is not dropped onto the ellipsoid. A few retries cover that gap.
            const int attempts = 4;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                if (attempt == 0)
                    yield return null;
                else
                    yield return new WaitForSeconds(1.5f);

                if (_tileset == null || _georeference == null || _site == null)
                    yield break;

                if (!ActivePhotorealisticCity.Owns(_tileset))
                    yield break;

                double3[] probes = StreetProbes(_site.Longitude, _site.Latitude);
                var task = _tileset.SampleHeightMostDetailed(probes);
                yield return new WaitForTask(task);
                if (!ActivePhotorealisticCity.Owns(_tileset))
                    yield break;

                CesiumSampleHeightResult result;
                try
                {
                    result = task.Result;
                }
                catch (Exception error)
                {
                    Debug.LogWarning(_site.LogTag + " Street height sample failed: " + error.Message);
                    NoteHeightMiss();
                    continue;
                }

                if (!TryMedianHeight(result, out double street))
                {
                    Debug.LogWarning(_site.LogTag + " The city tiles did not report a street height yet.");
                    NoteHeightMiss();
                    continue;
                }

                if (!BoothHeightPolicy.TryAccept(_site.GroundHeightMeters, street, out double accepted))
                {
                    Debug.LogWarning(
                        _site.LogTag + " Street sample " + street.ToString("0.0") +
                        " m is too far from the estimate " + _site.GroundHeightMeters.ToString("0.0") +
                        " m. The booth stays on the estimate.");
                    NoteHeightMiss();
                    continue;
                }

                _georeference.SetOriginLongitudeLatitudeHeight(
                    _site.Longitude,
                    _site.Latitude,
                    accepted + _site.LiftMeters);

                yield break;
            }

            Debug.LogWarning(_site.LogTag + " No plausible street height arrived. The booth stays on the estimate.");
        }

        static void NoteHeightMiss()
        {
            if (ActivePhotorealisticCity.Current != null)
                ActivePhotorealisticCity.Current.NoteHeightMiss();
        }

        static double3[] StreetProbes(double longitude, double latitude)
        {
            double metersPerDegreeLongitude = MetersPerDegreeLatitude * Math.Cos(latitude * Math.PI / 180.0);
            double dLat = SampleRadiusMeters / MetersPerDegreeLatitude;
            double dLon = metersPerDegreeLongitude > 1.0 ? SampleRadiusMeters / metersPerDegreeLongitude : 0.0;
            return new[]
            {
                new double3(longitude, latitude, 0.0),
                new double3(longitude, latitude + dLat, 0.0),
                new double3(longitude, latitude - dLat, 0.0),
                new double3(longitude + dLon, latitude, 0.0),
                new double3(longitude - dLon, latitude, 0.0),
            };
        }

        static bool TryMedianHeight(CesiumSampleHeightResult result, out double height)
        {
            height = 0.0;
            if (result == null || result.sampleSuccess == null || result.longitudeLatitudeHeightPositions == null)
                return false;

            var heights = new List<double>();
            int count = Math.Min(result.sampleSuccess.Length, result.longitudeLatitudeHeightPositions.Length);
            for (int i = 0; i < count; i++)
            {
                if (result.sampleSuccess[i])
                    heights.Add(result.longitudeLatitudeHeightPositions[i].z);
            }

            if (heights.Count == 0)
                return false;

            heights.Sort();
            height = heights[heights.Count / 2];
            return true;
        }
    }
}
