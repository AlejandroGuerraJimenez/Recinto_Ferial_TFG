using UnityEngine;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Stick displacement that stops or slides on booth solids. The headset pose is never rewritten.
    /// </summary>
    public static class AttractionLocomotion
    {
        public const float Radius = 0.22f;
        public const float Skin = 0.02f;
        const float MinHeight = 0.9f;

        public static Vector3 Resolve(Vector3 headWorld, Vector3 delta, int mask)
        {
            delta.y = 0f;
            if (delta.sqrMagnitude < 0.0000001f)
                return Vector3.zero;

            Capsule(headWorld, out Vector3 top, out Vector3 bottom);
            Vector3 direction = delta.normalized;
            float distance = delta.magnitude + Skin;

            if (Physics.CapsuleCast(
                    top,
                    bottom,
                    Radius,
                    direction,
                    out RaycastHit hit,
                    distance,
                    mask,
                    QueryTriggerInteraction.Ignore))
            {
                float travel = Mathf.Max(0f, hit.distance - Skin);
                Vector3 stepped = direction * travel;
                Vector3 remaining = delta - direction * Mathf.Min(delta.magnitude, travel);
                Vector3 slide = Vector3.ProjectOnPlane(remaining, hit.normal);
                slide.y = 0f;
                if (slide.sqrMagnitude > 0.0000001f)
                {
                    Vector3 slideDir = slide.normalized;
                    float slideDistance = slide.magnitude + Skin;
                    Vector3 slideTop = top + stepped;
                    Vector3 slideBottom = bottom + stepped;
                    if (Physics.CapsuleCast(
                            slideTop,
                            slideBottom,
                            Radius,
                            slideDir,
                            out RaycastHit slideHit,
                            slideDistance,
                            mask,
                            QueryTriggerInteraction.Ignore))
                    {
                        slide = slideDir * Mathf.Max(0f, slideHit.distance - Skin);
                    }
                }

                return stepped + slide;
            }

            Vector3 destination = headWorld + delta;
            Capsule(destination, out Vector3 destTop, out Vector3 destBottom);
            if (Physics.CheckCapsule(destTop, destBottom, Radius, mask, QueryTriggerInteraction.Ignore)
                && !Physics.CheckCapsule(top, bottom, Radius, mask, QueryTriggerInteraction.Ignore))
            {
                return Vector3.zero;
            }

            return delta;
        }

        static void Capsule(Vector3 headWorld, out Vector3 top, out Vector3 bottom)
        {
            float height = Mathf.Max(MinHeight, headWorld.y);
            top = new Vector3(headWorld.x, height - Radius, headWorld.z);
            bottom = new Vector3(headWorld.x, Radius + 0.04f, headWorld.z);
            if (top.y < bottom.y)
                top.y = bottom.y;
        }
    }
}
