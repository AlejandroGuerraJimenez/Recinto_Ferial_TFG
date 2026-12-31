using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall.Factories
{
    /// <summary>
    /// Punch machine. The cabinet mesh carries the body. The match lines sit on the screen; the pad and start cap stay here.
    /// Colors match <c>HudSignPanel</c>: navy body, blue-violet glass, cyan frame.
    /// </summary>
    public sealed class PunchPadFactory
    {
        const string BagResource = "Models/Speedbag/Speedbag";
        const string PadResource = "Models/PunchingBall/Pad";
        const string MachineResource = "Models/PunchingBall/Machine";
        const string ArmUpperResource = "Models/PunchingBall/ArmUpper";
        const string ArmForeResource = "Models/PunchingBall/ArmFore";
        const string ArmHeadResource = "Models/PunchingBall/ArmHead";
        const float BagWidth = 0.32f;
        const float PadWidth = 0.44f;

        // Top of the impact pad. Keep this in sync with build_machine.py HANG.
        static readonly Vector3 HangPoint = new Vector3(0.08f, 1.74f, -1.10f);

        // Machine colours: same (linear) numbers as Blender/PunchingBall/build_machine.py, encoded by BlenderLook.
        static readonly Color Body = new Color(0.05f, 0.08f, 0.18f, 1f);
        static readonly Color Plinth = new Color(0.03f, 0.045f, 0.09f, 1f);
        static readonly Color ScreenFill = new Color(0.10f, 0.07f, 0.32f, 1f);
        static readonly Color Frame = new Color(0.35f, 0.86f, 1f, 1f);
        static readonly Color Hardware = new Color(0.10f, 0.10f, 0.12f, 1f);

        // Chosen in Unity (no Blender material behind it), so it is used as is.
        static readonly Color Leather = new Color(0.72f, 0.08f, 0.06f, 1f);

        public PunchPadView Create()
        {
            var root = new GameObject("PunchMachine");
            root.transform.position = new Vector3(0f, 0f, 2.65f);
            BlenderLighting.AddStageLamps(root.transform, BlenderLighting.Arcade);

            AttachMachine(root.transform);
            BuildColliders(root.transform);
            BuildStartButton(root.transform);
            PunchPadView pad = HangBag(root.transform, HangPoint);
            AttachArm(root, pad != null ? pad.transform : null);
            return pad;
        }

        static void AttachMachine(Transform root)
        {
            SpawnPart(root, MachineResource, "Machine", Vector3.zero);
        }

        /// <summary>Simple cabinet volumes. The hanging pad stays outside these boxes so a punch can still land.</summary>
        static void BuildColliders(Transform root)
        {
            var holder = new GameObject("Colliders").transform;
            holder.SetParent(root, false);
            AttractionCollider.SolidBox(holder, "Base", new Vector3(-0.04f, 0.11f, -0.08f), new Vector3(1.88f, 0.22f, 1.56f));
            AttractionCollider.SolidBox(holder, "Cabinet", new Vector3(-0.03f, 1.18f, 0.29f), new Vector3(1.10f, 2.00f, 0.66f));
            AttractionCollider.SolidBox(holder, "LeftCheek", new Vector3(-0.68f, 1.18f, 0.08f), new Vector3(0.32f, 2.00f, 0.64f));
            AttractionCollider.SolidBox(holder, "RightCheek", new Vector3(0.63f, 1.18f, 0.09f), new Vector3(0.34f, 2.00f, 0.62f));
            AttractionCollider.SolidBox(holder, "Header", new Vector3(-0.03f, 2.43f, 0.08f), new Vector3(1.74f, 0.62f, 1.16f));
            AttractionCollider.SolidBox(holder, "LeftPedestal", new Vector3(-0.38f, 0.52f, -0.47f), new Vector3(0.48f, 0.72f, 0.58f));
            AttractionCollider.SolidBox(holder, "RightPedestal", new Vector3(0.31f, 0.57f, -0.42f), new Vector3(0.50f, 0.82f, 0.56f));
        }

        /// <summary>Static cabinet and arm pieces share one paint pass. Returns null when the mesh is missing.</summary>
        static Transform SpawnPart(Transform root, string resource, string name, Vector3 position)
        {
            GameObject source = Resources.Load<GameObject>(resource);
            if (source == null)
            {
                Debug.LogError(PunchingBallBoothLayout.LogTag + " Punch machine mesh missing: " + resource);
                return null;
            }

            GameObject visual = Object.Instantiate(source, root, false);
            visual.name = name;
            visual.transform.localPosition = position;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            Collider[] colliders = visual.GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
                Object.Destroy(colliders[i]);

            PaintMachine(visual);
            return visual.transform;
        }

        /// <summary>
        /// Arm pieces authored with their pivot at the joint, in the lowered pose (pad at <see cref="HangPoint"/>).
        /// <see cref="PunchArmView"/> keeps the pad raised while idle and lowers it on START.
        /// </summary>
        static void AttachArm(GameObject root, Transform pad)
        {
            Transform upper = SpawnPart(root.transform, ArmUpperResource, "ArmUpper", PunchArmView.Shoulder);
            Transform fore = SpawnPart(root.transform, ArmForeResource, "ArmFore", PunchArmView.ElbowRest);
            Transform head = SpawnPart(root.transform, ArmHeadResource, "ArmHead", HangPoint);
            if (upper == null || fore == null)
                return;

            root.AddComponent<PunchArmView>().Configure(upper, fore, head, pad);
        }

        static void PaintMachine(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                var painted = new Material[slots.Length];
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string materialName = slots[slot] != null ? slots[slot].name : string.Empty;
                    string name = materialName.ToLowerInvariant();
                    if (name.Contains("screen"))
                        painted[slot] = Finish(ScreenFill, 0.22f, 0f, 0.9f);
                    else if (name.Contains("frame"))
                        painted[slot] = Finish(Frame, 0.18f, 0f, 1.4f);
                    else if (name.Contains("plinth"))
                        painted[slot] = Finish(Plinth, 0.45f, 0.3f);
                    else if (name.Contains("hardware"))
                        painted[slot] = Finish(Hardware, 0.32f, 0.85f);
                    else if (name.Contains("warn"))
                        painted[slot] = Finish(new Color(0.93f, 0.74f, 0.12f, 1f), 0.4f, 0f, 0.6f);
                    else
                        painted[slot] = Finish(Body, 0.38f, 0.45f);
                }

                renderers[i].sharedMaterials = painted;
            }
        }

        static void BuildStartButton(Transform root)
        {
            // On the front of the left pedestal, above the reader. Local -Y presses into the cabinet.
            var seat = new Vector3(-0.38f, 0.68f, -0.84f);
            var facing = Quaternion.Euler(-90f, 0f, 0f);
            Block(root, "StartBase", PrimitiveType.Cylinder, seat + new Vector3(0f, 0f, 0.02f), new Vector3(0.18f, 0.008f, 0.18f), BlenderLook.Encode(Plinth), facing);

            var button = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            button.name = "StartButton";
            button.transform.SetParent(root, false);
            button.transform.localPosition = seat;
            button.transform.localRotation = facing;
            button.transform.localScale = new Vector3(0.14f, 0.02f, 0.14f);
            PrimitiveMaterialApplier.Apply(button, BlenderLook.Encode(Frame));
            var collider = button.GetComponent<Collider>();
            if (collider != null)
                collider.isTrigger = true;
            AttractionPhysicsLayers.MarkTrigger(button);

            var view = button.AddComponent<PunchStartButtonView>();
            view.Assign(button.GetComponent<Renderer>());
        }

        static PunchPadView HangBag(Transform root, Vector3 hangPoint)
        {
            var bag = new GameObject("PunchBag");
            bag.transform.SetParent(root, false);
            bag.transform.localPosition = hangPoint;

            var capsule = bag.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 1;
            AttractionPhysicsLayers.MarkTrigger(bag);
            var body = bag.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            if (!TryAttachResource(bag.transform, capsule, PadResource, PadWidth, roundPad: true)
                && !TryAttachModel(bag.transform, capsule))
                AttachFallback(bag.transform, capsule);

            return bag.AddComponent<PunchPadView>();
        }

        static bool TryAttachModel(Transform bag, CapsuleCollider capsule)
        {
            return TryAttachResource(bag, capsule, BagResource, BagWidth, roundPad: false);
        }

        static bool TryAttachResource(Transform bag, CapsuleCollider capsule, string resource, float targetWidth, bool roundPad)
        {
            GameObject source = Resources.Load<GameObject>(resource);
            MeshFilter[] meshes = source != null ? source.GetComponentsInChildren<MeshFilter>() : null;
            if (meshes == null || meshes.Length == 0 || meshes[0].sharedMesh == null)
                return false;

            var bounds = new Bounds(meshes[0].sharedMesh.bounds.center, meshes[0].sharedMesh.bounds.size);
            float width = 0f;
            for (int i = 0; i < meshes.Length; i++)
            {
                Mesh mesh = meshes[i].sharedMesh;
                if (mesh == null)
                    continue;

                bounds.Encapsulate(mesh.bounds);
                width = Mathf.Max(width, mesh.bounds.size.x, mesh.bounds.size.z);
            }

            GameObject visual = Object.Instantiate(source, bag, false);
            visual.name = "Speedbag";
            visual.transform.localRotation = Quaternion.identity;
            float scale = width > 0.001f ? targetWidth / width : 1f;
            visual.transform.localScale = new Vector3(scale, scale, scale);
            visual.transform.localPosition = new Vector3(0f, -bounds.max.y * scale, 0f);
            Paint(visual);
            if (roundPad)
                FitRoundPad(capsule, bounds, scale);
            else
                FitCollider(capsule, bounds, scale);
            return true;
        }

        static void FitRoundPad(CapsuleCollider capsule, Bounds bounds, float scale)
        {
            float radius = Mathf.Max(bounds.size.x, bounds.size.z) * scale * 0.46f;
            capsule.direction = 1;
            capsule.radius = radius;
            capsule.height = radius * 2f;
            // The orb sits below the hang, so centre the trigger on the mesh instead of one radius down.
            capsule.center = new Vector3(0f, (bounds.center.y - bounds.max.y) * scale, 0f);
        }

        static void FitCollider(CapsuleCollider capsule, Bounds bounds, float scale)
        {
            float height = bounds.size.y * scale;
            float radius = Mathf.Max(bounds.size.x, bounds.size.z) * scale * 0.32f;
            capsule.height = Mathf.Max(height, radius * 2f);
            capsule.radius = radius;
            capsule.center = new Vector3(0f, -height * 0.5f, 0f);
        }

        static void AttachFallback(Transform bag, CapsuleCollider capsule)
        {
            Debug.LogWarning(PunchingBallBoothLayout.LogTag + " Speedbag mesh missing. Using a plain bag.");
            var fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fallback.name = "Bag";
            fallback.transform.SetParent(bag, false);
            fallback.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            fallback.transform.localScale = new Vector3(0.15f, 0.12f, 0.15f);
            PrimitiveMaterialApplier.Apply(fallback, Leather);
            var collider = fallback.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);

            capsule.height = 0.24f;
            capsule.radius = 0.075f;
            capsule.center = new Vector3(0f, -0.12f, 0f);
        }

        static void Paint(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                var painted = new Material[slots.Length];
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string materialName = slots[slot] != null ? slots[slot].name : string.Empty;
                    string name = (materialName + " " + renderers[i].gameObject.name).ToLowerInvariant();
                    if (name.Contains("frame"))
                        painted[slot] = Finish(Frame, 0.18f, 0f, 1.4f);
                    else if (name.Contains("screen"))
                        painted[slot] = Finish(ScreenFill, 0.22f, 0f, 0.9f);
                    else if (name.Contains("plinth"))
                        painted[slot] = Finish(Plinth, 0.45f, 0.3f);
                    else if (name.Contains("hardware"))
                        painted[slot] = Finish(Hardware, 0.32f, 0.85f);
                    else
                    {
                        bool leather = name.Contains("leather") || (slots.Length > 1 && slot == 0 && !name.Contains("cap") && !name.Contains("swivel"));
                        painted[slot] = leather ? FinishLeather() : Finish(Hardware, 0.32f, 0.85f);
                    }
                }

                renderers[i].sharedMaterials = painted;
            }
        }

        /// <summary>A material from Blender numbers: linear colour, roughness, metallic, emission strength.</summary>
        static Material Finish(Color color, float roughness, float metallic = 0f, float emission = 0f)
        {
            return BlenderLook.Create(color, roughness, metallic, emission);
        }

        /// <summary>The bag leather has no Blender material, so its colour is not encoded.</summary>
        static Material FinishLeather()
        {
            Material shared = PrimitiveMaterialApplier.Shared(Leather);
            if (shared == null)
                return null;

            var material = new Material(shared);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", 0.45f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", 0f);
            return material;
        }

        static GameObject Block(
            Transform parent,
            string name,
            PrimitiveType type,
            Vector3 position,
            Vector3 scale,
            Color color,
            Quaternion rotation)
        {
            var block = GameObject.CreatePrimitive(type);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localRotation = rotation;
            block.transform.localScale = scale;
            PrimitiveMaterialApplier.Apply(block, color);
            var collider = block.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);

            return block;
        }
    }
}
