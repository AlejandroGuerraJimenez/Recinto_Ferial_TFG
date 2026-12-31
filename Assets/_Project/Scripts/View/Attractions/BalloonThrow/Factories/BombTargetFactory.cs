using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Factories
{
    /// <summary>
    /// Factory: hangs the three spiked mines on the machine's grid. The red lens faces the player.
    /// </summary>
    public sealed class BombTargetFactory
    {
        static readonly Color FallbackColor = new Color(0.02f, 0.02f, 0.025f, 1f);

        public BombTargetView[] CreateAll()
        {
            var parent = new GameObject("Bombs");
            Vector3[] slots = BalloonThrowMachineLayout.BombSlots();
            var bombs = new BombTargetView[slots.Length];
            for (int i = 0; i < slots.Length; i++)
                bombs[i] = CreateAt(parent.transform, slots[i], i);

            return bombs;
        }

        static BombTargetView CreateAt(Transform parent, Vector3 position, int index)
        {
            var root = new GameObject($"Bomb_{index + 1}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var shell = root.AddComponent<SphereCollider>();
            shell.radius = BalloonThrowMachineLayout.MineRadius;
            AttractionPhysicsLayers.MarkTrigger(root);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            if (BalloonThrowMachineParts.Spawn(root.transform, "Mine", "Model", Vector3.zero) == null)
                AddFallbackSphere(root.transform);

            return root.AddComponent<BombTargetView>();
        }

        // Only when the Blender mesh is missing (it already logged an error).
        static void AddFallbackSphere(Transform root)
        {
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            fallback.name = "Model";
            fallback.transform.SetParent(root, false);
            fallback.transform.localScale = Vector3.one * (BalloonThrowMachineLayout.MineRadius * 1.8f);
            PrimitiveMaterialApplier.Apply(fallback, FallbackColor);
            var collider = fallback.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
        }
    }
}
