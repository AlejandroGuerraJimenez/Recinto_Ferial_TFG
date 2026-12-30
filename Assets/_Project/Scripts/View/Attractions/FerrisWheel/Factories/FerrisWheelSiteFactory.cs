using System.Collections.Generic;
using CesiumForUnity;
using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace Fairground.View.Attractions.FerrisWheel.Factories
{
    /// <summary>
    /// Builds the London Eye ride: georeference at the hub, Google tiles with the real wheel cut out,
    /// and the sci-fi ferris wheel at real size (58 m radius). The player stands on a slab in front of its boarding deck.
    /// </summary>
    public sealed class FerrisWheelSiteFactory
    {
        public const string RootName = "CesiumGeoreference";

        public FerrisWheelRigView Create(GameObject xrOrigin)
        {
            CesiumGeoreference georeference = CreateGeoreference();
            FerrisWheelRigView rig = CreateRide(georeference.transform);
            new FerrisWheelFactory().EnsureLighting();
            SeatOnPlatform(xrOrigin, rig.transform.parent);
            FerrisWheelTicketBooth.Place(rig.transform.parent, rig, xrOrigin);
            RegisterHeadsetCamera(georeference, xrOrigin);
            Camera camera = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            CesiumCameraManager manager = georeference.GetComponent<CesiumCameraManager>();
            // V2 cabin, from this loader (Quest was not re-run here):
            // On enter the wheel, Salir and the guide attach at once. The city stays
            // empty until a renderable tile is in the headset frustum. A missing token
            // fails immediately with "La ciudad no se ha podido cargar." No network
            // shows "Sin red. La ciudad no puede descargarse." SlowAfterSeconds = 12
            // only warns "La ciudad tarda en aparecer."; that is a delay, not proof of
            // an auth rejection. After retry the tileset request starts again.
            // Time to first mesh is unknown until a Quest capture. No visible mesh:
            // connectivity, Cesium or load errors. Auth rejection: ion read permission
            // for asset 2275207 (do not change tokens). Mesh of another place: camera,
            // orientation or georeference. Recognised London: then the cabin UI.
            ActivePhotorealisticCity.Open(georeference.gameObject, "Londres",
                () => CreateTileset(georeference.transform), manager, camera, ride: true);
            LondonLandmarkGuide.Attach(
                georeference.transform,
                xrOrigin,
                FerrisWheelSiteLayout.Longitude,
                FerrisWheelSiteLayout.Latitude,
                FerrisWheelSiteLayout.HubHeightMeters,
                georeference.GetComponent<ActivePhotorealisticCity>());
            return rig;
        }

        static CesiumGeoreference CreateGeoreference()
        {
            var root = new GameObject(RootName);
            var georeference = root.AddComponent<CesiumGeoreference>();
            georeference.SetOriginLongitudeLatitudeHeight(
                FerrisWheelSiteLayout.Longitude,
                FerrisWheelSiteLayout.Latitude,
                FerrisWheelSiteLayout.HubHeightMeters);
            return georeference;
        }

        static Cesium3DTileset CreateTileset(Transform parent)
        {
            if (!CesiumIonToken.TryRead(out string token))
            {
                Debug.LogError(
                    "[FerrisWheel] No Cesium ion token. The wheel still spins, but Google Photorealistic 3D Tiles were not created. " +
                    "Add the token to " + CesiumIonToken.ProjectAssetPath +
                    " or set the " + CesiumIonToken.EnvironmentVariable + " environment variable.");
                return null;
            }

            var tilesetObject = new GameObject("GooglePhotorealisticTiles");
            tilesetObject.SetActive(false);
            tilesetObject.transform.SetParent(parent, false);
            var tileset = tilesetObject.AddComponent<Cesium3DTileset>();
            bool quest = Application.platform == RuntimePlatform.Android;
            tileset.tilesetSource = CesiumDataSource.FromCesiumIon;
            tileset.ionAssetID = FerrisWheelSiteLayout.GooglePhotorealisticAssetId;
            tileset.ionAccessToken = token;
            tileset.showCreditsOnScreen = true;
            tileset.createPhysicsMeshes = false;
            tileset.maximumScreenSpaceError = quest
                ? FerrisWheelSiteLayout.QuestMaximumScreenSpaceError
                : FerrisWheelSiteLayout.EditorMaximumScreenSpaceError;
            tileset.maximumCachedBytes = quest
                ? FerrisWheelSiteLayout.QuestMaximumCachedBytes
                : FerrisWheelSiteLayout.EditorMaximumCachedBytes;
            tileset.maximumSimultaneousTileLoads = FerrisWheelSiteLayout.MaximumSimultaneousTileLoads;
            tileset.preloadSiblings = false;

            CutOutLondonEye(tilesetObject);
            return tileset;
        }

        /// <summary>
        /// Hides only the photorealistic London Eye. The rectangle follows the wheel plane
        /// and stays narrow along the axle, so the park and the river stay visible.
        /// </summary>
        static void CutOutLondonEye(GameObject tilesetObject)
        {
            var cutout = new GameObject("LondonEyeCutout");
            cutout.transform.SetParent(tilesetObject.transform, false);
            var polygon = cutout.AddComponent<CesiumCartographicPolygon>();
            WriteCutout(cutout.GetComponent<SplineContainer>());

            var overlay = tilesetObject.AddComponent<CesiumPolygonRasterOverlay>();
            overlay.materialKey = "Clipping";
            overlay.invertSelection = false;
            overlay.excludeSelectedTiles = true;
            overlay.polygons = new List<CesiumCartographicPolygon> { polygon };
        }

        static void WriteCutout(SplineContainer container)
        {
            if (container == null)
            {
                Debug.LogError("[FerrisWheel] The London Eye cutout has no spline, so the photorealistic wheel stays.");
                return;
            }

            var leftover = new List<Spline>();
            foreach (Spline existing in container.Splines)
                leftover.Add(existing);
            for (int i = 0; i < leftover.Count; i++)
                container.RemoveSpline(leftover[i]);

            Vector3 along = WheelDirection();
            Vector3 axle = AxleDirection();
            float halfLength = FerrisWheelSiteLayout.CutoutHalfLengthMeters;
            float halfWidth = FerrisWheelSiteLayout.CutoutHalfWidthMeters;
            Vector3[] corners =
            {
                along * halfLength + axle * halfWidth,
                -along * halfLength + axle * halfWidth,
                -along * halfLength - axle * halfWidth,
                along * halfLength - axle * halfWidth,
            };

            var spline = new Spline { Closed = true };
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 corner = corners[i];
                spline.Add(new BezierKnot(new float3(corner.x, 0f, corner.z)), TangentMode.Linear);
            }

            container.AddSpline(spline);
        }

        static FerrisWheelRigView CreateRide(Transform parent)
        {
            var axis = new GameObject("WheelAxis");
            axis.transform.SetParent(parent, false);
            axis.transform.localRotation = Quaternion.Euler(0f, FerrisWheelSiteLayout.AxisYawDegrees, 0f);

            // The model is built at real size with its hub at the origin, so it needs no scale and no offset.
            FerrisWheelRigView rig = new FerrisWheelFactory().Create();
            Transform wheelRoot = rig.transform;
            wheelRoot.SetParent(axis.transform, false);
            wheelRoot.localPosition = Vector3.zero;
            wheelRoot.localRotation = Quaternion.identity;
            wheelRoot.localScale = Vector3.one;
            CreateWalkFloor(axis.transform);
            return rig;
        }
        static void CreateWalkFloor(Transform axis)
        {
            const float thickness = FerrisWheelSiteLayout.FloorThicknessMeters;
            float top = -FerrisWheelSiteLayout.FootBelowHubMeters;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "WalkFloor";
            // The slab is only a walk surface. UI rays from the cabin must reach
            // the Thames and Westminster labels that sit beyond its rim.
            floor.layer = LayerMask.NameToLayer("Ignore Raycast");
            floor.transform.SetParent(axis, false);
            floor.transform.localPosition = new Vector3(0f, top - thickness * 0.5f, 0f);
            floor.transform.localScale = new Vector3(
                FerrisWheelSiteLayout.PlatformHalfAlongMeters * 2f,
                thickness,
                FerrisWheelSiteLayout.PlatformHalfAxleMeters * 2f);
            PrimitiveMaterialApplier.Apply(floor, new Color(0.55f, 0.52f, 0.47f, 1f));
        }

        static void SeatOnPlatform(GameObject xrOrigin, Transform axis)
        {
            if (xrOrigin == null || axis == null)
            {
                Debug.LogError("[FerrisWheel] XR Origin is missing, so the platform has no viewpoint.");
                return;
            }

            float floorY = -FerrisWheelSiteLayout.FootBelowHubMeters;
            Transform origin = xrOrigin.transform;
            origin.SetParent(axis, false);
            origin.localPosition = new Vector3(0f, floorY, FerrisWheelSiteLayout.PlayerLocalZ);
            origin.localRotation = Quaternion.identity;
            origin.localScale = Vector3.one;

            Camera camera = origin.GetComponentInChildren<Camera>();
            if (camera != null)
            {
                Vector3 local = camera.transform.localPosition;
                if (local.y < 0.5f)
                    local.y = FerrisWheelSiteLayout.EyeHeightMeters;
                camera.transform.localPosition = local;
            }

            // Floor tracking would pull the head back to the hub. Walking stays on this slab.
            Disable<AttractionSpawnAlign>(xrOrigin);
            Enable<AttractionStickMove>(xrOrigin);
        }

        /// <summary>
        /// Registers the headset camera and writes the explicit London far clip (1000 m).
        /// </summary>
        static void RegisterHeadsetCamera(CesiumGeoreference georeference, GameObject xrOrigin)
        {
            Camera camera = xrOrigin != null ? xrOrigin.GetComponentInChildren<Camera>(true) : null;
            if (camera == null || georeference == null)
                return;

            camera.farClipPlane = HeadsetClip.Resolve(
                camera.farClipPlane,
                FerrisWheelSiteLayout.HeadsetFarClipMeters);

            CesiumCameraManager manager = CesiumCameraManager.GetOrCreate(georeference.gameObject);
            if (!manager.additionalCameras.Contains(camera))
                manager.additionalCameras.Add(camera);
        }

        static void Enable<T>(GameObject host) where T : Behaviour
        {
            T behaviour = host.GetComponent<T>();
            if (behaviour != null)
                behaviour.enabled = true;
        }

        static void Disable<T>(GameObject host) where T : Behaviour
        {
            T behaviour = host.GetComponent<T>();
            if (behaviour != null)
                behaviour.enabled = false;
        }

        /// <summary>Horizontal direction of the wheel, local +X of the yawed axle, in east/up/north.</summary>
        static Vector3 WheelDirection()
        {
            float yaw = FerrisWheelSiteLayout.AxisYawDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        }

        /// <summary>Axle direction, local +Z of the yawed axle, in east/up/north.</summary>
        static Vector3 AxleDirection()
        {
            float yaw = FerrisWheelSiteLayout.AxisYawDegrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        }
    }
}
