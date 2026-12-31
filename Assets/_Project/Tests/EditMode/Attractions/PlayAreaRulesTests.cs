using Fairground.Model.Attractions;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions
{
    public sealed class PlayAreaRulesTests
    {
        static PlayAreaRules Sample()
        {
            return new PlayAreaRules(
                new PlayAreaBox(-1f, 0f, -3f, 1f, 2f, -1f),
                new[] { new PlayAreaBox(-1f, 0f, -0.8f, 1f, 2f, 1f) },
                0.04f,
                0.08f,
                new[] { new PlayAreaBox(-0.4f, 1f, -0.2f, 0.4f, 2f, 0.4f) });
        }

        [Test]
        public void StandingInFrontOfTheMachineIsAllowed()
        {
            PlayAreaRules rules = Sample();
            Assert.IsTrue(rules.IsPlayerAllowed(0f, 1.6f, -2f, true));
        }

        [Test]
        public void HeadInsideTheMachineIsRejected()
        {
            PlayAreaRules rules = Sample();
            Assert.IsFalse(rules.IsPlayerAllowed(0f, 1.6f, 0.2f, true));
        }

        [Test]
        public void HysteresisKeepsInvasionUntilTheHeadReturnsFarEnough()
        {
            PlayAreaRules rules = Sample();
            Assert.IsFalse(rules.IsPlayerAllowed(0f, 1.6f, -0.95f, true));
            Assert.IsFalse(rules.IsPlayerAllowed(0f, 1.6f, -1.02f, false), "Still inside the return band.");
            Assert.IsTrue(rules.IsPlayerAllowed(0f, 1.6f, -1.20f, false));
        }

        [Test]
        public void ThrowFromTheRampStaysLegalWhenTheHoopIsRestricted()
        {
            PlayAreaRules rules = Sample();
            Assert.IsTrue(rules.IsActionOriginAllowed(0f, 1.1f, -1.6f));
            Assert.IsTrue(rules.CanStartAction(true, 0f, 1.1f, -1.6f));
        }

        [Test]
        public void ReleasingInsideTheHoopIsRejected()
        {
            PlayAreaRules rules = Sample();
            Assert.IsFalse(rules.IsActionOriginAllowed(0f, 1.6f, 0.1f));
            Assert.IsFalse(rules.CanStartAction(true, 0f, 1.6f, 0.1f));
        }

        [Test]
        public void InvadingBlocksANewActionEvenFromALegalOrigin()
        {
            PlayAreaRules rules = Sample();
            Assert.IsFalse(rules.CanStartAction(false, 0f, 1.1f, -1.6f));
        }

        [Test]
        public void ALegalReleaseKeepsItsRightToScore()
        {
            Assert.IsTrue(PlayAreaRules.CanResolveReleasedAction(true));
            Assert.IsFalse(PlayAreaRules.CanResolveReleasedAction(false));
        }
    }
}
