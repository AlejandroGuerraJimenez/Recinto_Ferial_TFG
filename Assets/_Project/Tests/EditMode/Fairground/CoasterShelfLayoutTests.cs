using Fairground.Core.Planes;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class CoasterShelfLayoutTests
    {
        [Test]
        public void Fit_KeepsTheShelfInsideTheBoardWidth()
        {
            CoasterShelfLayout.Fit(2f, 1f, out float width, out float height, out float depth);

            Assert.Greater(width, 0.2f);
            Assert.LessOrEqual(width, 2f * 0.9f);
            Assert.AreEqual(width * CoasterShelfLayout.HeightRatio, height, 1e-5f);
            Assert.AreEqual(width * CoasterShelfLayout.DepthRatio, depth, 1e-5f);
        }

        [Test]
        public void Origin_SitsPastThePositiveZEdge_FacingTheMap()
        {
            CoasterShelfLayout.Fit(2f, 1f, out _, out _, out float shelfDepth);
            CoasterShelfLayout.Origin(2f, 1f, shelfDepth, out float x, out float y, out float z, out float yaw);

            Assert.AreEqual(0f, x, 1e-5f);
            Assert.AreEqual(0f, y, 1e-5f);
            Assert.Greater(z, 0.5f);
            Assert.AreEqual(180f, yaw, 1e-5f);
        }
    }
}
