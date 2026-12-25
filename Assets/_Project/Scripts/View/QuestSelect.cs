using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using InputCommon = UnityEngine.InputSystem.CommonUsages;
using XrCommon = UnityEngine.XR.CommonUsages;
using XrDevice = UnityEngine.XR.InputDevice;

namespace Fairground.View
{
    /// <summary>
    /// Trigger, grip and face buttons from the Input System XR layout, with the XR InputDevices
    /// path as a fallback when a controller profile has not created an XRController yet.
    /// </summary>
    public static class QuestSelect
    {
        const float TriggerPress = 0.55f;

        static int _deviceFrame = -1;
        static bool _rightHeld, _leftHeld;
        static bool _rightPressed, _leftPressed;

        public static void AddTriggerBindings(InputAction action, bool leftHand = true)
        {
            if (action == null)
                return;

            action.AddBinding("<XRController>{RightHand}/triggerPressed");
            action.AddBinding("<XRController>{RightHand}/trigger").WithInteraction("Press");
            if (!leftHand)
                return;

            action.AddBinding("<XRController>{LeftHand}/triggerPressed");
            action.AddBinding("<XRController>{LeftHand}/trigger").WithInteraction("Press");
        }

        public static bool WasPressed(InputAction action, bool leftHand = true)
        {
            SampleDevice();
            if (action != null && action.WasPressedThisFrame())
                return true;

            return _rightPressed || (leftHand && _leftPressed);
        }

        public static bool TriggerHeld(bool rightHand)
        {
            if (ReadButton(rightHand, "triggerPressed") || ReadAxis(rightHand, "trigger") >= TriggerPress)
                return true;

            XrDevice device = Device(rightHand);
            if (device.TryGetFeatureValue(XrCommon.triggerButton, out bool pressed) && pressed)
                return true;

            return device.TryGetFeatureValue(XrCommon.trigger, out float value) && value >= TriggerPress;
        }

        public static bool GripHeld(bool rightHand)
        {
            if (ReadButton(rightHand, "gripPressed") || ReadAxis(rightHand, "grip") >= TriggerPress)
                return true;

            XrDevice device = Device(rightHand);
            if (device.TryGetFeatureValue(XrCommon.gripButton, out bool pressed) && pressed)
                return true;

            return device.TryGetFeatureValue(XrCommon.grip, out float value) && value >= TriggerPress;
        }

        public static bool PrimaryHeld(bool rightHand)
        {
            if (ReadButton(rightHand, "primaryButton"))
                return true;

            return Device(rightHand).TryGetFeatureValue(XrCommon.primaryButton, out bool pressed) && pressed;
        }

        public static bool SecondaryHeld(bool rightHand)
        {
            if (ReadButton(rightHand, "secondaryButton"))
                return true;

            return Device(rightHand).TryGetFeatureValue(XrCommon.secondaryButton, out bool pressed) && pressed;
        }

        public static bool MenuHeld(bool rightHand)
        {
            if (ReadButton(rightHand, "menuButton") || ReadButton(rightHand, "menu"))
                return true;

            return Device(rightHand).TryGetFeatureValue(XrCommon.menuButton, out bool pressed) && pressed;
        }

        public static bool StickClicked(bool rightHand)
        {
            if (ReadButton(rightHand, "thumbstickClicked") || ReadButton(rightHand, "primary2DAxisClick"))
                return true;

            return Device(rightHand).TryGetFeatureValue(XrCommon.primary2DAxisClick, out bool pressed) && pressed;
        }

        public static bool TryStick(bool rightHand, out Vector2 stick)
        {
            XRController controller = Controller(rightHand);
            StickControl stickControl = controller != null ? controller.TryGetChildControl<StickControl>("thumbstick") : null;
            if (stickControl == null && controller != null)
                stickControl = controller.TryGetChildControl<StickControl>("primary2DAxis");
            if (stickControl != null)
            {
                stick = stickControl.ReadValue();
                return true;
            }

            Vector2Control axis = controller != null ? controller.TryGetChildControl<Vector2Control>("thumbstick") : null;
            if (axis == null && controller != null)
                axis = controller.TryGetChildControl<Vector2Control>("primary2DAxis");
            if (axis != null)
            {
                stick = axis.ReadValue();
                return true;
            }

            return Device(rightHand).TryGetFeatureValue(XrCommon.primary2DAxis, out stick);
        }

        public static bool TryDevicePosition(bool rightHand, out Vector3 position)
        {
            XRController controller = Controller(rightHand);
            Vector3Control pose = controller != null ? controller.TryGetChildControl<Vector3Control>("devicePosition") : null;
            if (pose != null)
            {
                position = pose.ReadValue();
                return true;
            }

            return Device(rightHand).TryGetFeatureValue(XrCommon.devicePosition, out position);
        }

        static void SampleDevice()
        {
            if (_deviceFrame == Time.frameCount)
                return;

            bool right = TriggerHeld(true), left = TriggerHeld(false);
            _rightPressed = right && !_rightHeld;
            _leftPressed = left && !_leftHeld;
            _rightHeld = right;
            _leftHeld = left;
            _deviceFrame = Time.frameCount;
        }

        static bool ReadButton(bool rightHand, string name)
        {
            XRController controller = Controller(rightHand);
            ButtonControl button = controller != null ? controller.TryGetChildControl<ButtonControl>(name) : null;
            return button != null && button.isPressed;
        }

        static float ReadAxis(bool rightHand, string name)
        {
            XRController controller = Controller(rightHand);
            AxisControl axis = controller != null ? controller.TryGetChildControl<AxisControl>(name) : null;
            return axis != null ? axis.ReadValue() : 0f;
        }

        static XRController Controller(bool rightHand)
        {
            return InputSystem.GetDevice<XRController>(rightHand ? InputCommon.RightHand : InputCommon.LeftHand);
        }

        static XrDevice Device(bool rightHand)
        {
            return UnityEngine.XR.InputDevices.GetDeviceAtXRNode(rightHand ? XRNode.RightHand : XRNode.LeftHand);
        }
    }
}
