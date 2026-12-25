using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fairground.View
{
    /// <summary>
    /// World-space line in front of the headset so plane detection has a visible state.
    /// TextMeshPro faces the user. Legacy Text renders mirrored on Quest.
    /// </summary>
    public sealed class PlaneDetectionStatusView : MonoBehaviour
    {
        const float Distance = 1.15f;
        const float CanvasScale = 0.0012f;

        TextMeshProUGUI _text;
        Canvas _canvas;
        Transform _camera;
        bool _temporary;
        string _notice;
        float _until;

        // Reuse the map's label, or create a scene-local one in a booth without plane detection.
        internal static void Transition(string message, float seconds = float.PositiveInfinity)
        {
            var view = Object.FindAnyObjectByType<PlaneDetectionStatusView>();
            if (view == null)
            {
                view = Create();
                view._temporary = true;
            }
            view._notice = message;
            view._until = Time.unscaledTime + seconds;
            view.Present(null);
        }

        void LateUpdate()
        {
            if (!_temporary) return;
            if (Time.unscaledTime >= _until)
                Destroy(gameObject);
            else
                Present(null);
        }

        public static PlaneDetectionStatusView Create()
        {
            var root = new GameObject("PlaneDetectionStatus");
            var view = root.AddComponent<PlaneDetectionStatusView>();
            view.BuildLabel();
            return view;
        }

        public void Present(string message)
        {
            FollowCamera();
            if (_canvas == null || _text == null) return;
            if (Time.unscaledTime < _until) message = _notice;
            _canvas.enabled = !ExitPrompt.IsOpen && !string.IsNullOrEmpty(message);
            if (_text.text == message || !_canvas.enabled) return;
            _text.text = message;
            float height = Mathf.Clamp(_text.GetPreferredValues(message, 1240f, Mathf.Infinity).y + 40f, 90f, 340f);
            ((RectTransform)transform).sizeDelta = new Vector2(1300f, height);
        }

        void BuildLabel()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<CanvasScaler>();

            var rect = gameObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1300f, 240f);
            transform.localScale = Vector3.one * CanvasScale;
            var background = gameObject.AddComponent<Image>();
            background.color = new Color(0.035f, 0.06f, 0.11f, 0.88f);
            background.raycastTarget = false;

            var label = new GameObject("Label");
            label.transform.SetParent(transform, false);
            _text = label.AddComponent<TextMeshProUGUI>();
            _text.font = TmpFontResolver.Font();
            _text.fontSize = 36;
            _text.enableAutoSizing = true;
            _text.fontSizeMin = 28;
            _text.fontSizeMax = 36;
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = Color.white;
            _text.textWrappingMode = TextWrappingModes.Normal;
            _text.overflowMode = TextOverflowModes.Ellipsis;
            _text.raycastTarget = false;

            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(30f, 14f);
            labelRect.offsetMax = -labelRect.offsetMin;
        }

        void FollowCamera()
        {
            if (_camera == null)
                _camera = ResolveCamera();
            if (_camera == null)
                return;

            var forward = _camera.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f)
                forward = _camera.forward;
            forward.Normalize();

            if (_canvas != null && _canvas.worldCamera == null)
                _canvas.worldCamera = _camera.GetComponent<Camera>();

            transform.position = _camera.position + forward * Distance + Vector3.down * 0.28f;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        static Transform ResolveCamera()
        {
            var camera = Camera.main;
            return camera != null ? camera.transform : null;
        }
    }
}
