using Fairground.Model;
using Fairground.ViewModel;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class ProgressNoticeTextTests
    {
        [Test]
        public void QuietNotice_HasNoSentence()
        {
            Assert.AreEqual("", ProgressNoticeText.From(ProgressNotice.Ignored));
        }

        [Test]
        public void UnlockAndRecord_ShareOneSentence()
        {
            var notice = new ProgressNotice(
                true, false, true, false, true, false, 12, true, 12, true, 8, 40);
            Assert.AreEqual("¡Nuevo récord! Difícil desbloqueado.", ProgressNoticeText.From(notice));
        }

        [Test]
        public void MapComplete_TakesPriority()
        {
            var notice = new ProgressNotice(
                true, false, false, true, false, true, 0, false, 0, false, 0, 0);
            Assert.AreEqual("Mapa completo. Puedes seguir jugando.", ProgressNoticeText.From(notice));
        }
    }
}
