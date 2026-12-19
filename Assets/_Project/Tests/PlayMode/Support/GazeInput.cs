using Fairground.View.Attractions;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Fairground.Tests.PlayMode.Support
{
    /// <summary>
    /// Aims the main camera at a plate and presses the same button the booths listen for.
    /// </summary>
    public static class GazeInput
    {
        public static IEnumerator LookAndPress(Transform target)
        {
            Assert.IsNotNull(target, "Nothing to look at.");
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "The scene has no main camera.");

            Vector3 toward = target.position - camera.transform.position;
            if (toward.sqrMagnitude < 0.0001f)
                toward = Vector3.forward;

            camera.transform.rotation = Quaternion.LookRotation(toward.normalized, Vector3.up);

            // Batch-mode Game views have no focus. Route the virtual mouse to the game
            // and keep desktop mouse-look from overriding the simulated headset pose.
            var desktop = Object.FindAnyObjectByType<DesktopPlaySupport>();
            bool restoreDesktop = desktop != null && desktop.enabled;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
#if UNITY_EDITOR
            var routing = settings.editorInputBehaviorInPlayMode;
#endif
            Mouse mouse = null;
            try
            {
                if (restoreDesktop)
                    desktop.enabled = false;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                mouse = InputSystem.AddDevice<Mouse>();
                InputSystem.EnableDevice(mouse);
                Physics.SyncTransforms();
                var eyes = camera.transform;
                Assert.IsTrue(Physics.Raycast(eyes.position, eyes.forward, out var hit, 5f), $"No hit on {target.name}");
                Assert.AreEqual(target, hit.transform, $"Could not aim at {target.name}");
                InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
                yield return null;
                Assert.IsTrue(mouse.leftButton.isPressed, "The virtual click was not delivered.");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
            }
            finally
            {
                if (mouse != null && mouse.added)
                    InputSystem.RemoveDevice(mouse);
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = routing;
#endif
                settings.backgroundBehavior = background;
                if (restoreDesktop && desktop != null)
                    desktop.enabled = true;
            }
        }
    }
}
