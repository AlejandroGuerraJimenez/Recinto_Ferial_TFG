using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Fairground.View
{
    public enum FairCue { Start, Win, End, Bell, Pop, Punch, Catch, Basket, Click, Rail }

    public static class FairFeedback
    {
        static readonly Dictionary<FairCue, AudioClip> Clips = new();
        static AudioSource _source;

        public static void Play(FairCue cue, float strength = 0f, XRNode hand = XRNode.RightHand)
        {
            if (strength > 0)
            {
                var device = InputDevices.GetDeviceAtXRNode(hand);
                if (device.isValid && device.TryGetHapticCapabilities(out var caps) && caps.supportsImpulse)
                    device.SendHapticImpulse(0, Mathf.Clamp01(strength), 0.045f);
            }

            var camera = QuestUiAim.MainCamera;
            if (!camera) return;
            if (!_source || _source.gameObject != camera.gameObject)
            {
                _source = camera.gameObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.volume = 0.42f;
            }
            if (!Clips.TryGetValue(cue, out var clip) || !clip)
                Clips[cue] = clip = Resources.Load<AudioClip>("FeriaAudio/" + cue);
            if (clip) _source.PlayOneShot(clip);
        }
    }
}
