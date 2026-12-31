using UnityEngine;

namespace Fairground.View
{
    /// <summary>
    /// Quest buttons use the selected tracked hand, then headset gaze.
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

            if (Right.TryGetRay(out Ray controller))
                return RayHits(controller, target, reach, triggers);

            Camera camera = MainCamera;
            return camera != null
                && RayHits(new Ray(camera.transform.position, camera.transform.forward), target, reach, triggers);
        }

        public static bool HitsAny(Transform target, float reach)
        {
            if (target == null)
                return false;

            if (Right.TryGetRay(out Ray controller))
                return RayHitsAny(controller, target, reach);

            Camera camera = MainCamera;
            return camera != null
                && RayHitsAny(new Ray(camera.transform.position, camera.transform.forward), target, reach);
        }

        public static bool PointsAtSign(float reach)
        {
            if (!Right.TryGetRay(out Ray ray))
            {
                var camera = MainCamera;
                if (camera == null) return false;
                ray = new Ray(camera.transform.position, camera.transform.forward);
            }
            return Physics.Raycast(ray, out var hit, reach, Attractions.AttractionPhysicsLayers.PanelRayMask, QueryTriggerInteraction.Ignore)
                && hit.transform.GetComponentInParent<Attractions.HudSignPanel>() != null;
        }

        static bool RayHits(Ray ray, Transform target, float reach, QueryTriggerInteraction triggers)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, reach, Attractions.AttractionPhysicsLayers.PanelRayMask, triggers))
                return false;

            return hit.transform == target || hit.transform.IsChildOf(target);
        }

        static bool RayHitsAny(Ray ray, Transform target, float reach)
        {
            int count = Physics.RaycastNonAlloc(
                ray,
                HitBuffer,
                reach,
                Attractions.AttractionPhysicsLayers.PanelRayMask,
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
