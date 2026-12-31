using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Factories
{
    /// <summary>
    /// Factory: hangs the six LED-ring targets on the machine's grid. Gameplay still pops the whole target.
    /// </summary>
    public sealed class BalloonTargetFactory
    {
        static readonly Color FallbackColor = new Color(0.35f, 0.86f, 1f, 1f);

        public BalloonTargetView[] CreateRow(int count)
        {
            Transform parent = CreateParent();
            int safeCount = Mathf.Max(1, count);
            var balloons = new BalloonTargetView[safeCount];

            for (int i = 0; i < safeCount; i++)
                balloons[i] = CreateAt(parent, i);

            return balloons;
        }

        static Transform CreateParent()
        {
            var parent = new GameObject("Balloons");
            parent.transform.position = Vector3.zero;
            return parent.transform;
        }

        static BalloonTargetView CreateAt(Transform parent, int index)
        {
            var root = new GameObject($"Balloon_{index + 1}");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = BalloonThrowMachineLayout.TargetSlot(index);

            var body = root.AddComponent<SphereCollider>();
            body.radius = BalloonThrowMachineLayout.TargetRadius;
            AttractionPhysicsLayers.MarkTrigger(root);
            ConfigureBody(root.AddComponent<Rigidbody>());
            if (BalloonThrowMachineParts.Spawn(root.transform, "Target", "Model", Vector3.zero) == null)
                AddFallbackDisc(root.transform);

            return root.AddComponent<BalloonTargetView>();
        }

        // Only when the Blender mesh is missing (it already logged an error): a flat disc so the grid is not empty.
        static void AddFallbackDisc(Transform root)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "Model";
            disc.transform.SetParent(root, false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            float diameter = BalloonThrowMachineLayout.TargetRadius * 2f;
            disc.transform.localScale = new Vector3(diameter, 0.02f, diameter);
            PrimitiveMaterialApplier.Apply(disc, FallbackColor);
            var collider = disc.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }

        static void ConfigureBody(Rigidbody body)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
    }
}
