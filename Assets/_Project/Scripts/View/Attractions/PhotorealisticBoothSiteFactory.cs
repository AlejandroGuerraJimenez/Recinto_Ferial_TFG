using System;
using System.Collections;
using System.Collections.Generic;
using CesiumForUnity;
using Fairground.View.Attractions.FerrisWheel;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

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

        /// <summary>Metres the booth sits above the sampled street.</summary>
        public float LiftMeters { get; }

        /// <summary>Uniform scale for the booth Ground plane. Zero leaves the authored size.</summary>
        public float GroundScale { get; }

        public string[] HiddenPieces { get; }
    }

    /// <summary>
    /// Parents a booth and its rig under a Cesium georeference and loads the photorealistic tiles.
    /// </summary>
    public sealed class PhotorealisticBoothSiteFactory
    {
        public const string RootName = "CesiumGeoreference";
        public const long GooglePhotorealisticAssetId = 2275207;
        public const float EditorMaximumScreenSpaceError = 8f;
        public const float QuestMaximumScreenSpaceError = 32f;
        public const long EditorMaximumCachedBytes = 512L * 1024L * 1024L;
        public const long QuestMaximumCachedBytes = 128L * 1024L * 1024L;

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
            RegisterHeadsetCamera(georeference, xrOrigin);
            CreateTileset(georeference.transform, site, boothRoots);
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

        static void CreateTileset(Transform parent, BoothSite site, Transform[] boothRoots)
        {
            if (!CesiumIonToken.TryRead(out string token))
            {
                Debug.LogError(
                    site.LogTag + " No Cesium ion token. The booth still works, but the " + site.PlaceName +
                    " tiles were not created. Add the token to " + CesiumIonToken.ProjectAssetPath +
                    " or set the " + CesiumIonToken.EnvironmentVariable + " environment variable.");
                return;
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
            CutOutStage(tilesetObject, parent, site, boothRoots);
            tilesetObject.SetActive(true);
            var align = parent.gameObject.AddComponent<BoothPlaneAlign>();
            align.Begin(parent.GetComponent<CesiumGeoreference>(), tileset, site);
        }

        const string StageName = "Ground";
        const float StageMarginMeters = 0.15f;

        /// <summary>
        /// Cuts the city to the stage pad, the same way the London Eye cut follows the wheel.
        /// The pad fills the opening, and the city stops just outside its rim.
        /// </summary>
        static void CutOutStage(GameObject tilesetObject, Transform georeference, BoothSite site, Transform[] boothRoots)
        {
            if (!TryStageFootprint(boothRoots, georeference, out Vector3[] corners))
            {
                Debug.LogError(site.LogTag + " The booth has no Ground pad, so the city still loads under the stage.");
                return;
            }

            var cutout = new GameObject("StageCutout");
            cutout.transform.SetParent(georeference, false);
            var polygon = cutout.AddComponent<CesiumCartographicPolygon>();
            WriteStageCutout(cutout.GetComponent<SplineContainer>(), site, corners);

            var overlay = tilesetObject.AddComponent<CesiumPolygonRasterOverlay>();
            overlay.materialKey = "Clipping";
            overlay.invertSelection = false;
            overlay.excludeSelectedTiles = true;
            overlay.polygons = new List<CesiumCartographicPolygon> { polygon };
        }

        static bool TryStageFootprint(Transform[] roots, Transform georeference, out Vector3[] corners)
        {
            corners = null;
            Transform stage = FindStage(roots);
            if (stage == null || georeference == null)
                return false;

            MeshFilter filter = stage.GetComponent<MeshFilter>();
            Bounds bounds = filter != null && filter.sharedMesh != null
                ? filter.sharedMesh.bounds
                : new Bounds(Vector3.zero, new Vector3(10f, 0f, 10f));
            Vector3 extra = new Vector3(
                StageMarginMeters / Mathf.Max(0.001f, stage.lossyScale.x),
                0f,
                StageMarginMeters / Mathf.Max(0.001f, stage.lossyScale.z));
            Vector3 extents = bounds.extents + extra;
            Vector3 center = bounds.center;
            Vector3[] local =
            {
                center + new Vector3(-extents.x, 0f, -extents.z),
                center + new Vector3(extents.x, 0f, -extents.z),
                center + new Vector3(extents.x, 0f, extents.z),
                center + new Vector3(-extents.x, 0f, extents.z),
            };

            corners = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                Vector3 at = georeference.InverseTransformPoint(stage.TransformPoint(local[i]));
                corners[i] = new Vector3(at.x, 0f, at.z);
            }

            return true;
        }

        static Transform FindStage(Transform[] roots)
        {
            if (roots == null)
                return null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null)
                    continue;

                Transform[] children = roots[i].GetComponentsInChildren<Transform>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    if (children[c].name == StageName)
                        return children[c];
                }
            }

            return null;
        }

        static void WriteStageCutout(SplineContainer container, BoothSite site, Vector3[] corners)
        {
            if (container == null)
            {
                Debug.LogError(site.LogTag + " The stage cutout has no spline, so the city still loads under the booth.");
                return;
            }

            var leftover = new List<Spline>();
            foreach (Spline existing in container.Splines)
                leftover.Add(existing);
            for (int i = 0; i < leftover.Count; i++)
                container.RemoveSpline(leftover[i]);

            var spline = new Spline { Closed = true };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 corner = corners[i];
                spline.Add(new BezierKnot(new float3(corner.x, 0f, corner.z)), TangentMode.Linear);
            }

            container.AddSpline(spline);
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

        static void RegisterHeadsetCamera(CesiumGeoreference georeference, GameObject xrOrigin)
        {
            Camera camera = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            if (camera == null || georeference == null)
                return;

            CesiumCameraManager manager = CesiumCameraManager.GetOrCreate(georeference.gameObject);
            manager.useMainCamera = true;
            manager.useSceneViewCameraInEditor = false;
            if (!manager.additionalCameras.Contains(camera))
                manager.additionalCameras.Add(camera);
        }
    }

    /// <summary>
    /// Drops the photorealistic street onto the booth plane. The guessed ellipsoid height
    /// leaves a gap; the tileset's own surface is the height the plane has to meet.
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
            StartCoroutine(Align());
        }

        IEnumerator Align()
        {
            yield return null;
            if (_tileset == null || _georeference == null || _site == null)
                yield break;

            double3[] probes = StreetProbes(_site.Longitude, _site.Latitude);
            var task = _tileset.SampleHeightMostDetailed(probes);
            yield return new WaitForTask(task);

            CesiumSampleHeightResult result;
            try
            {
                result = task.Result;
            }
            catch (Exception error)
            {
                Debug.LogWarning(_site.LogTag + " Street height sample failed: " + error.Message);
                yield break;
            }

            if (!TryMedianHeight(result, out double street))
            {
                Debug.LogWarning(_site.LogTag + " The city tiles did not report a street height, so the booth plane was left at the estimate.");
                yield break;
            }

            // Two centimetres under the booth plane, then the per-site lift.
            _georeference.SetOriginLongitudeLatitudeHeight(
                _site.Longitude,
                _site.Latitude,
                street + 0.02 + _site.LiftMeters);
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
