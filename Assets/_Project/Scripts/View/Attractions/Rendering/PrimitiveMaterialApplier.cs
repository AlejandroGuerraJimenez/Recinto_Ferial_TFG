using System.Collections.Generic;
using UnityEngine;

namespace Fairground.View.Attractions.Rendering
{
    /// <summary>
    /// Applies a URP Lit color to primitive renderers via a shared Color→Material cache.
    /// Template: AttractionPrimitiveLit (SetTemplate / Resources). Avoids per-renderer instances.
    /// </summary>
    public static class PrimitiveMaterialApplier
    {
        const string TemplateResourceName = "AttractionPrimitiveLit";

        static Material _template;
        static readonly Dictionary<Color32, Material> Cache = new Dictionary<Color32, Material>(64);

        public static void SetTemplate(Material template)
        {
            if (ReferenceEquals(template, _template))
                return;

            _template = template;
            Cache.Clear();
        }

        public static Material Shared(Color color) => GetOrCreateShared(color);

        public static void Apply(GameObject target, Color color)
        {
            var renderer = target != null ? target.GetComponent<Renderer>() : null;
            if (renderer == null)
                return;

            var material = GetOrCreateShared(color);
            if (material == null)
                return;

            renderer.sharedMaterial = material;
        }

        static Material GetOrCreateShared(Color color)
        {
            Color32 key = color;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            var created = CreateMaterial(color);
            if (created == null)
                return null;

            Cache[key] = created;
            return created;
        }

        static Material CreateMaterial(Color color)
        {
            var source = ResolveTemplate();
            Material material;

            if (IsUsable(source))
            {
                material = new Material(source);
            }
            else
            {
                var shader = ResolveShaderFallback();
                if (shader == null)
                {
                    Debug.LogError(
                        "PrimitiveMaterialApplier: missing AttractionPrimitiveLit. " +
                        "Assign primitiveLitTemplate on the scene installer or place it under Resources.");
                    return null;
                }

                material = new Material(shader);
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            material.color = color;
            return material;
        }

        static bool IsUsable(Material material)
        {
            var shader = material != null ? material.shader : null;
            return shader != null && shader.isSupported && shader.name != "Hidden/InternalErrorShader";
        }

        static Material ResolveTemplate()
        {
            if (IsUsable(_template))
                return _template;

            _template = Resources.Load<Material>(TemplateResourceName);
            return _template;
        }

        static Shader ResolveShaderFallback()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && lit.isSupported) return lit;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            return unlit != null && unlit.isSupported ? unlit : null;
        }
    }
}
