using System.Collections.Generic;
using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace Fairground.View.Attractions.FerrisWheel.Factories
{
    /// <summary>
    /// Repaints the wheel and the ticket booth by lowercase material name (see <c>Blender/FerrisWheel</c> and
    /// <c>Blender/TicketBooth</c>). One paint makes one material per name, so every part painted with it shares
    /// them and <see cref="FerrisWheelNeonView"/> can animate the glowing ones in one place.
    /// </summary>
    public sealed class FerrisWheelPaint
    {
        static readonly Color Body = new Color(0.05f, 0.08f, 0.18f, 1f);
        static readonly Color Gunmetal = new Color(0.17f, 0.19f, 0.23f, 1f);
        static readonly Color Hardware = new Color(0.10f, 0.10f, 0.12f, 1f);
        static readonly Color Steel = new Color(0.62f, 0.64f, 0.70f, 1f);
        static readonly Color Deck = new Color(0.12f, 0.13f, 0.16f, 1f);
        static readonly Color Plinth = new Color(0.03f, 0.045f, 0.09f, 1f);
        static readonly Color Warning = new Color(0.93f, 0.74f, 0.12f, 1f);
        static readonly Color Red = new Color(1f, 0.10f, 0.14f, 1f);
        static readonly Color Cyan = new Color(0.35f, 0.86f, 1f, 1f);
        static readonly Color Yellow = new Color(1f, 0.85f, 0.10f, 1f);
        static readonly Color Orange = new Color(1f, 0.27f, 0.02f, 1f);
        static readonly Color LampA = new Color(0.55f, 0.95f, 1f, 1f);
        static readonly Color LampB = new Color(1f, 0.72f, 0.22f, 1f);
        static readonly Color LampC = new Color(1f, 0.30f, 0.45f, 1f);
        static readonly Color LampInside = new Color(1f, 0.90f, 0.65f, 1f);
        static readonly Color LampRed = new Color(1f, 0.12f, 0.04f, 1f);
        static readonly Color Glass = new Color(0.30f, 0.72f, 0.95f, 0.26f);
        static readonly Color Hologram = new Color(0.40f, 0.90f, 1f, 0.55f);
        static readonly Color Screen = new Color(0.05f, 0.22f, 0.36f, 1f);
        static readonly Color Display = new Color(0.02f, 0.05f, 0.10f, 1f);

        readonly Dictionary<string, Material> _made = new Dictionary<string, Material>();
        readonly List<Material> _red = new List<Material>();
        readonly List<Material> _cyan = new List<Material>();
        readonly List<Material> _yellow = new List<Material>();
        readonly List<Material> _orange = new List<Material>();
        readonly List<Material> _lampA = new List<Material>();
        readonly List<Material> _lampB = new List<Material>();
        readonly List<Material> _lampC = new List<Material>();
        readonly List<Material> _indicator = new List<Material>();

        /// <summary>Colour of the YES / NO pad cap (material <c>padcap</c>).</summary>
        public Color PadCap { get; set; } = new Color(0.30f, 0.80f, 0.40f, 1f);

        public IList<Material> Reds => _red;
        public IList<Material> Cyans => _cyan;
        public IList<Material> Yellows => _yellow;
        public IList<Material> Oranges => _orange;

        /// <summary>The three interleaved sets of ring lights. They take turns, so the light runs around the rim.</summary>
        public IList<Material> LampsA => _lampA;
        public IList<Material> LampsB => _lampB;
        public IList<Material> LampsC => _lampC;

        /// <summary>Small red indicator lamps.</summary>
        public IList<Material> Indicators => _indicator;

        public void Apply(GameObject visual)
        {
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                Material[] slots = renderer.sharedMaterials;
                var painted = new Material[slots.Length];
                bool glass = false;
                for (int slot = 0; slot < slots.Length; slot++)
                {
                    string name = Key(slots[slot]);
                    glass |= name == "glass" || name == "holo";
                    painted[slot] = Finish(name);
                }

                renderer.sharedMaterials = painted;
                if (glass)
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static string Key(Material material)
        {
            if (material == null)
                return string.Empty;

            // Blender appends ".001" to duplicate names; only the letters matter.
            string name = material.name.ToLowerInvariant();
            int end = 0;
            while (end < name.Length && char.IsLetter(name[end]))
                end++;

            return name.Substring(0, end);
        }

        Material Finish(string name)
        {
            if (_made.TryGetValue(name, out Material cached))
                return cached;

            Material made = Create(name);
            _made[name] = made;
            return made;
        }

        Material Create(string name)
        {
            switch (name)
            {
                case "gunmetal": return Make(Gunmetal, 0.45f, 0.8f);
                case "hardware": return Make(Hardware, 0.3f, 0.85f);
                case "steel": return Make(Steel, 0.75f, 0.95f);
                case "deck": return Make(Deck, 0.45f, 0.5f);
                case "plinth": return Make(Plinth, 0.3f, 0.3f);
                case "warn": return Make(Warning, 0.35f, 0f, 0.35f);
                case "screen": return Make(Screen, 0.7f, 0f, 0.8f);
                case "display": return Make(Display, 0.7f, 0f, 0.3f);
                case "red": return Remember(_red, Make(Red, 0.5f, 0f, 1.8f));
                case "cyan": return Remember(_cyan, Make(Cyan, 0.5f, 0f, 1.8f));
                case "yellow": return Remember(_yellow, Make(Yellow, 0.5f, 0f, 1.8f));
                case "orange": return Remember(_orange, Make(Orange, 0.5f, 0f, 1.8f));
                case "lampa": return Remember(_lampA, Make(LampA, 0.5f, 0f, 2.2f));
                case "lampb": return Remember(_lampB, Make(LampB, 0.5f, 0f, 2.2f));
                case "lampc": return Remember(_lampC, Make(LampC, 0.5f, 0f, 2.2f));
                case "lamp": return Remember(_indicator, Make(LampRed, 0.5f, 0f, 2f));
                case "lampin": return Make(LampInside, 0.3f, 0f, 1.6f);
                case "padcap": return Make(PadCap, 0.4f, 0f, 0.7f);
                case "glass": return MakeTransparent(Glass, 0.9f, 0.2f);
                case "holo": return MakeTransparent(Hologram, 0.5f, 1.4f);
                default: return Make(Body, 0.4f, 0.4f);
            }
        }

        static Material Remember(List<Material> list, Material material)
        {
            if (material != null)
                list.Add(material);

            return material;
        }

        static Material Make(Color color, float smoothness, float metallic = 0f, float emission = 0f)
        {
            Material shared = PrimitiveMaterialApplier.Shared(color);
            if (shared == null)
                return null;

            var material = new Material(shared);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", metallic);
            if (emission > 0f && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }

            return material;
        }

        /// <summary>Alpha-blended, two-sided: a rider inside a pod sees its glass from behind too.</summary>
        static Material MakeTransparent(Color color, float smoothness, float emission)
        {
            Material material = Make(new Color(color.r, color.g, color.b, 1f), smoothness, 0f, emission);
            if (material == null)
                return null;

            SetFloat(material, "_Surface", 1f);
            SetFloat(material, "_Blend", 0f);
            SetFloat(material, "_SrcBlend", (float)BlendMode.SrcAlpha);
            SetFloat(material, "_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_SrcBlendAlpha", (float)BlendMode.One);
            SetFloat(material, "_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            SetFloat(material, "_ZWrite", 0f);
            SetFloat(material, "_Cull", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else
                material.color = color;

            return material;
        }

        static void SetFloat(Material material, string property, float value)
        {
            if (material.HasProperty(property))
                material.SetFloat(property, value);
        }
    }
}
