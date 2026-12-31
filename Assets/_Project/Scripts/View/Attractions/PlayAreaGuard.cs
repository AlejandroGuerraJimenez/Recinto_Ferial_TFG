using Fairground.Model.Attractions;
using TMPro;
using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Measures the headset against a booth play area. Room-scale invasion never moves the camera;
    /// it only blocks new scoring actions and shows a short notice.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayAreaGuard : MonoBehaviour
    {
        public const string NoticeText = "Vuelve a la zona de juego";

        static PlayAreaGuard _active;

        PlayAreaRules _rules;
        Transform _space;
        Transform _head;
        Transform _notice;
        TextMeshPro _caption;
        bool _allowed = true;

        public bool PlayerAllowed => _allowed;

        public static PlayAreaGuard Active => _active;

        public static PlayAreaGuard Attach(GameObject xrOrigin, Transform machineSpace, PlayAreaRules rules)
        {
            if (xrOrigin == null || machineSpace == null || rules == null)
                return null;

            PlayAreaGuard guard = xrOrigin.GetComponent<PlayAreaGuard>();
            if (guard == null)
                guard = xrOrigin.AddComponent<PlayAreaGuard>();

            guard.Configure(machineSpace, rules);
            return guard;
        }

        public static bool AllowsThrow(Vector3 originWorld)
        {
            return _active == null || _active.CanStartAction(originWorld);
        }

        public static bool AllowsScore()
        {
            return _active == null || _active._allowed;
        }

        public static bool AllowsReleasedAction(bool releasedFromValidPose)
        {
            return PlayAreaRules.CanResolveReleasedAction(releasedFromValidPose);
        }

        public void Configure(Transform machineSpace, PlayAreaRules rules)
        {
            _space = machineSpace;
            _rules = rules;
            _allowed = true;
            Camera camera = GetComponentInChildren<Camera>();
            _head = camera != null ? camera.transform : null;
            EnsureNotice();
            SetNoticeVisible(false);
            _active = this;
        }

        public bool CanStartAction(Vector3 originWorld)
        {
            if (_rules == null || _space == null)
                return true;

            Vector3 origin = _space.InverseTransformPoint(originWorld);
            return _rules.CanStartAction(_allowed, origin.x, origin.y, origin.z);
        }

        void OnEnable() => _active = this;

        void OnDisable()
        {
            if (_active == this)
                _active = null;
            SetNoticeVisible(false);
        }

        void LateUpdate()
        {
            if (_rules == null || _space == null || _head == null)
                return;

            Vector3 local = _space.InverseTransformPoint(_head.position);
            _allowed = _rules.IsPlayerAllowed(local.x, local.y, local.z, _allowed);
            SetNoticeVisible(!_allowed);
            FollowHead();
        }

        void EnsureNotice()
        {
            if (_notice != null || _head == null)
                return;

            _notice = HudSignPanel.Create(_head, HudSignPanel.NoticeSize, "PlayAreaNotice", clickable: false);
            _notice.localPosition = new Vector3(0f, -0.28f, 0.85f);
            _notice.localRotation = Quaternion.Euler(0f, 180f, 0f);
            _caption = HudSignPanel.CaptionOnSign(_notice, NoticeText, 0.05f, 0.12f);
            if (_caption != null)
                _caption.color = new Color(1f, 0.86f, 0.35f, 1f);
        }

        void FollowHead()
        {
            if (_notice == null || _head == null)
                return;

            if (_notice.parent != _head)
                _notice.SetParent(_head, false);

            _notice.localPosition = new Vector3(0f, -0.28f, 0.85f);
            _notice.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        void SetNoticeVisible(bool visible)
        {
            if (_notice != null && _notice.gameObject.activeSelf != visible)
                _notice.gameObject.SetActive(visible);
        }
    }
}
