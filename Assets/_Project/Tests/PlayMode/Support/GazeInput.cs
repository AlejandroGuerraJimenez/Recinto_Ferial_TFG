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

            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1 });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
        }
    }
}
