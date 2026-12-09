using System.Collections.Generic;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BalloonThrow
{
    /// <summary>
    /// Live parts of the dart machine: the START cap breathes while the machine waits for a new round,
    /// the dome lamps chase each other during a round, and the cyan/orange trim flares after every hit.
    /// </summary>
    public sealed class BalloonThrowMachineView : MonoBehaviour
    {
        const string EmissionColor = "_EmissionColor";
        const float FlashSeconds = 0.9f;
        const float FlashBoost = 1.8f;
        const float PulseSpeed = 3f;
        const float ChaseHertz = 1.6f;

        struct Glow
        {
            public Material Material;
            public Color Base;
        }

        readonly List<Glow> _trim = new List<Glow>();
        readonly List<Glow> _lampA = new List<Glow>();
        readonly List<Glow> _lampB = new List<Glow>();
        Material _start;
        Color _startBase;
        float _flashStart = -10f;
        bool _running = true;

        public StartButtonView StartButton { get; private set; }

        /// <summary>True while a round is on: the lamps chase and the START cap stays calm.</summary>
        public bool Running => _running;

        public void Attach(StartButtonView button) => StartButton = button;

        public void SetRunning(bool running) => _running = running;

        public void Configure(Material startMaterial, IList<Material> trim, IList<Material> lampA, IList<Material> lampB)
        {
            _start = startMaterial != null && startMaterial.HasProperty(EmissionColor) ? startMaterial : null;
            if (_start != null)
                _startBase = BlenderLook.GetEmission(_start);

            Collect(_trim, trim);
            Collect(_lampA, lampA);
            Collect(_lampB, lampB);
        }

        /// <summary>Flares the trim, e.g. when a dart hits a target.</summary>
        public void Flash() => _flashStart = Time.time;

        void Update()
        {
            if (_start != null)
            {
                float breathe = _running ? 0.25f : 0.55f + 0.45f * Mathf.Sin(Time.time * PulseSpeed);
                BlenderLook.SetEmission(_start, BlenderLook.Scale(_startBase, breathe));
            }

            float flash = Mathf.Clamp01(1f - (Time.time - _flashStart) / FlashSeconds);
            float gain = 1f + FlashBoost * flash * flash;
            Apply(_trim, gain);

            // Running: the two lamp sets swap places. Waiting: they breathe together, slowly.
            float swing = 0.5f + 0.5f * Mathf.Sin(Time.time * ChaseHertz * Mathf.PI * 2f);
            float a = _running ? 0.25f + 1.1f * swing : 0.35f + 0.25f * Mathf.Sin(Time.time * 1.2f);
            float b = _running ? 0.25f + 1.1f * (1f - swing) : a;
            Apply(_lampA, a * gain);
            Apply(_lampB, b * gain);
        }

        static void Collect(List<Glow> into, IList<Material> materials)
        {
            into.Clear();
            if (materials == null)
                return;

            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                if (material == null || !material.HasProperty(EmissionColor))
                    continue;

                into.Add(new Glow { Material = material, Base = BlenderLook.GetEmission(material) });
            }
        }

        static void Apply(List<Glow> glows, float gain)
        {
            for (int i = 0; i < glows.Count; i++)
                BlenderLook.SetEmission(glows[i].Material, BlenderLook.Scale(glows[i].Base, gain));
        }
    }
}
