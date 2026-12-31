using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View.Attractions.DuckFishing.Factories
{
    /// <summary>
    /// The duck booth. Meshes come from <c>Blender/DuckFishing/build_booth.py</c>: the cabinet with its tank, counter,
    /// scoreboard frame and tray is static; the water and its swirl are pieces of their own. The ducks are hung on the
    /// water by <see cref="DuckTargetFactory"/>. Colliders are simple boxes built here; every number mirrors
    /// <see cref="DuckFishingMachineLayout"/>.
    /// </summary>
    public sealed class DuckFishingMachineFactory
    {
        readonly DuckBoothPaint _paint = new DuckBoothPaint();

        /// <summary>Builds the booth. The returned view's transform is the booth root, a topmost object.</summary>
        public DuckFishingMachineView Create()
        {
            var root = new GameObject("DuckFishingMachine");
            root.transform.position = DuckFishingMachineLayout.MachinePosition;
            BlenderLighting.AddStageLamps(root.transform, BlenderLighting.DuckBooth);

            DuckBoothParts.Spawn(root.transform, "Booth", "Booth", Vector3.zero, _paint);
            BuildColliders(root.transform);

            var pond = new GameObject("Pond").transform;
            pond.SetParent(root.transform, false);
            pond.localPosition = DuckFishingMachineLayout.PondLocal;
            DuckBoothParts.Spawn(pond, "Water", "Water", Vector3.zero, _paint);
            Transform swirl = DuckBoothParts.Spawn(pond, "Swirl", "Swirl", DuckFishingMachineLayout.SwirlLocal, _paint);
            if (swirl != null)
                swirl.gameObject.AddComponent<DuckSwirlView>();

            AddTankLight(root.transform);
            root.AddComponent<DuckBoothNeonView>().Configure(_paint);

            var view = root.AddComponent<DuckFishingMachineView>();
            view.Configure(pond);
            return view;
        }

        /// <summary>A cyan glow over the water, so the ducks and the counter pick up the colour of the tank.</summary>
        static void AddTankLight(Transform root)
        {
            var go = new GameObject("TankLight");
            go.transform.SetParent(root, false);
            go.transform.localPosition = DuckFishingMachineLayout.PondLocal + new Vector3(0f, 0.85f, 0f);
            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(0.35f, 0.82f, 1f, 1f);
            glow.range = 3.2f;
            glow.intensity = 1.6f;
            glow.shadows = LightShadows.None;
        }

        static void BuildColliders(Transform root)
        {
            var holder = new GameObject("Colliders").transform;
            holder.SetParent(root, false);

            Box(holder, "Plinth", new Vector3(0f, 0.06f, 0.46f), new Vector3(3.34f, 0.12f, 2.64f));
            Box(holder, "Lower", new Vector3(0f, 0.43f, 0.46f), new Vector3(3.10f, 0.62f, 2.37f));
            Box(holder, "Counter", new Vector3(0f, 0.92f, -0.95f), new Vector3(3.60f, 0.12f, 0.70f));
            Box(holder, "Apron", new Vector3(0f, 0.49f, -0.96f), new Vector3(3.44f, 0.74f, 0.52f));
            Box(holder, "PillarLeft", new Vector3(-1.375f, 1.64f, 0.465f), new Vector3(0.35f, 1.82f, 2.37f));
            Box(holder, "PillarRight", new Vector3(1.375f, 1.64f, 0.465f), new Vector3(0.35f, 1.82f, 2.37f));
            Box(holder, "Back", new Vector3(0f, 1.46f, 1.615f), new Vector3(2.40f, 1.47f, 0.14f));
            Box(holder, "Header", new Vector3(0f, 2.375f, 0.465f), new Vector3(3.10f, 0.35f, 2.37f));
            Box(holder, "Board", new Vector3(0f, 2.88f, -0.80f), new Vector3(1.94f, 0.80f, 0.16f));
            Box(holder, "Sign", new Vector3(0f, 3.51f, -0.51f), new Vector3(1.96f, 0.38f, 0.22f));
            Box(holder, "Tray", new Vector3(2.45f, 0.49f, -0.67f), new Vector3(1.30f, 0.98f, 1.26f));
        }

        static void Box(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = centre;
            node.gameObject.AddComponent<BoxCollider>().size = size;
            AttractionPhysicsLayers.MarkSolid(node.gameObject);
        }
    }
}
