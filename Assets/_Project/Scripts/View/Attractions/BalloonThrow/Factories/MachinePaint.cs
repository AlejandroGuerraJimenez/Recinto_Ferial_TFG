using System.Collections.Generic;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow.Factories
{
    /// <summary>
    /// Repaints the dart machine's meshes by lowercase material name (see <c>Blender/BalloonThrow/build_machine.py</c>).
    /// It remembers the glowing materials it hands out, so <see cref="BalloonThrowMachineView"/> can animate them.
    /// </summary>
    public sealed class MachinePaint
    {
        static readonly Color Body = new Color(0.05f, 0.08f, 0.18f, 1f);
        static readonly Color Gunmetal = new Color(0.17f, 0.19f, 0.23f, 1f);
        static readonly Color Plinth = new Color(0.03f, 0.045f, 0.09f, 1f);
        static readonly Color Glass = new Color(0.06f, 0.30f, 0.52f, 1f);
        static readonly Color Display = new Color(0.02f, 0.05f, 0.10f, 1f);
        static readonly Color Cyan = new Color(0.35f, 0.86f, 1f, 1f);
        static readonly Color Orange = new Color(1f, 0.27f, 0.02f, 1f);
        static readonly Color Hardware = new Color(0.10f, 0.10f, 0.12f, 1f);
        static readonly Color Warning = new Color(0.93f, 0.74f, 0.12f, 1f);
        static readonly Color Steel = new Color(0.62f, 0.64f, 0.70f, 1f);
        static readonly Color LampRed = new Color(1f, 0.12f, 0.04f, 1f);
        static readonly Color LampAmber = new Color(1f, 0.50f, 0.05f, 1f);
        static readonly Color StartCap = new Color(0.30f, 0.92f, 1f, 1f);

        readonly List<Material> _trim = new List<Material>();
        readonly List<Material> _lampA = new List<Material>();
        readonly List<Material> _lampB = new List<Material>();

        /// <summary>Cyan and orange trim: flares when something is hit.</summary>
        public IList<Material> Trim => _trim;

        /// <summary>The red lamps of the dome (even ones) and the amber ones (odd ones). They take turns.</summary>
        public IList<Material> LampA => _lampA;

        public IList<Material> LampB => _lampB;

        /// <summary>The START cap's material, set when <c>StartButton</c> is painted.</summary>
        public Material Start { get; private set; }

        public void Reset()
        {
            _trim.Clear();
            _lampA.Clear();
            _lampB.Clear();
            Start = null;
        }

        public void Apply(GameObject visual, string resource)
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
            if (name.Contains("plinth"))
                return Make(Plinth, 0.3f, 0.3f);
            if (name.Contains("gunmetal"))
                return Make(Gunmetal, 0.45f, 0.8f);
            if (name.Contains("hardware"))
                return Make(Hardware, 0.3f, 0.85f);
            if (name.Contains("display"))
                return Make(Display, 0.7f, 0f, 0.3f);
            if (name.Contains("screen"))
                return Make(Glass, 0.7f, 0f, 0.8f);
            if (name.Contains("startcap"))
            {
                Material cap = Make(StartCap, 0.5f, 0f, 1.4f);
                if (resource == "StartButton")
                    Start = cap;
                return cap;
            }

            if (name.Contains("cyan"))
                return Remember(_trim, Make(Cyan, 0.5f, 0f, 1.6f));
            if (name.Contains("orange"))
                return Remember(_trim, Make(Orange, 0.5f, 0f, 1.6f));
            if (name.Contains("lampb"))
                return Remember(_lampB, Make(LampAmber, 0.5f, 0f, 2f));
            if (name.Contains("lamp"))
                return Remember(_lampA, Make(LampRed, 0.5f, 0f, 2f));
            if (name.Contains("warn"))
                return Make(Warning, 0.35f, 0f, 0.35f);
            if (name.Contains("steel"))
                return Make(Steel, 0.75f, 0.95f);

            return Make(Body, 0.4f, 0.4f);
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
    }
}
