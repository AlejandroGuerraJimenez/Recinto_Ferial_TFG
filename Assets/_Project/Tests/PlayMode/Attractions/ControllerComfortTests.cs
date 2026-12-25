using Fairground.View;
using Fairground.View.Attractions;
using NUnit.Framework;
using UnityEngine;

namespace Fairground.Tests.PlayMode.Attractions
{
    public class ControllerComfortTests
    {
        [TestCase(true, true, true, true)]
        [TestCase(false, true, true, false)]
        [TestCase(true, false, true, false)]
        [TestCase(false, true, false, true)]
        public void UsesPreferredHandWhenTracked(bool preferred, bool right, bool left, bool expected)
        {
            Assert.AreEqual(expected, RightControllerAim.SelectRight(preferred, right, left));
        }

        [Test]
        public void SnapTurnRequiresRelease()
        {
            bool latched = false;
            Assert.AreEqual(30f, AttractionStickMove.SnapAngle(1, ref latched));
            Assert.AreEqual(0f, AttractionStickMove.SnapAngle(.95f, ref latched));
            Assert.AreEqual(0f, AttractionStickMove.SnapAngle(.1f, ref latched));
            Assert.AreEqual(-30f, AttractionStickMove.SnapAngle(-1, ref latched));
        }

        [Test]
        public void RecenterKeepsCabinParentAndBringsExitIntoView()
        {
            var cabin = new GameObject("Cabin");
            var sign = new GameObject("Sign");
            try
            {
                var eyes = cabin.AddComponent<Camera>();
                var panel = MovablePanel.PlaceBeside(sign, cabin.transform, eyes, -1, .55f);
                sign.transform.SetParent(cabin.transform, true);
                sign.transform.position = Vector3.back * 30;
                cabin.transform.rotation = Quaternion.Euler(0, 120, 0);
                panel.Recenter(eyes);
                Assert.AreSame(cabin.transform, sign.transform.parent);
                var local = sign.transform.localPosition;
                Assert.Less(local.x, 0);
                Assert.Greater(local.z, 0);
                Assert.AreEqual(.55f, new Vector2(local.x, local.z).magnitude, .001f);
            }
            finally
            {
                Object.DestroyImmediate(sign);
                Object.DestroyImmediate(cabin);
            }
        }
    }
}
