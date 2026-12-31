using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Factories
{
    /// <summary>
    /// The dart machine. Meshes come from <c>Blender/BalloonThrow/build_machine.py</c>: the cabinet and its LED trim
    /// are static and the START cap is a piece of its own. The targets and mines are hung on the grid by their own
    /// factories. Colliders are simple boxes built here; every number mirrors <see cref="BalloonThrowMachineLayout"/>.
    /// </summary>
    public sealed class BalloonThrowMachineFactory
    {
        readonly MachinePaint _paint = new MachinePaint();

        /// <summary>Builds the machine. The returned view's transform is the machine root, a topmost object.</summary>
        public BalloonThrowMachineView Create()
        {
            _paint.Reset();

            var root = new GameObject("BalloonThrowMachine");
            root.transform.position = BalloonThrowMachineLayout.MachinePosition;
            BlenderLighting.AddStageLamps(root.transform, BlenderLighting.Balloon);

            BalloonThrowMachineParts.Spawn(root.transform, "Machine", "Machine", Vector3.zero, _paint);
            BalloonThrowMachineParts.Spawn(root.transform, "Leds", "Leds", Vector3.zero, _paint);
            BuildColliders(root.transform);

            Transform cap = BalloonThrowMachineParts.Spawn(
                root.transform, "StartButton", "StartButton", BalloonThrowMachineLayout.StartButtonLocal, _paint);
            StartButtonView button = BuildStartButton(cap);

            var view = root.AddComponent<BalloonThrowMachineView>();
            view.Configure(cap != null ? _paint.Start : null, _paint.Trim, _paint.LampA, _paint.LampB);
            view.Attach(button);
            return view;
        }

        /// <summary>
        /// The darts lying in the console rack, one per groove. The root is a world-space object of its own,
        /// so the machine can be rebuilt without touching the darts.
        /// </summary>
        public static DartRackView CreateDartRack(ThrownPropView template, Transform machine)
        {
            int count = BalloonThrowMachineLayout.DartCount;
            var left = new Transform[count];
            var right = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                left[i] = BuildLeaf(machine, i, -1);
                right[i] = BuildLeaf(machine, i, 1);
            }

            var root = new GameObject("DartRack");
            var rack = root.AddComponent<DartRackView>();
            rack.Configure(template, machine, BalloonThrowMachineLayout.DartSlotsLocal(), left, right);
            return rack;
        }

        /// <summary>One hatch leaf on its hinge, shut. The mesh extends toward +X; the right-hand leaf is turned around.</summary>
        static Transform BuildLeaf(Transform machine, int slot, int side)
        {
            var hinge = new GameObject("Hatch" + slot + (side < 0 ? "L" : "R")).transform;
            hinge.SetParent(machine, false);
            hinge.localPosition = BalloonThrowMachineLayout.HatchHinge(slot, side);

            Transform leaf = BalloonThrowMachineParts.Spawn(hinge, "HatchLeaf", "Leaf", Vector3.zero);
            if (leaf != null && side > 0)
                leaf.localRotation = Quaternion.Euler(0f, 180f, 0f);

            return hinge;
        }

        /// <summary>START cap: a trigger a little above the cap that a hand poke, the desktop key or a click can hit.</summary>
        static StartButtonView BuildStartButton(Transform cap)
        {
            if (cap == null)
                return null;

            var trigger = cap.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.045f, 0f);
            trigger.size = new Vector3(0.17f, 0.10f, 0.17f);
            AttractionPhysicsLayers.MarkTrigger(cap.gameObject);
            return cap.gameObject.AddComponent<StartButtonView>();
        }

        // ---- colliders

        static void BuildColliders(Transform root)
        {
            var holder = new GameObject("Colliders").transform;
            holder.SetParent(root, false);

            // Cabinet: plinth, lower body, pillars, the back plate behind the targets, the arch crown and the marquee.
            Box(holder, "CabinetBase", new Vector3(0f, 0.06f, 0.315f), new Vector3(2.60f, 0.12f, 1.47f));
            Box(holder, "CabinetLower", new Vector3(0f, 0.37f, 0.325f), new Vector3(2.36f, 0.50f, 1.25f));
            Box(holder, "PillarLeft", new Vector3(-1.04f, 1.52f, 0.325f), new Vector3(0.28f, 1.80f, 1.25f));
            Box(holder, "PillarRight", new Vector3(1.04f, 1.52f, 0.325f), new Vector3(0.28f, 1.80f, 1.25f));
            Box(holder, "BackPlate", new Vector3(0f, 1.97f, 0.525f), new Vector3(1.80f, 2.70f, 0.85f));
            Box(holder, "Crown", new Vector3(0f, 3.46f, 0.325f), new Vector3(2.00f, 0.28f, 1.25f));
            Box(holder, "Marquee", new Vector3(0f, 3.88f, 0.095f), new Vector3(1.60f, 0.72f, 0.71f));

            // Console, lane floor and rails.
            Box(holder, "Console", new Vector3(0f, 0.475f, -2.575f), new Vector3(2.36f, 0.95f, 0.65f));
            Box(holder, "LaneFloor", new Vector3(0f, 0.025f, -1.335f), new Vector3(2.20f, 0.05f, 1.83f));
            Box(holder, "RailLeft", new Vector3(-1.14f, 0.235f, -1.285f), new Vector3(0.08f, 0.37f, 1.73f));
            Box(holder, "RailRight", new Vector3(1.14f, 0.235f, -1.285f), new Vector3(0.08f, 0.37f, 1.73f));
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
