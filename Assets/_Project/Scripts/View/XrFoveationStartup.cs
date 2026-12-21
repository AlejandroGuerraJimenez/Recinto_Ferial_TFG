using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Fairground.View
{
    /// <summary>
    /// Assigns a fixed foveated rendering level once the XR display is running.
    /// Eye-tracked foveation stays off. Refresh rate is left to the headset.
    /// </summary>
    public sealed class XrFoveationStartup : MonoBehaviour
    {
        const float FixedLevel = 1f;
        static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();
        static bool _booted;
        bool _applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (_booted)
                return;

            _booted = true;
            var go = new GameObject("XrFoveationStartup");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<XrFoveationStartup>();
        }

        void Update()
        {
            if (_applied)
                return;

            Displays.Clear();
            SubsystemManager.GetSubsystems(Displays);
            for (int i = 0; i < Displays.Count; i++)
            {
                XRDisplaySubsystem display = Displays[i];
                if (display == null || !display.running)
                    continue;

                display.foveatedRenderingLevel = FixedLevel;
                display.foveatedRenderingFlags = 0;
                _applied = true;
                enabled = false;
                return;
            }
        }
    }
}
