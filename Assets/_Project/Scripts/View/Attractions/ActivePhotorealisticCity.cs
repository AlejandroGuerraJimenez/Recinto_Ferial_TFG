using CesiumForUnity;
using TMPro;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// The city that is loaded right now. Leaving unregisters the play camera and drops the
    /// tileset before another destination can open. The wheel uses the same gate.
    /// </summary>
    public sealed class ActivePhotorealisticCity : MonoBehaviour
    {
        public static ActivePhotorealisticCity Current { get; private set; }

        string _place = "";
        Cesium3DTileset _tileset;
        CesiumCameraManager _cameras;
        Camera _headset;
        GameObject _offline;
        bool _released;

        public static void Open(
            GameObject host,
            string place,
            Cesium3DTileset tileset,
            CesiumCameraManager cameras,
            Camera headset)
        {
            if (host == null)
                return;

            if (Current != null && Current.gameObject != host)
                Current.Release();

            ActivePhotorealisticCity city = host.GetComponent<ActivePhotorealisticCity>();
            if (city == null)
                city = host.AddComponent<ActivePhotorealisticCity>();

            city._place = place ?? "";
            city._tileset = tileset;
            city._cameras = cameras;
            city._headset = headset;
            city._released = false;
            city.EnsureOfflineNotice();
            Current = city;
            Debug.Log("[Fairground] City " + city._place);
        }

        public static void ReleaseCurrent()
        {
            if (Current == null)
                return;

            Current.Release();
        }

        public void Release()
        {
            if (_released)
                return;

            _released = true;
            int cameras = 0;
            if (_cameras != null && _headset != null && _cameras.additionalCameras.Contains(_headset))
            {
                _cameras.additionalCameras.Remove(_headset);
                cameras = 1;
            }

            if (_tileset != null)
                Destroy(_tileset.gameObject);

            _tileset = null;
            _cameras = null;
            _headset = null;
            if (ReferenceEquals(Current, this))
                Current = null;

            Debug.Log("[Fairground] Release " + _place + " tileset=0 cameras=" + cameras);
        }

        void OnDestroy()
        {
            Release();
        }

        void LateUpdate()
        {
            if (_offline == null)
                return;

            bool offline = Application.internetReachability == NetworkReachability.NotReachable;
            if (_offline.activeSelf != offline)
                _offline.SetActive(offline);

            if (!offline || _headset == null)
                return;

            Transform eyes = _headset.transform;
            Vector3 forward = eyes.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 position = eyes.position + forward * 1.35f - right * 0.05f - Vector3.up * 0.35f;
            _offline.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
        }

        void EnsureOfflineNotice()
        {
            if (_offline != null)
                return;

            _offline = new GameObject("OfflineNotice");
            _offline.transform.SetParent(transform, false);
            var textObject = new GameObject("Text");
            textObject.transform.SetParent(_offline.transform, false);
            textObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(1f, 0.86f, 0.45f, 1f);
            text.fontSize = 0.28f;
            text.text = "Sin conexión con la ciudad.\nPuedes volver al mapa con Salir.";
            text.rectTransform.sizeDelta = new Vector2(1.3f, 0.4f);
            _offline.SetActive(false);
        }
    }
}
