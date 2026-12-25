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
        const string TemplateResourceName = "HudSignPanel";
        const float GlowRest = 1f;
        const float GlowAimed = 1.85f;

        static readonly int GlowId = Shader.PropertyToID("_Glow");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");

        static Mesh _quad;
        Material _material;

        public static Transform Create(Transform parent, Vector2 sizeMeters)
        {
            var sign = new GameObject("Sign");
            sign.transform.SetParent(parent, false);
            sign.transform.localScale = new Vector3(sizeMeters.x, sizeMeters.y, 1f);

            var filter = sign.AddComponent<MeshFilter>();
            filter.sharedMesh = QuadMesh();
            var renderer = sign.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var box = sign.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 0.06f);

            var panel = sign.AddComponent<HudSignPanel>();
            float aspect = sizeMeters.y > 0.0001f ? sizeMeters.x / sizeMeters.y : 1f;
            panel._material = CreateMaterial(aspect);
            if (panel._material != null)
                renderer.sharedMaterial = panel._material;

            return sign.transform;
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

        static Material CreateMaterial(float aspect)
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
