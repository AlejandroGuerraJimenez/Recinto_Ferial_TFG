using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Model.Attractions.FerrisWheel;
using Fairground.Tests.PlayMode.Support;
using Fairground.View.Attractions.FerrisWheel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public sealed class FerrisWheelPlayModeTests
    {
        [UnityTest]
        public IEnumerator GuideCanReopenAndBothPanelsFollowTheCabin()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.FerrisWheel.SceneName);
            var guide = AttractionSceneTestHelper.Require<LondonLandmarkGuide>();
            var eyes = Camera.main;
            var cabin = new GameObject("GuideTestCabin");
            try
            {
                var tab = GameObject.Find("Lugares").transform;
                tab.position = eyes.transform.position + 40 * Vector3.up;
                LondonLandmarkGuide.FollowCabin(cabin.transform);
                var reading = cabin.transform.Find("LandmarkReading");
                Assert.AreSame(cabin.transform, tab.parent);
                Assert.IsNotNull(reading);
                Assert.Less(Vector3.Distance(eyes.transform.position, tab.position), 1.2f);
                Assert.Less(Vector3.Distance(eyes.transform.position, reading.position), 1.2f);
                for (int i = 0; i < 2; i++)
                {
                    yield return GazeInput.LookAndPress(tab);
                    Assert.IsTrue(guide.LabelsHidden);
                    yield return GazeInput.LookAndPress(tab);
                    Assert.IsFalse(guide.LabelsHidden);
                }
            }
            finally { Object.Destroy(cabin); }
        }

        [UnityTest]
        public IEnumerator FerrisWheelScene_SpinsAndKeepsCabinsUpright()
        {
            yield return AttractionSceneTestHelper.LoadAttractionScene(AttractionCatalog.FerrisWheel.SceneName);

            var controller = AttractionSceneTestHelper.Require<FerrisWheelAttractionHost>();
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel != null && controller.ViewModel.IsRiding,
                3f,
                "FerrisWheel ViewModel did not enter Riding.");

            var rig = AttractionSceneTestHelper.Require<FerrisWheelRigView>();
            Assert.AreEqual(AttractionId.FerrisWheel, controller.AttractionId);
            Assert.AreEqual(FerrisWheelPhase.Riding, controller.ViewModel.Phase);
            Assert.AreEqual(FerrisWheelSiteLayout.CabinCount, rig.CabinCount);
            Assert.IsNotNull(rig.Wheel);
            Assert.IsNotNull(rig.GetCabin(0).Find(FerrisWheelTicketBooth.SeatName), "Every pod needs a seat for the rider.");
            Assert.IsNotNull(Object.FindAnyObjectByType<FerrisWheelTicketBooth>(), "The ticket booth is missing.");

            float startAngle = controller.ViewModel.AngleDegrees;
            yield return AttractionSceneTestHelper.WaitUntil(
                () => controller.ViewModel.AngleDegrees > startAngle + 8f,
                3f,
                "Ferris wheel angle did not advance.");

            float wheelZ = rig.Wheel.localEulerAngles.z;
            float delta = Mathf.DeltaAngle(controller.ViewModel.AngleDegrees, wheelZ);
            Assert.Less(Mathf.Abs(delta), 1f);
            Assert.Greater(Vector3.Dot(rig.GetCabin(0).up, Vector3.up), 0.98f);
        }
    }
}
