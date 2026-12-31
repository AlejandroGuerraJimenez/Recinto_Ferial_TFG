using Fairground.Core.Attractions;
using Fairground.ViewModel;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class ParcelEntryTests
    {
        [Test]
        public void Miss_DoesNotChooseAnAttraction()
        {
            Assert.IsFalse(ParcelEntry.TryChoose(false, AttractionId.BalloonThrow, true, out AttractionId missed));
            Assert.AreEqual(AttractionId.None, missed);

            Assert.IsFalse(ParcelEntry.TryChoose(true, AttractionId.None, true, out AttractionId empty));
            Assert.AreEqual(AttractionId.None, empty);
        }

        [Test]
        public void ModelWithoutConfirm_DoesNotEnter()
        {
            Assert.IsFalse(ParcelEntry.TryChoose(true, AttractionId.DuckFishing, false, out AttractionId bare));
            Assert.AreEqual(AttractionId.None, bare);
        }

        [Test]
        public void FerrisWheel_NeedsTheEnterButton()
        {
            Assert.IsFalse(ParcelEntry.TryChoose(true, AttractionId.FerrisWheel, false, out AttractionId bare));
            Assert.AreEqual(AttractionId.None, bare);

            Assert.IsTrue(ParcelEntry.TryChoose(true, AttractionId.FerrisWheel, true, out AttractionId chosen));
            Assert.AreEqual(AttractionId.FerrisWheel, chosen);
        }

        [Test]
        public void Confirm_ChoosesTheAimedParcel()
        {
            Assert.IsTrue(ParcelEntry.TryChoose(true, AttractionId.DuckFishing, true, out AttractionId chosen));
            Assert.AreEqual(AttractionId.DuckFishing, chosen);
        }
    }
}
