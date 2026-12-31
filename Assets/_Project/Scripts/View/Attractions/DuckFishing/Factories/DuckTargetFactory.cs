using Fairground.View.Attractions;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing.Factories
{
    /// <summary>
    /// Factory: builds the robot ducks that circle in the tank. The duck and its ring are Blender meshes
    /// (<c>Resources/Models/DuckFishing</c>), tinted per duck; the ring carries the trigger the hook catches.
    /// </summary>
    public sealed class DuckTargetFactory
    {
        static readonly Color[] Palette =
        {
            new Color(0.98f, 0.82f, 0.12f, 1f),
            new Color(0.9f, 0.2f, 0.16f, 1f),
            new Color(0.18f, 0.42f, 0.84f, 1f),
        };

        /// <summary>The ring sits on the duck's back; its hole is the catch sphere.</summary>
        static readonly Vector3 RingLocal = new Vector3(0f, 0.2f, -0.04f);

        const float RingRadius = 0.065f;

        readonly DuckBoothPaint _paint = new DuckBoothPaint();

        public DuckTargetView[] CreateRing(Transform pond, int count)
        {
            Transform parent = CreateParent(pond);
            int safeCount = Mathf.Max(1, count);
            var ducks = new DuckTargetView[safeCount];

            for (int i = 0; i < safeCount; i++)
                ducks[i] = CreateAt(parent, i, safeCount);

            return ducks;
        }

        static Transform CreateParent(Transform pond)
        {
            var parent = new GameObject("Ducks");
            parent.transform.SetParent(pond, false);
            parent.transform.localPosition = new Vector3(0f, DuckFishingMachineLayout.DuckFloatY, 0f);
            return parent.transform;
        }

        DuckTargetView CreateAt(Transform parent, int index, int count)
        {
            GameObject duck = CreateBody(parent, index);
            Transform ring = CreateRing(duck.transform, Palette[index % Palette.Length]);
            var view = duck.AddComponent<DuckTargetView>();
            view.AssignRing(ring);
            view.Configure(index, count, DuckFishingMachineLayout.PathRadius, DuckFishingMachineLayout.PathSpeed);
            return view;
        }

        GameObject CreateBody(Transform parent, int index)
        {
            var root = new GameObject($"Duck_{index + 1}");
            root.transform.SetParent(parent, false);
            DuckBoothParts.Spawn(root.transform, "Duck", "Body", Vector3.zero, _paint, Palette[index % Palette.Length]);
            return root;
        }

        Transform CreateRing(Transform duck, Color body)
        {
            var ring = new GameObject("Ring");
            ring.transform.SetParent(duck, false);
            ring.transform.localPosition = RingLocal;
            DuckBoothParts.Spawn(ring.transform, "DuckRing", "Visual", Vector3.zero, _paint, body);

            var hole = ring.AddComponent<SphereCollider>();
            hole.isTrigger = true;
            hole.radius = RingRadius * 0.75f;
            AttractionPhysicsLayers.MarkTrigger(ring.gameObject);
            return ring.transform;
        }
    }
}
