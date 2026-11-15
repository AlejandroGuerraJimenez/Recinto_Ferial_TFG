using Fairground.Core.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View
{
    /// <summary>
    /// Static miniature for one attraction. The longest side is one unit and the base sits on y = 0.
    /// </summary>
    public static class ParcelAvatarFactory
    {
        const string BagResource = "Models/Speedbag/Speedbag";
        const string RingResource = "Models/Basketball/Ring";
        const string NetResource = "Models/Basketball/Net";
        const string BallResource = "Models/Basketball/Ball";

        static readonly Color RimColor = new Color(0.82f, 0.12f, 0.16f, 1f);
        static readonly Color SpokeColor = new Color(0.93f, 0.9f, 0.84f, 1f);
        static readonly Color HubColor = new Color(0.95f, 0.78f, 0.18f, 1f);

        static readonly Color[] CabinColors =
        {
            new Color(0.86f, 0.18f, 0.22f, 1f),
            new Color(0.95f, 0.78f, 0.18f, 1f),
            new Color(0.20f, 0.45f, 0.82f, 1f),
            new Color(0.18f, 0.62f, 0.38f, 1f),
            new Color(0.93f, 0.48f, 0.16f, 1f),
            new Color(0.58f, 0.28f, 0.72f, 1f),
        };

        static readonly Color DuckBody = new Color(0.98f, 0.82f, 0.12f, 1f);
        static readonly Color DuckBelly = new Color(0.96f, 0.94f, 0.88f, 1f);
        static readonly Color DuckBeak = new Color(0.95f, 0.46f, 0.08f, 1f);
        static readonly Color DuckEye = new Color(0.08f, 0.06f, 0.05f, 1f);

        static readonly Color DartBarrel = new Color(0.28f, 0.62f, 0.95f, 1f);
        static readonly Color DartGrip = new Color(0.12f, 0.34f, 0.72f, 1f);
        static readonly Color DartTip = new Color(0.96f, 0.8f, 0.18f, 1f);
        static readonly Color DartFlight = new Color(0.9f, 0.14f, 0.18f, 1f);

        public static Transform Create(AttractionId attractionId, Transform parent)
        {
            Transform avatar;
            switch (attractionId)
            {
                case AttractionId.FerrisWheel:
                    avatar = FerrisWheel(parent);
                    break;
                case AttractionId.DuckFishing:
                    avatar = Duck(parent);
                    break;
                case AttractionId.BalloonThrow:
                    avatar = Dart(parent);
                    break;
                case AttractionId.PunchingBall:
                    avatar = Bag(parent);
                    break;
                case AttractionId.BasketballHoop:
                    avatar = Hoop(parent);
                    break;
                default:
                    throw new System.ArgumentOutOfRangeException(
                        nameof(attractionId),
                        attractionId,
                        "Parcel avatar is missing.");
            }

            Seat(avatar);
            return avatar;
        }

        static Transform FerrisWheel(Transform parent)
        {
            var root = new GameObject("FerrisWheel");
            root.transform.SetParent(parent, false);

            var wheel = new GameObject("Wheel");
            wheel.transform.SetParent(root.transform, false);
            wheel.AddComponent<ParcelWheelSpin>();

            const float radius = 0.46f;
            Hub(wheel.transform);
            Rim(wheel.transform, radius);
            Spokes(wheel.transform, radius);
            Cabins(wheel.transform, radius);
            return root.transform;
        }

        static void Hub(Transform wheel)
        {
            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            hub.transform.SetParent(wheel, false);
            hub.transform.localScale = new Vector3(0.16f, 0.035f, 0.16f);
            Paint(hub, HubColor);
        }

        static void Rim(Transform wheel, float radius)
        {
            const int segments = 14;
            float arc = (Mathf.PI * 2f * radius / segments) * 1.08f;
            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
                Part(wheel, "Rim", PrimitiveType.Cube, radial * radius, Quaternion.FromToRotation(Vector3.up, tangent), new Vector3(0.045f, arc, 0.045f), RimColor);
            }
        }

        static void Spokes(Transform wheel, float radius)
        {
            const int spokeCount = 6;
            float step = Mathf.PI * 2f / spokeCount;
            for (int i = 0; i < spokeCount; i++)
            {
                float angle = step * i + step * 0.5f;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Part(
                    wheel,
                    "Spoke",
                    PrimitiveType.Cube,
                    radial * (radius * 0.5f),
                    Quaternion.FromToRotation(Vector3.up, radial),
                    new Vector3(0.03f, radius, 0.03f),
                    SpokeColor);
            }
        }

        static void Cabins(Transform wheel, float radius)
        {
            const int count = 6;
            float step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = step * i;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Part(
                    wheel,
                    "Cabin",
                    PrimitiveType.Cube,
                    radial * radius + Vector3.up * 0.07f,
                    Quaternion.identity,
                    new Vector3(0.12f, 0.14f, 0.1f),
                    CabinColors[i]);
            }
        }

        static Transform Duck(Transform parent)
        {
            var root = new GameObject("Duck");
            root.transform.SetParent(parent, false);
            Color wing = new Color(DuckBody.r * 0.78f, DuckBody.g * 0.78f, DuckBody.b * 0.78f, 1f);

            Part(root.transform, "Body", PrimitiveType.Sphere, Vector3.zero, Quaternion.identity, new Vector3(0.3f, 0.22f, 0.36f), DuckBody);
            Part(root.transform, "Belly", PrimitiveType.Sphere, new Vector3(0f, -0.045f, 0.03f), Quaternion.identity, new Vector3(0.2f, 0.12f, 0.22f), DuckBelly);
            Part(root.transform, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0.15f), Quaternion.identity, Vector3.one * 0.17f, DuckBody);
            Part(root.transform, "Beak", PrimitiveType.Cube, new Vector3(0f, 0.1f, 0.25f), Quaternion.identity, new Vector3(0.07f, 0.038f, 0.11f), DuckBeak);
            Part(root.transform, "WingLeft", PrimitiveType.Sphere, new Vector3(-0.15f, 0.01f, -0.01f), Quaternion.Euler(0f, 0f, 16f), new Vector3(0.06f, 0.1f, 0.2f), wing);
            Part(root.transform, "WingRight", PrimitiveType.Sphere, new Vector3(0.15f, 0.01f, -0.01f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.06f, 0.1f, 0.2f), wing);
            Part(root.transform, "Tail", PrimitiveType.Cube, new Vector3(0f, 0.07f, -0.18f), Quaternion.Euler(-28f, 0f, 0f), new Vector3(0.07f, 0.07f, 0.09f), wing);
            Part(root.transform, "EyeLeft", PrimitiveType.Sphere, new Vector3(-0.05f, 0.15f, 0.21f), Quaternion.identity, Vector3.one * 0.038f, DuckEye);
            Part(root.transform, "EyeRight", PrimitiveType.Sphere, new Vector3(0.05f, 0.15f, 0.21f), Quaternion.identity, Vector3.one * 0.038f, DuckEye);
            return root.transform;
        }

        static Transform Dart(Transform parent)
        {
            var root = new GameObject("Dart");
            root.transform.SetParent(parent, false);
            // The gallery dart points along local +Z. Standing it up keeps the point off the map.
            root.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            Part(root.transform, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.09f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.03f, 0.09f, 0.03f), DartBarrel);
            Part(root.transform, "Grip", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.05f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.04f, 0.028f, 0.04f), DartGrip);
            Part(root.transform, "Tip", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.22f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.016f, 0.04f, 0.016f), DartTip);
            Part(root.transform, "Point", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.265f), Quaternion.identity, new Vector3(0.02f, 0.02f, 0.03f), DartTip);
            Part(root.transform, "FlightUp", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), Quaternion.identity, new Vector3(0.012f, 0.09f, 0.07f), DartFlight);
            Part(root.transform, "FlightSide", PrimitiveType.Cube, new Vector3(0f, 0f, -0.02f), Quaternion.identity, new Vector3(0.09f, 0.012f, 0.07f), DartFlight);
            return root.transform;
        }

        static Transform Bag(Transform parent)
        {
            var root = new GameObject("Speedbag");
            root.transform.SetParent(parent, false);
            if (!TryModel(root.transform, BagResource, Vector3.one, Quaternion.identity))
                Part(root.transform, "Bag", PrimitiveType.Capsule, new Vector3(0f, 0.45f, 0f), Quaternion.identity, new Vector3(0.32f, 0.42f, 0.32f), new Color(0.72f, 0.08f, 0.06f, 1f));

            return root.transform;
        }

        static Transform Hoop(Transform parent)
        {
            var root = new GameObject("Hoop");
            root.transform.SetParent(parent, false);
            bool ring = TryModel(root.transform, RingResource, Vector3.one, Quaternion.identity);
            bool net = TryModel(root.transform, NetResource, Vector3.one, Quaternion.identity);
            if (!ring || !net)
            {
                for (int i = root.transform.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

                FallbackHoop(root.transform);
            }

            if (!TryModel(root.transform, BallResource, Vector3.one * 0.85f, Quaternion.identity))
                Part(root.transform, "Ball", PrimitiveType.Sphere, new Vector3(0f, 0.05f, 0f), Quaternion.identity, Vector3.one * 0.16f, new Color(0.92f, 0.42f, 0.08f, 1f));

            return root.transform;
        }

        static void FallbackHoop(Transform parent)
        {
            const int segments = 16;
            const float radius = 0.26f;
            float chord = 2f * radius * Mathf.Sin(Mathf.PI / segments);
            for (int i = 0; i < segments; i++)
            {
                float angle = (Mathf.PI * 2f * i) / segments;
                Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 tangent = new Vector3(-radial.z, 0f, radial.x);
                Part(
                    parent,
                    "Rim",
                    PrimitiveType.Cube,
                    radial * radius,
                    Quaternion.FromToRotation(Vector3.up, tangent),
                    new Vector3(0.028f, chord * 1.05f, 0.028f),
                    new Color(0.9f, 0.32f, 0.08f, 1f));
            }
        }

        static bool TryModel(Transform parent, string resource, Vector3 scale, Quaternion rotation)
        {
            GameObject source = Resources.Load<GameObject>(resource);
            if (source == null)
                return false;

            GameObject visual = Object.Instantiate(source, parent, false);
            visual.name = source.name;
            visual.transform.localRotation = rotation;
            visual.transform.localScale = scale;
            visual.transform.localPosition = Vector3.zero;
            StripPhysics(visual);
            Quiet(visual);
            return true;
        }

        static void Part(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            Color color)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = rotation;
            part.transform.localScale = scale;
            Paint(part, color);
        }

        static void Paint(GameObject part, Color color)
        {
            PrimitiveMaterialApplier.Apply(part, color);
            Quiet(part);
            var collider = part.GetComponent<Collider>();
            if (collider != null)
                Object.DestroyImmediate(collider);
        }

        static void Quiet(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }
        }

        static void StripPhysics(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                Object.DestroyImmediate(colliders[i]);

            Rigidbody[] bodies = root.GetComponentsInChildren<Rigidbody>();
            for (int i = 0; i < bodies.Length; i++)
                Object.DestroyImmediate(bodies[i]);
        }

        static void Seat(Transform avatar)
        {
            if (!TryBounds(avatar, out Bounds bounds))
                return;

            float extent = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (extent < 0.0001f)
                return;

            avatar.localScale = Vector3.one / extent;
            if (!TryBounds(avatar, out bounds))
                return;

            avatar.localPosition += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
        }

        static bool TryBounds(Transform avatar, out Bounds bounds)
        {
            bounds = default;
            Transform space = avatar.parent != null ? avatar.parent : avatar;
            Renderer[] renderers = avatar.GetComponentsInChildren<Renderer>();
            bool any = false;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (!Corners(space, renderers[i], out Vector3 partMin, out Vector3 partMax))
                    continue;

                if (!any)
                {
                    min = partMin;
                    max = partMax;
                    any = true;
                }
                else
                {
                    min = Vector3.Min(min, partMin);
                    max = Vector3.Max(max, partMax);
                }
            }

            if (!any)
                return false;

            bounds = new Bounds((min + max) * 0.5f, max - min);
            return true;
        }

        static bool Corners(Transform space, Renderer renderer, out Vector3 min, out Vector3 max)
        {
            min = Vector3.zero;
            max = Vector3.zero;
            Bounds local = renderer.localBounds;
            if (local.size.sqrMagnitude < 0.0000001f)
                return false;

            Vector3 ext = local.extents;
            bool any = false;
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        Vector3 corner = renderer.transform.TransformPoint(local.center + Vector3.Scale(ext, new Vector3(x, y, z)));
                        Vector3 at = space.InverseTransformPoint(corner);
                        if (!any)
                        {
                            min = max = at;
                            any = true;
                        }
                        else
                        {
                            min = Vector3.Min(min, at);
                            max = Vector3.Max(max, at);
                        }
                    }
                }
            }

            return any;
        }
    }

    /// <summary>
    /// Turns the miniature wheel. Cabins ride with the rim.
    /// </summary>
    sealed class ParcelWheelSpin : MonoBehaviour
    {
        const float DegreesPerSecond = 22f;

        void Update()
        {
            transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.Self);
        }
    }
}
