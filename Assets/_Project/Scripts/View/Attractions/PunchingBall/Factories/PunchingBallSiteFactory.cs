using CesiumForUnity;
using Fairground.View.Attractions.FerrisWheel;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall.Factories
{
    /// <summary>
    /// Puts the punch booth on Madison Street with Google's photorealistic United Center behind it.
    /// </summary>
    public sealed class PunchingBallSiteFactory
    {
        public const string RootName = "CesiumGeoreference";

        public void Attach(GameObject xrOrigin, Transform[] boothRoots)
        {
            CesiumGeoreference georeference = CreateGeoreference();
            CreateTileset(georeference.transform);
            HideBackdrop(boothRoots);
            Adopt(georeference.transform, boothRoots);
            Adopt(georeference.transform, xrOrigin != null ? xrOrigin.transform : null);
            DisableSpawnAlign(xrOrigin);
            RegisterHeadsetCamera(georeference, xrOrigin);
        }

        static CesiumGeoreference CreateGeoreference()
        {
            var root = new GameObject(RootName);
            var georeference = root.AddComponent<CesiumGeoreference>();
            georeference.SetOriginLongitudeLatitudeHeight(
                PunchingBallSiteLayout.Longitude,
                PunchingBallSiteLayout.Latitude,
                PunchingBallSiteLayout.GroundHeightMeters);
            return georeference;
        }

        static void CreateTileset(Transform parent)
        {
            if (!CesiumIonToken.TryRead(out string token))
            {
                Debug.LogError(
                    "[PunchingBall] No Cesium ion token. The booth still works, but the United Center tiles were not created. " +
                    "Add the token to " + CesiumIonToken.ProjectAssetPath +
                    " or set the " + CesiumIonToken.EnvironmentVariable + " environment variable.");
                return;
            }

            var tilesetObject = new GameObject("GooglePhotorealisticTiles");
            tilesetObject.SetActive(false);
            tilesetObject.transform.SetParent(parent, false);
            var tileset = tilesetObject.AddComponent<Cesium3DTileset>();
            bool quest = Application.platform == RuntimePlatform.Android;
            tileset.tilesetSource = CesiumDataSource.FromCesiumIon;
            tileset.ionAssetID = PunchingBallSiteLayout.GooglePhotorealisticAssetId;
            tileset.ionAccessToken = token;
            tileset.showCreditsOnScreen = true;
            tileset.createPhysicsMeshes = false;
            tileset.maximumScreenSpaceError = quest
                ? PunchingBallSiteLayout.QuestMaximumScreenSpaceError
                : PunchingBallSiteLayout.EditorMaximumScreenSpaceError;
            tileset.maximumCachedBytes = quest
                ? PunchingBallSiteLayout.QuestMaximumCachedBytes
                : PunchingBallSiteLayout.EditorMaximumCachedBytes;
            tilesetObject.SetActive(true);
        }

        static void HideBackdrop(Transform[] roots)
        {
            if (roots == null)
                return;

            for (int i = 0; i < roots.Length; i++)
            {
                Transform root = roots[i];
                if (root == null)
                    continue;

                Transform[] children = root.GetComponentsInChildren<Transform>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    if (children[c].name == "BoothBack")
                        children[c].gameObject.SetActive(false);
                }
            }
        }

        static void Adopt(Transform georeference, params Transform[] roots)
        {
            if (georeference == null || roots == null)
                return;

            for (int i = 0; i < roots.Length; i++)
            {
                Transform root = roots[i];
                if (root == null || root == georeference || root.IsChildOf(georeference))
                    continue;

                Vector3 localPosition = root.position;
                Quaternion localRotation = root.rotation;
                Vector3 localScale = root.lossyScale;
                root.SetParent(georeference, false);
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
            if (!manager.additionalCameras.Contains(camera))
                manager.additionalCameras.Add(camera);
        }
    }
}
