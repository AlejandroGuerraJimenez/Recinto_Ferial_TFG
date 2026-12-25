using Fairground.View;
using NUnit.Framework;
using UnityEngine;

namespace Fairground.Tests.PlayMode.Attractions
{
    public class FairFeedbackTests
    {
        [Test]
        public void AllCuesHaveShortMonoClips()
        {
            Assert.IsNotNull(Resources.Load<AudioClip>("FeriaAudio/Map"));
            foreach (FairCue cue in System.Enum.GetValues(typeof(FairCue)))
            {
                var clip = Resources.Load<AudioClip>("FeriaAudio/" + cue);
                Assert.IsNotNull(clip, cue.ToString());
                Assert.AreEqual(1, clip.channels);
                Assert.That(clip.length, Is.InRange(0.04f, 1f));
            }
        }
    }
}
