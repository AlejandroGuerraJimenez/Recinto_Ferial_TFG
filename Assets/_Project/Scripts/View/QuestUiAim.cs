using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Quest buttons accept the right-controller ray and the headset gaze.
    /// PlayMode tests still look with the camera, so gaze stays as a fallback.
    /// </summary>
    public static class QuestUiAim
    {
        const int HitBufferSize = 32;

        static readonly RightControllerAim Right = new RightControllerAim(null);
        static readonly RaycastHit[] HitBuffer = new RaycastHit[HitBufferSize];
        static Camera _mainCamera;

        /// <summary>
        /// Headset camera, reused while it is still the tagged MainCamera.
        /// PlayMode tests untag the previous camera and create a new one, so a
        /// destroyed-only check would keep aiming from the old viewpoint.
        /// </summary>
        public static Camera MainCamera
        {
            get
            {
                if (_mainCamera == null
                    || !_mainCamera.isActiveAndEnabled
                    || !_mainCamera.CompareTag("MainCamera"))
                    _mainCamera = Camera.main;
                return _mainCamera;
            }
        }

        public static bool Hits(Transform target, float reach)
        {
            return Hits(target, reach, QueryTriggerInteraction.Ignore);
        }

        public static bool Hits(Transform target, float reach, QueryTriggerInteraction triggers)
        {
            if (target == null)
                return false;

            if (Right.TryGetRay(out Ray controller) && RayHits(controller, target, reach, triggers))
                return true;

            Camera camera = MainCamera;
            return camera != null
                && RayHits(new Ray(camera.transform.position, camera.transform.forward), target, reach, triggers);
        }

        public static bool HitsAny(Transform target, float reach)
        {
            if (target == null)
                return false;

            if (Right.TryGetRay(out Ray controller) && RayHitsAny(controller, target, reach))
                return true;

            Camera camera = MainCamera;
            return camera != null
                && RayHitsAny(new Ray(camera.transform.position, camera.transform.forward), target, reach);
        }

        static bool RayHits(Ray ray, Transform target, float reach, QueryTriggerInteraction triggers)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, triggers))
                return false;

            return hit.transform == target || hit.transform.IsChildOf(target);
        }

        static bool RayHitsAny(Ray ray, Transform target, float reach)
        {
            int count = Physics.RaycastNonAlloc(
                ray,
                HitBuffer,
                reach,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = HitBuffer[i].transform;
                if (hit == target || hit.IsChildOf(target))
                    return true;
            }

            return false;
        }
    }
}
