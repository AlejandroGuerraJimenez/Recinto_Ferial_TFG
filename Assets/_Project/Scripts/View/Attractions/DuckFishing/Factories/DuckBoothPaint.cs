using System.Collections.Generic;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing.Factories
{
    /// <summary>
    /// Repaints the duck booth and the robot ducks by lowercase material name (see <c>Blender/DuckFishing</c>).
    /// One paint makes one material per name, so every part painted with it shares them and
    /// <see cref="DuckBoothNeonView"/> can animate the glowing ones in one place. Duck bodies, wings and bellies are
    /// made per body colour.
    /// </summary>
    public sealed class DuckBoothPaint
    {
        static readonly Color Body = new Color(0.05f, 0.08f, 0.18f, 1f);
        static readonly Color Gunmetal = new Color(0.17f, 0.19f, 0.23f, 1f);
        static readonly Color Plinth = new Color(0.03f, 0.045f, 0.09f, 1f);
        static readonly Color Hardware = new Color(0.10f, 0.10f, 0.12f, 1f);
        static readonly Color Steel = new Color(0.62f, 0.64f, 0.70f, 1f);
        static readonly Color Display = new Color(0.02f, 0.04f, 0.08f, 1f);
        static readonly Color Screen = new Color(0.03f, 0.14f, 0.24f, 1f);
        static readonly Color Cyan = new Color(0.35f, 0.86f, 1f, 1f);
        static readonly Color Orange = new Color(1f, 0.27f, 0.02f, 1f);
        static readonly Color Yellow = new Color(1f, 0.82f, 0.10f, 1f);
        static readonly Color Warning = new Color(0.93f, 0.74f, 0.12f, 1f);
        static readonly Color Bumper = new Color(0.70f, 0.08f, 0.10f, 1f);
        static readonly Color Lamp = new Color(1f, 0.12f, 0.04f, 1f);
        static readonly Color Water = new Color(0.04f, 0.42f, 0.78f, 1f);
        static readonly Color Ripple = new Color(0.55f, 0.95f, 1f, 1f);
        static readonly Color Belly = new Color(0.90f, 0.92f, 0.95f, 1f);
        static readonly Color Beak = new Color(0.95f, 0.46f, 0.08f, 1f);
        static readonly Color Ring = new Color(0.93f, 0.72f, 0.28f, 1f);

        readonly Dictionary<string, Material> _made = new Dictionary<string, Material>();
        readonly List<Material> _cyan = new List<Material>();
        readonly List<Material> _orange = new List<Material>();
        readonly List<Material> _yellow = new List<Material>();
        readonly List<Material> _lamp = new List<Material>();
        readonly List<Material> _water = new List<Material>();
        readonly List<Material> _ripple = new List<Material>();
        Color _duck = new Color(0.98f, 0.82f, 0.12f, 1f);

        public IList<Material> Cyans => _cyan;
        public IList<Material> Oranges => _orange;

        /// <summary>The lettering of the sign.</summary>
        public IList<Material> Yellows => _yellow;

        /// <summary>Small red indicator lamps.</summary>
        public IList<Material> Lamps => _lamp;

        /// <summary>The glowing water and the rings and arms that lie on it.</summary>
        public IList<Material> Waters => _water;

        public IList<Material> Ripples => _ripple;

        /// <summary>Paints a booth part. Duck parts take the paint's current duck colour.</summary>
        public void Apply(GameObject visual) => Apply(visual, _duck);

        /// <summary>Paints a duck part: the body and head take <paramref name="body"/>, wings a darker shade of it.</summary>
        public void Apply(GameObject visual, Color body)
        {
            _duck = body;
            Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] slots = renderers[i].sharedMaterials;
                var painted = new Material[slots.Length];
                for (int slot = 0; slot < slots.Length; slot++)
                    painted[slot] = Finish(Key(slots[slot]));

                renderers[i].sharedMaterials = painted;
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
            string cacheKey = name.StartsWith("duck") || name == "belly"
                ? name + "#" + ColorUtility.ToHtmlStringRGB(_duck)
                : name;
            if (_made.TryGetValue(cacheKey, out Material cached))
                return cached;

            Material made = Create(name);
            _made[cacheKey] = made;
            return made;
        }

        Material Create(string name)
        {
            switch (name)
            {
                // Roughness, metallic and emission as in make_material(...) of Blender/DuckFishing/build_booth.py.
                case "gunmetal": return Make(Gunmetal, 0.30f, 0.85f);
                case "plinth": return Make(Plinth, 0.45f, 0.3f);
                case "hardware": return Make(Hardware, 0.32f, 0.85f);
                case "steel": return Make(Steel, 0.20f, 0.95f);
                case "display": return Make(Display, 0.20f, 0f, 0.3f);
                case "screen": return Make(Screen, 0.22f, 0f, 0.9f);
                case "warn": return Make(Warning, 0.4f, 0f, 0.5f);
                case "bumper": return Make(Bumper, 0.55f);
                case "cyan": return Remember(_cyan, Make(Cyan, 0.18f, 0f, 1.6f));
                case "orange": return Remember(_orange, Make(Orange, 0.18f, 0f, 1.6f));
                case "yellow": return Remember(_yellow, Make(Yellow, 0.18f, 0f, 1.6f));
                case "lamp": return Remember(_lamp, Make(Lamp, 0.18f, 0f, 2f));
                case "water": return Remember(_water, Make(Water, 0.10f, 0f, 1.1f));
                case "ripple": return Remember(_ripple, Make(Ripple, 0.10f, 0f, 1.8f));
                case "duckbody": return Make(_duck, 0.35f, 0.2f);
                case "duckwing": return Make(Shade(_duck, 0.72f), 0.35f, 0.2f);
                case "belly": return Make(Belly, 0.30f, 0.3f);
                case "beak": return Make(Beak, 0.40f);
                case "ring": return Make(Ring, 0.25f, 0.9f, 0.4f);
                default:
                    BlenderLook.WarnIfUnmapped(nameof(DuckBoothPaint), name);
                    return Make(Body, 0.38f, 0.45f);
            }
        }

        static Color Shade(Color color, float amount)
        {
            return new Color(color.r * amount, color.g * amount, color.b * amount, 1f);
        }

        static Material Remember(List<Material> list, Material material)
        {
            if (material != null)
                list.Add(material);

            return material;
        }

        static Material Make(Color color, float roughness, float metallic = 0f, float emission = 0f)
        {
            return BlenderLook.Create(color, roughness, metallic, emission);
        }
    }
}
