using Fairground.View.Attractions;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View.Attractions.DuckFishing.Factories
{
    /// <summary>
    /// Factory: fishing rod + hook, parented to XR controller or a desktop stand-in. The rod and the hook are Blender
    /// meshes (<c>Resources/Models/DuckFishing</c>); the line is drawn between them. The hook's catch sphere and the tip
    /// sit where the mesh's bend is, so the numbers here mirror <c>HOOK_BEND</c> in <c>build_booth.py</c>.
    /// </summary>
    public sealed class FishingRodFactory
    {
        /// <summary>Where the line leaves the rod, relative to the grip. The rod points toward +Z.</summary>
        static readonly Vector3 LineOriginLocal = new Vector3(0f, 0f, 0.665f);

        /// <summary>Where the hook hangs while the line is cast, relative to the grip.</summary>
        static readonly Vector3 HookLocal = new Vector3(0f, -0.2f, 1f);

        /// <summary>The bend of the hook, relative to its origin. The last point is the tip, the middle one the catch.</summary>
        static readonly Vector3[] HookBend =
        {
            new Vector3(0f, -0.1f, 0f),
            new Vector3(0f, -0.118f, 0.012f),
            new Vector3(0f, -0.124f, 0.032f),
            new Vector3(0f, -0.108f, 0.046f),
            new Vector3(0f, -0.088f, 0.04f),
        };

        readonly DuckBoothPaint _paint = new DuckBoothPaint();

        public FishingRodView Create(GameObject xrOrigin)
        {
            Transform parent = ResolveRodParent(xrOrigin);
            var rodRoot = new GameObject("FishingRod");
            rodRoot.transform.SetParent(parent, false);
            rodRoot.transform.localPosition = Vector3.zero;
            rodRoot.transform.localRotation = Quaternion.identity;

            DuckBoothParts.Spawn(rodRoot.transform, "Rod", "Rod", Vector3.zero, _paint);
            Transform lineOrigin = CreateLineOrigin(rodRoot.transform);
            Transform hookTransform = CreateHook(rodRoot.transform);
            LineRenderer line = CreateLine(rodRoot.transform);
            var hookView = CreateHookLogic(hookTransform);
            hookView.AssignTip(hookTransform.Find("Tip"));
            rodRoot.AddComponent<DuckBoothNeonView>().Configure(_paint);

            var rod = rodRoot.AddComponent<FishingRodView>();
            rod.Configure(hookTransform, hookView, lineOrigin, line);
            return rod;
        }

        static Transform ResolveRodParent(GameObject xrOrigin)
        {
            if (xrOrigin != null)
            {
                foreach (var t in xrOrigin.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null)
                        continue;

                    string n = t.name;
                    if (RightControllerAim.UsingRight
                        ? n == "Right Controller" || n == "RightHand" || n == "Right Hand"
                        : n == "Left Controller" || n == "LeftHand" || n == "Left Hand")
                        return t;
                }
            }

            var standIn = new GameObject("DesktopRodAnchor");
            standIn.transform.position = new Vector3(0.25f, 1.2f, 0.6f);
            return standIn.transform;
        }

        static Transform CreateLineOrigin(Transform parent)
        {
            var origin = new GameObject("LineOrigin");
            origin.transform.SetParent(parent, false);
            origin.transform.localPosition = LineOriginLocal;
            return origin.transform;
        }

        static LineRenderer CreateLine(Transform parent)
        {
            var lineObject = new GameObject("Line");
            lineObject.transform.SetParent(parent, false);
            var line = lineObject.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.loop = false;
            line.widthMultiplier = 0.008f;
            line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            var cord = new Color(0.55f, 0.95f, 1f, 1f);
            line.startColor = cord;
            line.endColor = cord;
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var material = new Material(shader);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", cord);
                material.color = cord;
                line.material = material;
            }

            return line;
        }

        Transform CreateHook(Transform parent)
        {
            var hook = new GameObject("Hook");
            hook.transform.SetParent(parent, false);
            hook.transform.localPosition = HookLocal;
            DuckBoothParts.Spawn(hook.transform, "Hook", "Visual", Vector3.zero, _paint);

            var tip = new GameObject("Tip");
            tip.transform.SetParent(hook.transform, false);
            tip.transform.localPosition = HookBend[HookBend.Length - 1];

            var sphere = hook.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = HookBend[2];
            sphere.radius = 0.045f;
            AttractionPhysicsLayers.MarkTrigger(hook);

            var body = hook.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            return hook.transform;
        }

        static FishingHookView CreateHookLogic(Transform hookTransform)
        {
            return hookTransform.gameObject.AddComponent<FishingHookView>();
        }
    }
}
