using Unity.XR.CoreUtils;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.XR;

namespace Fairground.View
{
    public sealed class RightControllerAim : IAimRaySource
    {
        Transform _controller, _left;
        static bool _preferRight = true;
        public static bool UsingRight { get; private set; } = true;
        public static bool HasTracking { get; private set; }
        public Transform ActiveHand => UsingRight ? _controller : _left;
        bool _clicked;

        public void ChooseHand()
        {
            bool left = QuestSelect.StickClicked(false);
            bool right = QuestSelect.StickClicked(true);
            if (!_clicked && left != right)
                _preferRight = right;
            _clicked = left || right;
        }

        internal static bool SelectRight(bool preferRight, bool rightTracked, bool leftTracked)
            => rightTracked == leftTracked ? preferRight : rightTracked;
        readonly List<InputDevice> _devices = new List<InputDevice>();

        public RightControllerAim(Transform controller) => _controller = controller;

        public bool TryGetRay(out Ray ray)
        {
            bool right = Available(ref _controller, XRNode.RightHand);
            bool left = Available(ref _left, XRNode.LeftHand);
            HasTracking = right || left;
            if (!HasTracking)
                return AimRays.Miss(out ray);

            UsingRight = SelectRight(_preferRight, right, left);
            Transform hand = ActiveHand;
            ray = new Ray(hand.position, hand.forward);
            return true;
        }

        bool Available(ref Transform hand, XRNode node)
        {
            if (!IsTracked(node)) return false;
            if (hand != null) return hand.gameObject.activeInHierarchy;
            var origin = Object.FindAnyObjectByType<XROrigin>();
            if (origin == null)
                return false;

            hand = node == XRNode.RightHand
                ? FindNamedChild(origin.transform, "Right Controller") ?? FindNamedChild(origin.transform, "RightHand")
                : FindNamedChild(origin.transform, "Left Controller") ?? FindNamedChild(origin.transform, "LeftHand");
            return hand != null && hand.gameObject.activeInHierarchy;
        }

        static Transform FindNamedChild(Transform root, string name)
        {
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
                if (string.Equals(transforms[i].name, name, System.StringComparison.OrdinalIgnoreCase))
                    return transforms[i];

            return null;
        }

        bool IsTracked(XRNode node)
        {
            InputDevices.GetDevicesAtXRNode(node, _devices);
            if (!HasDevice())
                return false;

            return ReportsTracked();
        }

        bool HasDevice() => _devices.Count > 0 && _devices[0].isValid;

        bool ReportsTracked()
        {
            if (!_devices[0].TryGetFeatureValue(CommonUsages.isTracked, out var tracked))
                return true;

            return tracked;
        }
    }
}
