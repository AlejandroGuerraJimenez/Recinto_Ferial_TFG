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
            Assert.IsFalse(ParcelEntry.TryChoose(false, AttractionId.BalloonThrow, AttractionDifficulty.Easy, out AttractionId missed));
            Assert.AreEqual(AttractionId.None, missed);

            Assert.IsFalse(ParcelEntry.TryChoose(true, AttractionId.None, AttractionDifficulty.Easy, out AttractionId empty));
            Assert.AreEqual(AttractionId.None, empty);
        }

        [Test]
        public void ModelWithoutDifficulty_DoesNotEnter()
        {
            Assert.IsFalse(ParcelEntry.TryChoose(true, AttractionId.DuckFishing, AttractionDifficulty.None, out AttractionId bare));
            Assert.AreEqual(AttractionId.None, bare);
        }

        [Test]
        public void FerrisWheel_EntersWithoutADifficulty()
        {
            Assert.IsTrue(ParcelEntry.TryChoose(true, AttractionId.FerrisWheel, AttractionDifficulty.None, out AttractionId chosen));
            Assert.AreEqual(AttractionId.FerrisWheel, chosen);
        }

        [Test]
        public void Hit_ChoosesTheAimedParcel()
        {
            Assert.IsTrue(ParcelEntry.TryChoose(true, AttractionId.DuckFishing, AttractionDifficulty.Hard, out AttractionId chosen));
            Assert.AreEqual(AttractionId.DuckFishing, chosen);
        }
    }
}
