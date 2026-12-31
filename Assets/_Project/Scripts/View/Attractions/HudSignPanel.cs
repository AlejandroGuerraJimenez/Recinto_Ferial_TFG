using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View.Attractions
{
    /// <summary>
    /// Framed panel shared by the stage signs. Unity's quad already faces local -Z,
    /// the side these signs are read from, so it is not yawed.
    /// The collider stays on this object, which is what the aim ray hits.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudSignPanel : MonoBehaviour
    {
        public static readonly Vector2 StageSize = new Vector2(0.78f, 0.48f);
        public static readonly Vector2 ConfirmSize = new Vector2(1.20f, 0.64f);
        public static readonly Vector2 NoticeSize = new Vector2(1.20f, 0.28f);
        public static readonly Vector2 TallNoticeSize = new Vector2(1.28f, 0.46f);
        public static readonly Vector2 ButtonSize = new Vector2(0.46f, 0.14f);
        public static readonly Vector2 WideButtonSize = new Vector2(0.54f, 0.14f);

        const string TemplateResourceName = "HudSignPanel";
        const float GlowRest = 1f;
        const float GlowAimed = 1.85f;
        const float CaptionDepth = -0.04f;

        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int ButtonId = Shader.PropertyToID("_Button");

        static Mesh _quad;
        Material _material;

        public static Transform Create(Transform parent, Vector2 sizeMeters)
        {
            return Create(parent, sizeMeters, "Sign", true);
        }

        public static Transform Create(Transform parent, Vector2 sizeMeters, string objectName, bool clickable)
        {
            return Create(parent, sizeMeters, objectName, clickable, false);
        }

        public static Transform CreateButton(Transform parent, Vector2 sizeMeters, string objectName)
        {
            return Create(parent, sizeMeters, objectName, true, true);
        }

        public static Transform Create(
            Transform parent,
            Vector2 sizeMeters,
            string objectName,
            bool clickable,
            bool button)
        {
            var sign = new GameObject(string.IsNullOrEmpty(objectName) ? "Sign" : objectName);
            sign.transform.SetParent(parent, false);
            sign.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 1f);

            var filter = sign.AddComponent<MeshFilter>();
            filter.sharedMesh = QuadMesh();
            var renderer = sign.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            if (clickable)
            {
                var box = sign.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 1f, 0.06f);
            }

            var panel = sign.AddComponent<HudSignPanel>();
            float aspect = sizeMeters.y > 0.0001f ? sizeMeters.x / sizeMeters.y : 1f;
            panel._material = CreateMaterial(aspect, button);
            if (panel._material != null)
                renderer.sharedMaterial = panel._material;

            return sign.transform;
        }

        /// <summary>
        /// Caption on an unscaled root. Size is in metres, matching the panel.
        /// </summary>
        public static TextMeshPro Caption(
            Transform parent,
            string value,
            Vector2 size,
            float fontMin,
            float fontMax)
        {
            return Caption(parent, value, size, fontMin, fontMax, Color.white, Vector3.zero);
        }

        public static TextMeshPro Caption(
            Transform parent,
            string value,
            Vector2 size,
            float fontMin,
            float fontMax,
            Color color,
            Vector3 localPosition)
        {
            var textObject = new GameObject("Label");
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = localPosition + new Vector3(0f, 0f, CaptionDepth);
            var text = textObject.AddComponent<TextMeshPro>();
            text.font = TmpFontResolver.Font();
            text.text = value ?? string.Empty;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.enableAutoSizing = true;
            text.fontSizeMin = fontMin;
            text.fontSizeMax = fontMax;
            text.rectTransform.sizeDelta = size;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        /// <summary>
        /// Caption parented to a scaled sign. Inverse scale keeps the letters in metres.
        /// </summary>
        public static TextMeshPro CaptionOnSign(
            Transform sign,
            string value,
            float fontMin,
            float fontMax)
        {
            Vector3 scale = sign != null ? sign.localScale : Vector3.one;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
            TextMeshPro text = Caption(
                sign,
                value,
                new Vector2(sx * 0.88f, sy * 0.78f),
                fontMin,
                fontMax);
            text.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);
            return text;
        }

        public static void SetAimed(Transform panel, bool aimed)
        {
            if (panel == null)
                return;

            var sign = panel.GetComponent<HudSignPanel>();
            if (sign == null || sign._material == null)
                return;

            if (sign._material.HasProperty(GlowId))
                sign._material.SetFloat(GlowId, aimed ? GlowAimed : GlowRest);
            else
                sign._material.color = FallbackColor(aimed);
        }

        void OnDestroy()
        {
            if (_material == null)
                return;

            if (Application.isPlaying)
                Destroy(_material);
            else
                DestroyImmediate(_material);
        }

        static Material CreateMaterial(float aspect, bool button)
        {
            var source = Resources.Load<Material>(TemplateResourceName);
            var shader = source != null ? source.shader : null;
            if (!IsPanelShader(shader))
            {
                source = null;
                shader = Shader.Find("Fairground/HudSignPanel");
            }

            if (!IsPanelShader(shader))
            {
                Debug.LogWarning($"HudSignPanel: using plain background on {SystemInfo.graphicsDeviceType}.");
                var plain = Rendering.PrimitiveMaterialApplier.Shared(FallbackColor(false));
                return plain != null ? new Material(plain) : null;
            }

            var material = source != null ? new Material(source) : new Material(shader);
            material.SetFloat(AspectId, aspect);
            material.SetFloat(GlowId, GlowRest);
            if (material.HasProperty(ButtonId))
                material.SetFloat(ButtonId, button ? 1f : 0f);
            return material;
        }

        static bool IsPanelShader(Shader shader) =>
            shader != null && shader.name == "Fairground/HudSignPanel" && shader.isSupported;

        static Color FallbackColor(bool aimed) =>
            aimed ? new Color(0.06f, 0.32f, 0.42f) : new Color(0.04f, 0.07f, 0.11f);

        static Mesh QuadMesh()
        {
            if (_quad != null)
                return _quad;

            _quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            if (_quad != null)
                return _quad;

            // Same layout as Unity's quad: visible from local -Z, u = 0 on the left.
            _quad = new Mesh { name = "HudSignQuad" };
            _quad.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f),
                new Vector3(0.5f, 0.5f, 0f),
            };
            _quad.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            };
            _quad.normals = new[]
            {
                Vector3.back,
                Vector3.back,
                Vector3.back,
                Vector3.back,
            };
            _quad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            return _quad;
        }
    }
}
