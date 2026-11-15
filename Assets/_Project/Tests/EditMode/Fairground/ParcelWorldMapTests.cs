using Fairground.Core.Planes;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Fairground
{
    public sealed class ParcelWorldMapTests
    {
        [Test]
        public void LondonEye_ProjectsJustWestOfTheMeridian()
        {
            // FerrisWheelSiteLayout hub: 51.5033416 N, 0.1196765 W.
            ParcelWorldMap.Project(-0.1196765d, 51.5033416d, 2d, 1d, out double x, out double z);

            Assert.AreEqual(-0.0006648694444444381d, x, 1e-9d);
            Assert.AreEqual(0.2861296755555556d, z, 1e-9d);
        }

        [Test]
        public void Antimeridian_SitsOnOppositeEdges()
        {
            ParcelWorldMap.Project(180d, 0d, 2d, 1d, out double east, out double eastZ);
            ParcelWorldMap.Project(-180d, 0d, 2d, 1d, out double west, out double westZ);

            Assert.AreEqual(1d, east, 1e-9d);
            Assert.AreEqual(-1d, west, 1e-9d);
            Assert.AreEqual(0d, eastZ, 1e-9d);
            Assert.AreEqual(0d, westZ, 1e-9d);
        }

        [Test]
        public void WideBounds_RunAlongX()
        {
            Assert.IsTrue(ParcelWorldMap.TryFit(4d, 1d, out double longitude, out double latitude, out bool alongX));
            Assert.IsTrue(alongX);
            Assert.AreEqual(4d, longitude, 1e-9d);
            Assert.AreEqual(1d, latitude, 1e-9d);
        }

        [Test]
        public void TallBounds_RunAlongTheLongAxis()
        {
            Assert.IsTrue(ParcelWorldMap.TryFit(1d, 4d, out double longitude, out double latitude, out bool alongX));
            Assert.IsFalse(alongX);
            Assert.AreEqual(4d, longitude, 1e-9d);
            Assert.AreEqual(1d, latitude, 1e-9d);
        }

        [Test]
        public void TallBounds_PutEastOnPositiveZ()
        {
            ParcelWorldMap.Place(180d, 0d, 4d, 1d, false, out double x, out double z);
            Assert.AreEqual(0d, x, 1e-9d);
            Assert.AreEqual(2d, z, 1e-9d);
        }
    }
}
