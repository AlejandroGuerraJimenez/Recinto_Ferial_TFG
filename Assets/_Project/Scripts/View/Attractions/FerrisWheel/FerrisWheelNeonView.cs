using System.Collections.Generic;
using Fairground.View.Attractions.FerrisWheel.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.FerrisWheel
{
    /// <summary>
    /// The neon of the wheel and the booth. Every colour breathes at its own pace and phase, and the three sets of
    /// ring lights take turns so a pulse of light runs around the rim.
    /// </summary>
    public sealed class FerrisWheelNeonView : MonoBehaviour
    {
        const float ChaseSecondsPerTurn = 1.8f;

        sealed class Glow
        {
            public Material Material;
            public Color Base;
        }

        sealed class Channel
        {
            public readonly List<Glow> Glows = new List<Glow>();
            public float Period;
            public float Phase;
            public float Low;
            public float High;
        }

        readonly List<Channel> _pulses = new List<Channel>();
        readonly Channel[] _chase = new Channel[3];

        public void Configure(FerrisWheelPaint paint)
        {
            _pulses.Clear();
            AddPulse(paint.Reds, 2.4f, 0f, 1.0f, 2.4f);
            AddPulse(paint.Cyans, 3.1f, 1.0f, 1.0f, 2.2f);
            AddPulse(paint.Yellows, 2.7f, 2.0f, 1.0f, 2.2f);
            AddPulse(paint.Oranges, 2.2f, 0.5f, 1.0f, 2.2f);
            AddPulse(paint.Indicators, 1.2f, 0f, 0.3f, 2.4f);

            _chase[0] = Build(paint.LampsA);
            _chase[1] = Build(paint.LampsB);
            _chase[2] = Build(paint.LampsC);
        }

        void Update()
        {
            float time = Time.time;
            for (int i = 0; i < _pulses.Count; i++)
            {
                Channel channel = _pulses[i];
                float wave = 0.5f + 0.5f * Mathf.Sin((time / channel.Period + channel.Phase) * Mathf.PI * 2f);
                Set(channel, Mathf.Lerp(channel.Low, channel.High, wave));
            }

            for (int i = 0; i < _chase.Length; i++)
            {
                Channel channel = _chase[i];
                if (channel == null)
                    continue;

                float turn = time / ChaseSecondsPerTurn - i / 3f;
                float wave = Mathf.Max(0f, Mathf.Cos(turn * Mathf.PI * 2f));
                Set(channel, 0.35f + 2.6f * wave * wave * wave);
            }
        }

        void AddPulse(IList<Material> materials, float period, float phase, float low, float high)
        {
            Channel channel = Build(materials);
            if (channel == null)
                return;

            channel.Period = period;
            channel.Phase = phase;
            channel.Low = low;
            channel.High = high;
            _pulses.Add(channel);
        }

        static Channel Build(IList<Material> materials)
        {
            if (materials == null || materials.Count == 0)
                return null;

            var channel = new Channel();
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                if (material == null || !material.HasProperty("_EmissionColor"))
                    continue;

                Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                channel.Glows.Add(new Glow { Material = material, Base = color });
            }

            return channel.Glows.Count > 0 ? channel : null;
        }

        static void Set(Channel channel, float intensity)
        {
            for (int i = 0; i < channel.Glows.Count; i++)
            {
                Glow glow = channel.Glows[i];
                if (glow.Material != null)
                    glow.Material.SetColor("_EmissionColor", glow.Base * intensity);
            }
        }
    }
}
