using Fairground.Core.Attractions;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions
{
    public sealed class CityLoadTests
    {
        [Test]
        public void Classify_ReportsSlowUntilRenderableCityIsReady()
        {
            Assert.AreEqual(CityFault.NoNetwork, CityRecovery.Classify(false, false, false, 1f));
            Assert.AreEqual(CityFault.TilesetFailed, CityRecovery.Classify(true, true, false, 1f));
            Assert.AreEqual(CityFault.Slow, CityRecovery.Classify(true, false, false, CityRecovery.SlowAfterSeconds));
            Assert.AreEqual(CityFault.None, CityRecovery.Classify(true, false, false, 1f));
            Assert.AreEqual(CityFault.Slow, CityRecovery.Classify(true, false, false, 30f));
            Assert.AreEqual(CityFault.None, CityRecovery.Classify(true, false, true, 30f));
            Assert.IsFalse(CityRecovery.OffersPlainCourt(ride: true));
            Assert.IsTrue(CityRecovery.OffersPlainCourt(ride: false));
        }

        [Test]
        public void Gate_RejectsASecondRequest_AndIgnoresThePreviousGeneration()
        {
            var gate = new CityRequestGate();
            Assert.IsTrue(gate.TryBegin());
            int first = gate.Generation;
            Assert.IsFalse(gate.TryBegin());
            gate.Finish(first);
            Assert.IsFalse(gate.Busy);

            Assert.IsTrue(gate.TryBegin());
            int second = gate.Generation;
            gate.Finish(first);
            Assert.IsTrue(gate.Busy, "A late response must not unlock a newer retry.");
            Assert.IsFalse(gate.TryBegin());
            gate.Cancel();
            Assert.IsFalse(gate.IsCurrent(first));
            Assert.IsFalse(gate.IsCurrent(second));
            Assert.IsFalse(gate.Busy);
            Assert.IsTrue(gate.TryBegin());
        }

        [Test]
        public void MeshBeforeTheThreshold_StaysQuiet_WhenTheHeightSampleMisses()
        {
            var signals = new CityLoadSignals();
            signals.NoteMesh();
            signals.NoteHeightMiss();

            Assert.AreEqual(CityFault.None, signals.Fault(networkUp: true, 1f));
            Assert.AreEqual(CityFault.None, signals.Fault(networkUp: true, CityRecovery.SlowAfterSeconds + 1f));
            Assert.AreEqual(1, signals.HeightMisses);
        }

        [Test]
        public void WholeTilesetFailure_IsNotASingleMissingTile()
        {
            var failed = new CityLoadSignals();
            failed.NoteTilesetFailed();
            failed.NoteMesh();

            Assert.AreEqual(CityFault.TilesetFailed, failed.Fault(networkUp: true, 1f));
            Assert.IsFalse(failed.MeshVisible);

            var gap = new CityLoadSignals();
            gap.NoteHeightMiss();
            Assert.AreEqual(CityFault.None, gap.Fault(networkUp: true, 1f));
            Assert.AreNotEqual(CityFault.TilesetFailed, gap.Fault(networkUp: true, 30f));
        }

        [Test]
        public void MissingMesh_WarnsAfterTwelveSeconds_AVisibleCityDoesNot()
        {
            var missing = new CityLoadSignals();
            missing.NoteHeightMiss();
            Assert.AreEqual(CityFault.None, missing.Fault(networkUp: true, 1f));
            Assert.AreEqual(CityFault.Slow, missing.Fault(networkUp: true, CityRecovery.SlowAfterSeconds));

            var visible = new CityLoadSignals();
            visible.NoteMesh();
            visible.NoteHeightMiss();
            Assert.AreEqual(CityFault.None, visible.Fault(networkUp: true, 30f));
        }

        [Test]
        public void WaitingIsNotAvailable_EvenWhenTheFaultIsStillQuiet()
        {
            var waiting = new CityLoadSignals();
            Assert.AreEqual(CityFault.None, waiting.Fault(networkUp: true, 1f));
            Assert.AreEqual(CityPhase.WaitingForMesh, waiting.Phase(networkUp: true, 1f));
            Assert.AreEqual(CityPhase.WaitingForMesh, waiting.Phase(networkUp: true, CityRecovery.SlowAfterSeconds));
            Assert.AreNotEqual(CityPhase.Available, waiting.Phase(networkUp: true, 1f));

            waiting.NoteMesh();
            Assert.AreEqual(CityPhase.Available, waiting.Phase(networkUp: true, 1f));

            var failed = new CityLoadSignals();
            failed.NoteTilesetFailed();
            Assert.AreEqual(CityPhase.Failed, failed.Phase(networkUp: true, 1f));
            Assert.AreEqual(CityPhase.Failed, failed.Phase(networkUp: false, 1f));
        }

        [Test]
        public void UsableMesh_RequiresVerticesAndAVisibleSize()
        {
            Assert.IsFalse(CityMeshRules.IsUsable(0, 2f, 2f, 2f));
            Assert.IsFalse(CityMeshRules.IsUsable(2, 2f, 2f, 2f));
            Assert.IsFalse(CityMeshRules.IsUsable(24, 0f, 0f, 0f));
            Assert.IsTrue(CityMeshRules.IsUsable(24, 1f, 1f, 1f));
        }

        [Test]
        public void LondonVisit_NeedsAFullLapAndAnAvailableCity()
        {
            Assert.IsFalse(LondonRideVisit.ShouldRecord(circuitComplete: false, cityAvailable: true));
            Assert.IsFalse(LondonRideVisit.ShouldRecord(circuitComplete: true, cityAvailable: false));
            Assert.IsTrue(LondonRideVisit.ShouldRecord(circuitComplete: true, cityAvailable: true));
        }
    }
}
