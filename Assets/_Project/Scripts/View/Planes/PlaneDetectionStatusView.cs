using Fairground.View.Attractions;
using TMPro;
using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// World-space line in front of the headset so plane detection has a visible state.
    /// TextMeshPro faces the user. Legacy Text renders mirrored on Quest.
    /// </summary>
    public sealed class PlaneDetectionStatusView : MonoBehaviour
    {
        const float Distance = 1.15f;

        TextMeshPro _text;
        Transform _sign;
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
            if (_text == null) return;
            if (Time.unscaledTime < _until) message = _notice;
            bool show = !ExitPrompt.IsOpen && !string.IsNullOrEmpty(message);
            if (_sign != null && _sign.gameObject.activeSelf != show)
                _sign.gameObject.SetActive(show);
            if (_text.gameObject.activeSelf != show)
                _text.gameObject.SetActive(show);
            if (!show || _text.text == message) return;
            _text.text = message;
        }

        void BuildLabel()
        {
            _sign = HudSignPanel.Create(transform, HudSignPanel.TallNoticeSize, "Sign", false);
            _text = HudSignPanel.Caption(
                transform,
                "",
                new Vector2(HudSignPanel.TallNoticeSize.x * 0.90f, HudSignPanel.TallNoticeSize.y * 0.78f),
                0.045f,
                0.10f);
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

            transform.position = _camera.position + forward * Distance + Vector3.down * 0.34f;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }

        static Transform ResolveCamera()
        {
            var camera = Camera.main;
            return camera != null ? camera.transform : null;
        }
    }
}
