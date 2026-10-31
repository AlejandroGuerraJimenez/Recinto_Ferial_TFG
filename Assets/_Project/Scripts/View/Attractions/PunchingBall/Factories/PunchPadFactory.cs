using Fairground.View;
using Fairground.View.Attractions.Rendering;
using TMPro;
using UnityEngine;

namespace Fairground.View.Attractions.PunchingBall.Factories
{
    /// <summary>
    /// Carnival boxer: tall cabinet and a flat hood whose front is a semicircle. The bag hangs under that curve.
    /// </summary>
    public sealed class PunchPadFactory
    {
        const string BagResource = "Models/Speedbag/Speedbag";
        const float BagWidth = 0.32f;
        const float BodyWidth = 0.92f;
        const float BodyHeight = 2.4f;
        const float BodyDepth = 0.46f;
        const float BodyY = 1.2f;
        const float BodyZ = 0.18f;
        const float HoodThickness = 0.26f;
        const float NoseZ = -0.58f;

        static readonly Color Cabinet = new Color(0.78f, 0.07f, 0.09f, 1f);
        static readonly Color Leather = new Color(0.72f, 0.08f, 0.06f, 1f);
        static readonly Color Hardware = new Color(0.08f, 0.07f, 0.07f, 1f);
        static readonly Color ScreenBezel = new Color(0.06f, 0.06f, 0.07f, 1f);
        static readonly Color ScreenGlass = new Color(0.02f, 0.04f, 0.03f, 1f);
        static readonly Color ScoreDigits = new Color(1f, 0.78f, 0.15f, 1f);
        static readonly Color Caption = new Color(1f, 0.95f, 0.82f, 1f);
        static readonly Color StartIdle = new Color(0.75f, 0.12f, 0.1f, 1f);

        static float FrontFace => BodyZ - BodyDepth * 0.5f;

        public PunchPadView Create()
        {
            var root = new GameObject("PunchMachine");
            root.transform.position = new Vector3(0f, 0f, 2.65f);

            BuildCabinet(root.transform);
            var screen = root.AddComponent<PunchScoreScreenView>();
            BuildScoreScreen(root.transform, screen);
            BuildStartButton(root.transform);
            return HangBag(root.transform, new Vector3(0f, CabinetTop - 0.22f, NoseZ));
        }

        static void BuildCabinet(Transform root)
        {
            Block(root, "Cabinet", PrimitiveType.Cube, new Vector3(0f, BodyY, BodyZ), new Vector3(BodyWidth, BodyHeight, BodyDepth), Cabinet);
            BuildArm(root);
        }

        static float CabinetTop => BodyY + BodyHeight * 0.5f;

        static float CabinetBack => BodyZ + BodyDepth * 0.5f;

        static void BuildArm(Transform root)
        {
            float centerY = CabinetTop + HoodThickness * 0.5f;
            float boxFront = NoseZ + 0.04f;
            float boxBack = CabinetBack;
            float depth = boxBack - boxFront;
            float centerZ = (boxBack + boxFront) * 0.5f;
            Block(root, "Hood", PrimitiveType.Cube, new Vector3(0f, centerY, centerZ), new Vector3(BodyWidth, HoodThickness, depth), Cabinet);
            Block(root, "HoodNose", PrimitiveType.Cylinder, new Vector3(0f, centerY, NoseZ), new Vector3(BodyWidth, HoodThickness * 0.5f, BodyWidth), Cabinet);

            var peg = new Vector3(0f, CabinetTop - 0.05f, NoseZ);
            Block(root, "Swivel", PrimitiveType.Cylinder, peg, new Vector3(0.07f, 0.04f, 0.07f), Hardware);
        }

        static void BuildStartButton(Transform root)
        {
            float hoodTop = CabinetTop + HoodThickness;
            Vector3 seat = new Vector3(0.18f, hoodTop + 0.03f, NoseZ - BodyWidth * 0.28f);
            Block(root, "StartBase", PrimitiveType.Cylinder, seat + new Vector3(0f, -0.02f, 0f), new Vector3(0.2f, 0.012f, 0.2f), Hardware);

            var button = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            button.name = "StartButton";
            button.transform.SetParent(root, false);
            button.transform.localPosition = seat;
            button.transform.localScale = new Vector3(0.14f, 0.022f, 0.14f);
            PrimitiveMaterialApplier.Apply(button, StartIdle);
            var collider = button.GetComponent<Collider>();
            if (collider != null)
                collider.isTrigger = true;

            var view = button.AddComponent<PunchStartButtonView>();
            view.Assign(button.GetComponent<Renderer>());
        }

        static void BuildScoreScreen(Transform root, PunchScoreScreenView screen)
        {
            float bezelZ = FrontFace - 0.02f;
            float textZ = FrontFace - 0.07f;
            Label(root, "ScoreCaption", new Vector3(0f, 2.05f, textZ), new Vector2(0.8f, 0.32f), "SCORE", 0.45f);
            TextMeshPro score = Digits(root, "Score", new Vector3(0f, 1.62f, bezelZ), new Vector2(0.58f, 0.36f), 1.7f);
            Label(root, "TargetCaption", new Vector3(-0.22f, 1.31f, textZ), new Vector2(0.4f, 0.18f), "WIN", 0.24f);
            Label(root, "BestCaption", new Vector3(0.22f, 1.31f, textZ), new Vector2(0.48f, 0.18f), "HIGH SCORE", 0.18f);
            TextMeshPro target = Digits(root, "Target", new Vector3(-0.18f, 1.08f, bezelZ), new Vector2(0.3f, 0.18f), 0.55f);
            TextMeshPro best = Digits(root, "Best", new Vector3(0.18f, 1.08f, bezelZ), new Vector2(0.3f, 0.18f), 0.55f);
            screen.Assign(score, target, best);
        }

        static TextMeshPro Digits(Transform root, string name, Vector3 bezelCenter, Vector2 size, float maxFont)
        {
            Block(root, name + "Bezel", PrimitiveType.Cube, bezelCenter, new Vector3(size.x, size.y, 0.036f), ScreenBezel);
            Block(root, name + "Glass", PrimitiveType.Cube, bezelCenter + new Vector3(0f, 0f, -0.018f), new Vector3(size.x - 0.05f, size.y - 0.05f, 0.012f), ScreenGlass);
            return Label(root, name + "Digits", bezelCenter + new Vector3(0f, 0f, -0.034f), size - new Vector2(0.08f, 0.06f), "000", maxFont, ScoreDigits);
        }

        static void Label(Transform root, string name, Vector3 position, Vector2 size, string value, float maxFont)
        {
            Label(root, name, position, size, value, maxFont, Caption);
        }

        static TextMeshPro Label(Transform root, string name, Vector3 position, Vector2 size, string value, float maxFont, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.identity;
            var text = go.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.color = color;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.sizeDelta = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 0.04f;
            text.fontSizeMax = maxFont;
            return text;
        }

        static PunchPadView HangBag(Transform root, Vector3 hangPoint)
        {
            var bag = new GameObject("PunchBag");
            bag.transform.SetParent(root, false);
            bag.transform.localPosition = hangPoint;

            var capsule = bag.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.direction = 1;
            var body = bag.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            if (!TryAttachModel(bag.transform, capsule))
                AttachFallback(bag.transform, capsule);

            return bag.AddComponent<PunchPadView>();
        }

        static bool TryAttachModel(Transform bag, CapsuleCollider capsule)
        {
            GameObject source = Resources.Load<GameObject>(BagResource);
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
            float scale = width > 0.001f ? BagWidth / width : 1f;
            visual.transform.localScale = new Vector3(scale, scale, scale);
            visual.transform.localPosition = new Vector3(0f, -bounds.max.y * scale, 0f);
            Paint(visual);
            FitCollider(capsule, bounds, scale);
            return true;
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
                    bool leather = name.Contains("leather") || (slots.Length > 1 && slot == 0 && !name.Contains("cap") && !name.Contains("swivel"));
                    painted[slot] = Finish(leather ? Leather : Hardware, leather ? 0.45f : 0.2f);
                }

                renderers[i].sharedMaterials = painted;
            }
        }

        static Material Finish(Color color, float smoothness)
        {
            Material shared = PrimitiveMaterialApplier.Shared(color);
            if (shared == null)
                return null;

            var material = new Material(shared);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);

            return material;
        }

        static GameObject Block(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            var block = GameObject.CreatePrimitive(type);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = scale;
            PrimitiveMaterialApplier.Apply(block, color);
            var collider = block.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);

            return block;
        }
    }
}
