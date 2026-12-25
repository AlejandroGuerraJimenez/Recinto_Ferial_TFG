using System.Collections.Generic;
using Fairground.View.Attractions.Rendering;
using UnityEngine;

namespace Fairground.View.Attractions.BasketballHoop
{
    /// <summary>
    /// Live parts of the arcade machine: the START cap breathes while the machine waits for the player,
    /// the mesh gate holds the balls back until the round starts, and the cyan/orange trim flares after every basket.
    /// </summary>
    public sealed class BasketballMachineView : MonoBehaviour
    {
        const float FlashSeconds = 0.9f;
        const float FlashBoost = 1.8f;
        const float PulseSpeed = 3f;

        struct Glow
        {
            public Material Material;
            public Color Base;
        }

        readonly List<Glow> _trim = new List<Glow>();
        BasketDetectorView _detector;
        Material _start;
        Color _startBase;
        float _flashStart = -10f;
        bool _running;

        public StartButtonView StartButton { get; private set; }
        public BallGateView Gate { get; private set; }

        /// <summary>True while a round is on: the gate is open and the START cap stops breathing.</summary>
        public bool Running => _running;

        public void Attach(StartButtonView button, BallGateView gate)
        {
            StartButton = button;
            Gate = gate;
            SetRunning(false, snap: true);
        }

        /// <summary>Opens the gate and calms the START cap while a round is on; closes and wakes them otherwise.</summary>
        public void SetRunning(bool running, bool snap = false)
        {
            _running = running;
            if (Gate != null)
                Gate.SetOpen(running, snap);
        }

        public void Configure(BasketDetectorView detector, Material startMaterial, IList<Material> trim)
        {
            Unsubscribe();
            _detector = detector;
            if (_detector != null)
                _detector.Scored += OnScored;

            _start = startMaterial;
            if (BlenderLook.PrepareEmission(_start))
                _startBase = BlenderLook.GetEmission(_start);
            else
                _start = null;

            _trim.Clear();
            if (trim == null)
                return;

            for (int i = 0; i < trim.Count; i++)
            {
                Material material = trim[i];
                if (!BlenderLook.PrepareEmission(material))
                    continue;

                _trim.Add(new Glow { Material = material, Base = BlenderLook.GetEmission(material) });
            }
        }

        /// <summary>Flares the trim, e.g. when a ball goes through the ring.</summary>
        public void Flash()
        {
            _flashStart = Time.time;
            _trimRestored = false;
        }

        bool _trimRestored;

        void OnDestroy() => Unsubscribe();

        void Update()
        {
            if (_start != null)
            {
                float breathe = _running ? 0.2f : 0.55f + 0.45f * Mathf.Sin(Time.time * PulseSpeed);
                BlenderLook.UpdateEmission(_start, BlenderLook.Scale(_startBase, breathe));
            }

            if (_trimRestored) return;
            float flash = Mathf.Clamp01(1f - (Time.time - _flashStart) / FlashSeconds);
            _trimRestored = flash <= 0f;
            float gain = 1f + FlashBoost * flash * flash;
            for (int i = 0; i < _trim.Count; i++)
                BlenderLook.UpdateEmission(_trim[i].Material, BlenderLook.Scale(_trim[i].Base, gain));
        }

        void OnScored(BasketballBallView ball) => Flash();

        void Unsubscribe()
        {
            if (_detector != null)
                _detector.Scored -= OnScored;

            _detector = null;
        }
    }
}
