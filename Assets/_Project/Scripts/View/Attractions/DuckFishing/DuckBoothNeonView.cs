using System.Collections.Generic;
using Fairground.View.Attractions.DuckFishing.Factories;
using UnityEngine;

namespace Fairground.View.Attractions.DuckFishing
{
    /// <summary>
    /// The glow of the duck booth. Every colour breathes at its own pace and phase, and the water shimmers.
    /// </summary>
    public sealed class DuckBoothNeonView : MonoBehaviour
    {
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

        readonly List<Channel> _channels = new List<Channel>();

        public void Configure(DuckBoothPaint paint)
        {
            _channels.Clear();
            Add(paint.Cyans, 3.1f, 0f, 1.0f, 2.2f);
            Add(paint.Oranges, 2.3f, 0.5f, 1.0f, 2.2f);
            Add(paint.Yellows, 2.7f, 0.25f, 1.2f, 2.4f);
            Add(paint.Lamps, 1.2f, 0f, 0.3f, 2.4f);
            Add(paint.Waters, 3.6f, 0.2f, 0.8f, 1.5f);
            Add(paint.Ripples, 2.2f, 0.6f, 1.2f, 2.4f);
        }

        void Update()
        {
            float time = Time.time;
            for (int i = 0; i < _channels.Count; i++)
            {
                Channel channel = _channels[i];
                float wave = 0.5f + 0.5f * Mathf.Sin((time / channel.Period + channel.Phase) * Mathf.PI * 2f);
                float intensity = Mathf.Lerp(channel.Low, channel.High, wave);
                for (int g = 0; g < channel.Glows.Count; g++)
                {
                    Glow glow = channel.Glows[g];
                    if (glow.Material != null)
                        glow.Material.SetColor("_EmissionColor", glow.Base * intensity);
                }
            }
        }

        void Add(IList<Material> materials, float period, float phase, float low, float high)
        {
            if (materials == null || materials.Count == 0)
                return;

            var channel = new Channel { Period = period, Phase = phase, Low = low, High = high };
            for (int i = 0; i < materials.Count; i++)
            {
                Material material = materials[i];
                if (material == null || !material.HasProperty("_EmissionColor"))
                    continue;

                Color color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;
                channel.Glows.Add(new Glow { Material = material, Base = color });
            }

            if (channel.Glows.Count > 0)
                _channels.Add(channel);
        }
    }
}
