using System.Collections.Generic;
using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop.Factories
{
    /// <summary>
    /// Arcade basketball machine. Meshes come from <c>Blender/Basketball/build_machine.py</c>:
    /// the cabinet and its LED trim are static, while the rim, net, START cap, ball stop and the mesh gate
    /// are separate pieces so they can be animated or scripted. The gate holds the balls back until START;
    /// the balls themselves are live bodies managed by <see cref="BallMagazineView"/>.
    /// Colliders are simple boxes built here.
    /// Any layout number below mirrors the Blender script (see <see cref="BasketballHoopLayout"/>).
    /// </summary>
    public sealed class BasketballMachineFactory
    {
        const string Folder = "Models/BasketballMachine/";

        // Share of a thrown ball's speed kept after it hits each surface (see BallReboundDamper).
        const float BackboardKeep = 0.5f;
        const float BackWallKeep = 0.5f;
        const float RimKeep = 0.8f;

        static readonly Color Body = new Color(0.05f, 0.08f, 0.18f, 1f);
        static readonly Color Gunmetal = new Color(0.17f, 0.19f, 0.23f, 1f);
        static readonly Color Plinth = new Color(0.03f, 0.045f, 0.09f, 1f);
        static readonly Color Glass = new Color(0.03f, 0.12f, 0.20f, 1f);
        static readonly Color Display = new Color(0.02f, 0.04f, 0.08f, 1f);
        static readonly Color Cyan = new Color(0.35f, 0.86f, 1f, 1f);
        static readonly Color Orange = new Color(1f, 0.27f, 0.02f, 1f);
        static readonly Color Hardware = new Color(0.10f, 0.10f, 0.12f, 1f);
        static readonly Color Warning = new Color(0.93f, 0.74f, 0.12f, 1f);
        static readonly Color StartCap = new Color(1f, 0.16f, 0.05f, 1f);
        static readonly Color Steel = new Color(0.46f, 0.48f, 0.54f, 1f);
        static readonly Color Cord = new Color(0.95f, 0.95f, 0.92f, 1f);
        static readonly Color RimMetal = new Color(1f, 0.36f, 0.04f, 1f);

        readonly List<Material> _trim = new List<Material>();
        BasketNetView _net;
        Material _startMaterial;

        /// <summary>The live controls of the last machine built by <see cref="Create"/>: START cap, gate, LEDs.</summary>
        public BasketballMachineView Machine { get; private set; }

        /// <summary>Builds the machine and returns the rim trigger. The machine root is the topmost parent.</summary>
        public BasketDetectorView Create()
        {
            _trim.Clear();
            _startMaterial = null;
            _net = null;

            var root = new GameObject("BasketballMachine");
            root.transform.position = BasketballHoopLayout.MachinePosition;
            BlenderLighting.AddStageLamps(root.transform, BlenderLighting.Arcade);

            Spawn(root.transform, "Machine", "Machine", Vector3.zero);
            Spawn(root.transform, "Leds", "Leds", Vector3.zero);
            BuildColliders(root.transform);

            Transform rim = BuildRim(root.transform, withCollider: true);
            Transform startButton = Spawn(root.transform, "StartButton", "StartButton", BasketballHoopLayout.StartButtonLocal);
            Spawn(root.transform, "BallStop", "BallStop", BasketballHoopLayout.BallStopLocal);
            StartButtonView button = BuildStartButton(startButton);
            BallGateView gate = BuildGate(root.transform);

            BasketDetectorView detector = BuildDetector(rim);
            if (_net != null)
                _net.Attach(detector);

            var view = root.AddComponent<BasketballMachineView>();
            view.Configure(detector, startButton != null ? _startMaterial : null, _trim);
            view.Attach(button, gate);
            Machine = view;
            return detector;
        }

        /// <summary>
        /// The machine's balls: a stock of four live, grabbable balls parked behind the gate. They are not brought back during the round.
        /// The root is a world-space object of its own, so the machine can be rebuilt without touching it.
        /// </summary>
        public BallMagazineView CreateMagazine(ThrownPropView template, BallGateView gate, Transform machine)
        {
            var root = new GameObject("BallMagazine");
            var magazine = root.AddComponent<BallMagazineView>();
            magazine.Configure(template, machine, gate);
            return magazine;
        }

        /// <summary>Paints a ball made from <c>RampBall.fbx</c> exactly like the ones on the ramp: steel shell, dark seams.</summary>
        public static void PaintBall(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                var painted = new Material[slots.Length];
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string name = slots[slot] != null ? slots[slot].name.ToLowerInvariant() : string.Empty;
                    painted[slot] = name.Contains("ball") ? Make(Steel, 0.65f, 0.9f) : Make(Hardware, 0.3f, 0.85f);
                }

                renderers[i].sharedMaterials = painted;
            }
        }

        /// <summary>
        /// Same meshes and paint, without colliders, trigger or scripts. For miniatures (the fairground parcel pad).
        /// Machine space is kept: base on y = 0, front toward -Z.
        /// </summary>
        public Transform CreateVisualOnly(Transform parent)
        {
            _trim.Clear();
            _startMaterial = null;

            var root = new GameObject("BasketballMachine");
            root.transform.SetParent(parent, false);
            Spawn(root.transform, "Machine", "Machine", Vector3.zero);
            Spawn(root.transform, "Leds", "Leds", Vector3.zero);
            BuildRim(root.transform, withCollider: false);
            Spawn(root.transform, "StartButton", "StartButton", BasketballHoopLayout.StartButtonLocal);
            Spawn(root.transform, "BallStop", "BallStop", BasketballHoopLayout.BallStopLocal);
            Spawn(root.transform, "Gate", "Gate", BasketballHoopLayout.GateLocal);
            BuildRampBalls(root.transform);
            return root.transform;
        }

        // ---- visual parts

        Transform BuildRim(Transform root, bool withCollider)
        {
            Transform rim = Spawn(root, "Rim", "Rim", BasketballHoopLayout.RimLocal);
            if (rim == null)
            {
                rim = new GameObject("Rim").transform;
                rim.SetParent(root, false);
                rim.localPosition = BasketballHoopLayout.RimLocal;
            }
            else if (withCollider)
            {
                BuildRimColliders(rim);
            }

            Transform net = Spawn(rim, "Net", "Net", Vector3.zero);
            if (net != null && withCollider)
                _net = net.gameObject.AddComponent<BasketNetView>();

            return rim;
        }

        /// <summary>
        /// Solid ring of capsules. The imported rim mesh is not readable, so a MeshCollider
        /// would leave the Quest with a visual hoop the ball can fly through.
        /// </summary>
        static void BuildRimColliders(Transform rim)
        {
            var holder = new GameObject("RimColliders").transform;
            holder.SetParent(rim, false);

            const int segments = 20;
            float step = Mathf.PI * 2f / segments;
            float chord = 2f * BasketballHoopLayout.RimMajorRadius * Mathf.Sin(step * 0.5f);
            float height = Mathf.Max(BasketballHoopLayout.RimTubeRadius * 2f, chord + BasketballHoopLayout.RimTubeRadius);

            for (int i = 0; i < segments; i++)
            {
                float angle = (i + 0.5f) * step;
                var node = new GameObject("RimSegment" + i).transform;
                node.SetParent(holder, false);
                node.localPosition = new Vector3(
                    Mathf.Cos(angle) * BasketballHoopLayout.RimMajorRadius,
                    0f,
                    Mathf.Sin(angle) * BasketballHoopLayout.RimMajorRadius);
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                node.localRotation = Quaternion.FromToRotation(Vector3.up, tangent);

                var capsule = node.gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.radius = BasketballHoopLayout.RimTubeRadius;
                capsule.height = height;
                AttractionPhysicsLayers.MarkSolid(node.gameObject);
                node.gameObject.AddComponent<BallReboundDamper>().Configure(RimKeep);
            }

            // Bracket that joins the ring to the backboard, local to the rim pivot.
            Transform brace = Box(
                holder,
                "RimBrace",
                new Vector3(0f, 0f, BasketballHoopLayout.RimMajorRadius + 0.02f),
                new Vector3(0.20f, 0.034f, 0.08f));
            AttractionPhysicsLayers.MarkSolid(brace.gameObject);
            brace.gameObject.AddComponent<BallReboundDamper>().Configure(RimKeep);
        }

        // Miniature only: the playable machine gets live balls from CreateMagazine.
        void BuildRampBalls(Transform root)
        {
            Vector3[] spots = BasketballHoopLayout.RampBallLocals();
            for (int i = 0; i < spots.Length; i++)
                Spawn(root, "RampBall", "RampBall" + i, spots[i]);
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

        /// <summary>Mesh gate across the ramp. Closed until the round starts.</summary>
        BallGateView BuildGate(Transform root)
        {
            Transform gate = Spawn(root, "Gate", "Gate", BasketballHoopLayout.GateLocal);
            if (gate == null)
                return null;

            var panel = gate.gameObject.AddComponent<BoxCollider>();
            panel.center = BasketballHoopLayout.GateColliderCenter;
            panel.size = BasketballHoopLayout.GateColliderSize;
            AttractionPhysicsLayers.MarkSolid(gate.gameObject);
            var view = gate.gameObject.AddComponent<BallGateView>();
            view.Configure(BasketballHoopLayout.GateOpenDegrees);
            return view;
        }

        Transform Spawn(Transform parent, string resource, string name, Vector3 position)
        {
            GameObject source = Resources.Load<GameObject>(Folder + resource);
            if (source == null)
            {
                Debug.LogError(BasketballHoopBoothLayout.LogTag + " Machine mesh missing: " + Folder + resource);
                return null;
            }

            GameObject visual = Object.Instantiate(source, parent, false);
            visual.name = name;
            visual.transform.localPosition = position;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Collider[] colliders = visual.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                Object.Destroy(colliders[i]);

            Paint(visual, resource);
            return visual.transform;
        }

        void Paint(GameObject visual, string resource)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                var painted = new Material[slots.Length];
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string name = slots[slot] != null ? slots[slot].name.ToLowerInvariant() : string.Empty;
                    painted[slot] = Finish(name, resource);
                }

                renderers[i].sharedMaterials = painted;
            }
        }

        Material Finish(string name, string resource)
        {
            // Roughness, metallic and emission as in make_material(...) of Blender/Basketball/build_machine.py.
            if (name.Contains("plinth"))
                return Make(Plinth, 0.45f, 0.3f);
            if (name.Contains("gunmetal"))
                return Make(Gunmetal, 0.30f, 0.85f);
            if (name.Contains("hardware"))
                return Make(Hardware, 0.32f, 0.85f);
            if (name.Contains("display"))
                return Make(Display, 0.20f, 0f, 0.3f);
            if (name.Contains("screen"))
                return Make(Glass, 0.22f, 0f, 0.9f);
            if (name.Contains("cyan"))
                return Trim(Make(Cyan, 0.18f, 0f, 1.6f));
            if (name.Contains("orange"))
                return Trim(Make(Orange, 0.18f, 0f, 1.6f));
            if (name.Contains("warn"))
                return Make(Warning, 0.4f, 0f, 0.5f);
            if (name.Contains("button"))
            {
                Material cap = Make(StartCap, 0.25f, 0f, 1.2f);
                if (resource == "StartButton")
                    _startMaterial = cap;
                return cap;
            }

            if (name.Contains("mesh"))
                return Make(Steel, 0.30f, 0.9f);
            if (name.Contains("ball"))
                return Make(Steel, 0.18f, 0.9f);
            if (name.Contains("net"))
                return Make(Cord, 0.5f);
            if (name.Contains("rim"))
                return Make(RimMetal, 0.30f, 0.4f, 0.4f);

            BlenderLook.WarnIfUnmapped(nameof(BasketballMachineFactory), name);
            return Make(Body, 0.38f, 0.45f);
        }

        Material Trim(Material material)
        {
            if (material != null)
                _trim.Add(material);
            return material;
        }

        static Material Make(Color color, float roughness, float metallic = 0f, float emission = 0f)
        {
            return BlenderLook.Create(color, roughness, metallic, emission);
        }

        // ---- colliders

        static void BuildColliders(Transform root)
        {
            var holder = new GameObject("Colliders").transform;
            holder.SetParent(root, false);

            // Front of the cabinet is the console at z -3.08, the plinth sticks out 0.1 m further.
            Box(holder, "Plinth", new Vector3(0f, 0.07f, -1.24f), new Vector3(1.72f, 0.14f, 3.88f));
            Box(holder, "LowerBody", new Vector3(0f, 0.51f, -1.22f), new Vector3(1.52f, 0.74f, 3.72f));
            Soften(Box(holder, "BackWall", new Vector3(0f, 1.62f, 0.54f), new Vector3(1.2f, 1.56f, 0.2f)), BackWallKeep);
            Soften(Box(holder, "Hood", new Vector3(0f, 2.70f, 0.13f), new Vector3(1.52f, 0.60f, 1.02f)), BackWallKeep);
            Soften(Box(holder, "Backboard", BasketballHoopLayout.BackboardLocalCenter, BasketballHoopLayout.BackboardLocalSize), BackboardKeep);

            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "Left" : "Right";
                Soften(Box(holder, "Cheek" + tag, new Vector3(side * 0.68f, 1.64f, 0.17f), new Vector3(0.16f, 1.52f, 0.94f)), BackWallKeep);
                CheekSlope(holder, "CheekSlope" + tag, side * 0.68f, new Vector2(-0.78f, 1.14f), new Vector2(-0.30f, 1.80f));
                float mouth = BasketballHoopLayout.RampZ0;
                CheekSlope(holder, "CheekRunout" + tag, side * 0.68f, new Vector2(mouth + 0.10f, 1.07f), new Vector2(-0.78f, 1.14f));
                CheekSlope(holder, "CheekFront" + tag, side * 0.68f, new Vector2(-3.05f, 0.88f), new Vector2(mouth + 0.10f, 1.07f));
                SlopedBox(holder, "Rail" + tag, side * 0.38f, 0.08f, 0.16f, 0.16f);
            }

            SlopedBox(holder, "Ramp", 0f, 1.2f, 0.10f, 0f);
            Box(holder, "BallStopBar", BasketballHoopLayout.BallStopLocal + new Vector3(0f, 0.01f, 0f), new Vector3(0.68f, 0.10f, 0.07f));
        }

        /// <summary>Slab under one cheek front edge. Points are (z, y); the slab sits below the line.</summary>
        static void CheekSlope(Transform parent, string name, float x, Vector2 low, Vector2 high)
        {
            Vector2 tangent = high - low;
            float length = tangent.magnitude;
            float pitch = Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(-pitch, 0f, 0f);
            Vector2 middle = (low + high) * 0.5f;
            Vector3 normal = rotation * Vector3.up;
            const float thickness = 0.2f;
            Vector3 centre = new Vector3(x, middle.y, middle.x) - normal * (thickness * 0.5f);
            Box(parent, name, centre, new Vector3(0.16f, thickness, length), rotation);
        }

        /// <summary>Box lying on the ramp surface. lift = 0 puts the top face on the surface; lift = thickness puts the bottom face on it.</summary>
        static void SlopedBox(Transform parent, string name, float x, float width, float thickness, float lift)
        {
            float slope = BasketballHoopLayout.RampSlope;
            float pitch = Mathf.Atan(slope) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(-pitch, 0f, 0f);
            float z0 = BasketballHoopLayout.RampZ0;
            float z1 = BasketballHoopLayout.RampZ1;
            float zMid = (z0 + z1) * 0.5f;
            float length = (z1 - z0) / Mathf.Cos(pitch * Mathf.Deg2Rad);
            Vector3 surface = new Vector3(x, BasketballHoopLayout.RampHeight(zMid), zMid);
            Vector3 centre = surface + (rotation * Vector3.up) * (lift - thickness * 0.5f);
            Box(parent, name, centre, new Vector3(width, thickness, length), rotation);
        }

        static Transform Box(Transform parent, string name, Vector3 centre, Vector3 size)
        {
            return Box(parent, name, centre, size, Quaternion.identity);
        }

        static Transform Box(Transform parent, string name, Vector3 centre, Vector3 size, Quaternion rotation)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = centre;
            node.localRotation = rotation;
            node.gameObject.AddComponent<BoxCollider>().size = size;
            AttractionPhysicsLayers.MarkSolid(node.gameObject);
            return node;
        }

        /// <summary>Makes a thrown ball keep only part of its speed when it hits this surface, so rebounds stay in the machine.</summary>
        static void Soften(Transform surface, float keepSpeed)
        {
            surface.gameObject.AddComponent<BallReboundDamper>().Configure(keepSpeed);
        }

        /// <summary>
        /// Rim trigger for the net reaction. Passage scoring samples the magazine balls in hoop space
        /// and does not depend on this volume.
        /// </summary>
        static BasketDetectorView BuildDetector(Transform rim)
        {
            var trigger = new GameObject("BasketTrigger");
            trigger.transform.SetParent(rim, false);
            var box = trigger.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, -0.05f, 0f);
            box.size = new Vector3(0.34f, 0.30f, 0.34f);
            AttractionPhysicsLayers.MarkTrigger(trigger);
            var body = trigger.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            return trigger.AddComponent<BasketDetectorView>();
        }
    }
}
