using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// Numbers of the wheel model (<c>Blender/FerrisWheel/build_wheel.py</c>), in metres. The hub is the origin of the
    /// wheel root, the wheel turns around Z and visitors stand on the -Z side. Keep these equal to the script.
    /// </summary>
    public static class FerrisWheelLayout
    {
        public const string ModelFolder = "Models/FerrisWheel/";

        /// <summary>Centre line of the outer ring truss.</summary>
        public const float Radius = 58f;

        /// <summary>Radius of the pins the pods hang from.</summary>
        public const float HingeRadius = 61.4f;

        /// <summary>Depth of the pins: the pods hang on the front side of the wheel.</summary>
        public const float PodPlaneZ = -8.6f;

        /// <summary>Pods, evenly spaced. The hinge arms in the wheel mesh are modelled for exactly this many.</summary>
        public const int PodCount = 12;

        /// <summary>Metres from the hub down to the walk slab. The A-frame feet stand on it.</summary>
        public const float FloorBelowHub = 73f;

        /// <summary>Where a rider's feet are, relative to the pod's hinge: the middle of the pod floor.</summary>
        public static readonly Vector3 PodSeatLocal = new Vector3(0f, -6.5f, 0f);

        /// <summary>Walk radius inside the pod, clear of the glass and the side benches.</summary>
        public const float PodWalkRadius = 1.55f;

        public static Vector3 WheelCenter => Vector3.zero;

        /// <summary>Editor camera when Cesium is not around: on the platform in front of the wheel.</summary>
        public static Vector3 DesktopEye => new Vector3(0f, -FloorBelowHub + 1.7f, FerrisWheelSiteLayout.PlayerLocalZ);
    }
}
