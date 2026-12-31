using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.ViewModel.Attractions.RollerCoaster;
using NUnit.Framework;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace Fairground.Tests.EditMode.Attractions.RollerCoaster
{
    public sealed class CoasterWorkshopViewModelTests
    {
        static string TempPath() =>
            Path.Combine(Path.GetTempPath(), "coaster-j04-" + Guid.NewGuid().ToString("N") + ".json");

        static TrackStore JsonStore(string path) =>
            new TrackStore(path, JsonUtility.ToJson, JsonUtility.FromJson<TrackData>);

        static void Cleanup(string path)
        {
            foreach (var suffix in new[] { "", ".bak", ".tmp", ".recovered", ".recovered.bak", ".recovered.tmp" })
                File.Delete(path + suffix);
        }

        static CoasterWorkshopViewModel Open(string path) => new CoasterWorkshopViewModel(JsonStore(path));

        static void BuildOpenClimb(TrackEditor editor)
        {
            Assert.IsTrue(editor.Add(new Vector3(-24f, 4f, 16f)), editor.Error);
            Assert.IsTrue(editor.Add(new Vector3(-10f, 6f, 20f)), editor.Error);
            Assert.IsTrue(editor.Add(new Vector3(8f, 8f, 18f)), editor.Error);
        }

        [Test]
        public void DeviceAnchorFailureAsksForANewSurface()
        {
            Assert.AreEqual(WorkshopAnchorOutcome.ManualRecovery,
                CoasterWorkshopViewModel.ResolveAnchor(false, true, false));
            Assert.AreEqual(WorkshopAnchorOutcome.ManualRecovery,
                CoasterWorkshopViewModel.ResolveAnchor(false, false, false));
            Assert.AreEqual(WorkshopAnchorOutcome.AnchorPose,
                CoasterWorkshopViewModel.ResolveAnchor(false, true, true));
            Assert.AreEqual(WorkshopAnchorOutcome.DesktopPose,
                CoasterWorkshopViewModel.ResolveAnchor(true, true, false));
        }

        [Test]
        public void SessionSeparatesWaitingEditingSimulationAndRecovery()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                Assert.AreEqual(WorkshopPhase.Editing, workshop.Phase);

                workshop.BeginWaitingForAnchor();
                Assert.AreEqual(WorkshopPhase.WaitingForAnchor, workshop.Phase);
                Assert.AreEqual(CoasterWorkshopViewModel.WaitingNotice, workshop.Notice);
                Assert.IsFalse(workshop.TryToggleSimulation());

                workshop.EnterRecovery(CoasterWorkshopViewModel.AnchorFailedNotice);
                Assert.AreEqual(WorkshopPhase.Recovery, workshop.Phase);
                Assert.AreEqual(CoasterWorkshopViewModel.AnchorFailedNotice, workshop.Notice);
                Assert.IsFalse(workshop.TryToggleSimulation());

                workshop.EnterEditing();
                Assert.AreEqual(WorkshopPhase.Editing, workshop.Phase);
                Assert.IsTrue(workshop.Demo());
                workshop.Commit(false);
                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.AreEqual(WorkshopPhase.Simulation, workshop.Phase);
                Assert.IsNotNull(workshop.Ride);

                workshop.EnterRecovery(CoasterWorkshopViewModel.TrackingLostNotice);
                Assert.AreEqual(WorkshopPhase.Recovery, workshop.Phase);
                Assert.IsTrue(workshop.Paused);
                Assert.IsNotNull(workshop.Ride);
                workshop.StopSimulation();
                workshop.EnterEditing();
                Assert.AreEqual(WorkshopPhase.Editing, workshop.Phase);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void RecoveryKeepsTheCustomTrack()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                BuildOpenClimb(workshop.Editor);
                workshop.Commit(true);
                var saved = workshop.Editor.Export();

                workshop.EnterRecovery(CoasterWorkshopViewModel.AnchorFailedNotice);
                Assert.AreEqual(3, workshop.PointCount);
                CollectionAssert.AreEqual(saved.coordinates, workshop.Editor.Export().coordinates);

                workshop.EnterRecovery(CoasterWorkshopViewModel.RelocateNotice);
                Assert.AreEqual(3, workshop.PointCount);
                Assert.IsFalse(workshop.Editor.Closed);

                var restored = Open(path);
                Assert.AreEqual(3, restored.PointCount);
                CollectionAssert.AreEqual(saved.ids, restored.Editor.Export().ids);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void CreateMoveInsertDeleteUndoRedoAndClosureStayReversible()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                var editor = workshop.Editor;
                BuildOpenClimb(editor);
                Assert.AreEqual(3, editor.Points.Count);
                Assert.IsFalse(editor.Build().Valid);
                Assert.IsTrue(editor.Build().Issues.Any(i => i.Code == "open"));

                var beforeMove = editor.Points[1].Position;
                Assert.IsTrue(editor.Move(1, beforeMove + Vector3.UnitY), editor.Error);
                Assert.AreEqual(beforeMove + Vector3.UnitY, editor.Points[1].Position);
                Assert.IsTrue(workshop.Undo());
                Assert.AreEqual(beforeMove, editor.Points[1].Position);
                Assert.IsTrue(workshop.Redo());
                Assert.AreEqual(beforeMove + Vector3.UnitY, editor.Points[1].Position);

                Assert.IsTrue(editor.Insert(1, 0.5f), editor.Error);
                Assert.AreEqual(4, editor.Points.Count);
                Assert.IsTrue(editor.Remove(1), editor.Error);
                Assert.AreEqual(3, editor.Points.Count);

                Assert.IsTrue(editor.Add(new Vector3(20f, 6f, 8f)), editor.Error);
                Assert.IsTrue(editor.Add(new Vector3(18f, 4f, -10f)), editor.Error);
                Assert.IsTrue(editor.Add(new Vector3(4f, 3f, -18f)), editor.Error);
                Assert.IsTrue(editor.Add(new Vector3(-16f, 3f, -16f)), editor.Error);
                Assert.IsTrue(editor.Add(new Vector3(-24f, 3f, -8f)), editor.Error);
                Assert.IsTrue(workshop.ToggleClosed(), editor.Error);
                Assert.IsTrue(editor.Closed);
                Assert.IsTrue(workshop.ToggleClosed(), editor.Error);
                Assert.IsFalse(editor.Closed);
                Assert.IsTrue(workshop.Undo());
                Assert.IsTrue(editor.Closed);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void OnlyAValidCircuitCanSimulateAndWarningsStayVisible()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                Assert.IsFalse(workshop.TryToggleSimulation());
                Assert.AreEqual("Corrige el recorrido antes de simular", workshop.Notice);

                BuildOpenClimb(workshop.Editor);
                workshop.Commit(false);
                Assert.IsFalse(workshop.Editor.Build().Valid);
                Assert.IsFalse(workshop.TryToggleSimulation());
                Assert.AreEqual("Corrige el recorrido antes de simular", workshop.Notice);

                Assert.IsTrue(workshop.Demo());
                workshop.Commit(false);
                Assert.IsTrue(workshop.Editor.Build().Valid);
                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.AreEqual(WorkshopPhase.Simulation, workshop.Phase);

                workshop.StopSimulation();
                Assert.IsTrue(workshop.Editor.Move(2, new Vector3(12f, 9f, 32f)), workshop.Editor.Error);
                workshop.Commit(false);
                var invalid = workshop.Editor.Build();
                Assert.IsFalse(invalid.Valid);
                Assert.IsTrue(invalid.Issues.Any(i => i.Code == "bounds"));
                Assert.IsFalse(workshop.TryToggleSimulation());

                Assert.IsTrue(workshop.Undo());
                workshop.Commit(false);
                var warned = new TrackEditor();
                foreach (var p in new[]
                {
                    new Vector3(-25, 3, 18), new Vector3(-15, 3, 23), new Vector3(-7, 10, 16),
                    new Vector3(7, 10, -16), new Vector3(15, 3, -23), new Vector3(25, 3, -18),
                    new Vector3(30, 3, 0), new Vector3(25, 3, 18), new Vector3(15, 3, 23),
                    new Vector3(7, 3, 16), new Vector3(-7, 3, -16), new Vector3(-15, 3, -23),
                    new Vector3(-25, 3, -18)
                }) Assert.IsTrue(warned.Add(p), warned.Error);
                Assert.IsTrue(warned.Close(), warned.Error);
                var geometry = warned.Build();
                Assert.IsTrue(geometry.Valid, string.Join(", ", geometry.Issues.Select(i => i.Code)));
                Assert.IsTrue(geometry.Issues.All(i => i.Warning));
                Assert.DoesNotThrow(() => new CoasterRide(geometry));
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void PauseStopAndSpeedControlTheRide()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                Assert.IsTrue(workshop.Demo());
                workshop.Commit(false);
                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.IsFalse(workshop.Paused);
                workshop.Ride.Advance(0.4f);
                float distance = workshop.Ride.Distance;
                Assert.Greater(distance, 0f);

                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.IsTrue(workshop.Paused);
                Assert.AreEqual(WorkshopPhase.Simulation, workshop.Phase);
                workshop.CycleRate();
                Assert.AreEqual(2f, workshop.Rate);
                workshop.CycleRate();
                Assert.AreEqual(0.5f, workshop.Rate);
                workshop.CycleRate();
                Assert.AreEqual(1f, workshop.Rate);
                Assert.AreEqual(distance, workshop.Ride.Distance);

                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.IsFalse(workshop.Paused);
                workshop.StopSimulation();
                Assert.IsNull(workshop.Ride);
                Assert.AreEqual(WorkshopPhase.Editing, workshop.Phase);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void DemoAndClearNeedConfirmationBeforeReplacingACustomTrack()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                BuildOpenClimb(workshop.Editor);
                workshop.Commit(true);
                var custom = workshop.Editor.Export();

                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Demo, 1));
                CollectionAssert.AreEqual(custom.coordinates, workshop.Editor.Export().coordinates);
                Assert.AreEqual("Repite Demo para sustituir la vía · B/Esc cancela", workshop.Notice);
                workshop.CancelReplacement();
                CollectionAssert.AreEqual(custom.coordinates, workshop.Editor.Export().coordinates);

                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 2));
                CollectionAssert.AreEqual(custom.coordinates, workshop.Editor.Export().coordinates);
                Assert.IsTrue(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 2.5));
                Assert.AreEqual(0, workshop.PointCount);
                Assert.IsTrue(workshop.Undo());
                CollectionAssert.AreEqual(custom.coordinates, workshop.Editor.Export().coordinates);

                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Demo, 4));
                Assert.IsTrue(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Demo, 4.5));
                CollectionAssert.AreNotEqual(custom.coordinates, workshop.Editor.Export().coordinates);
                Assert.IsTrue(workshop.Editor.Closed);
            }
            finally { Cleanup(path); }
        }

        [Test]
        public void JsonSaveAndRestoreKeepAnOpenCustomDraft()
        {
            string path = TempPath();
            try
            {
                var workshop = Open(path);
                BuildOpenClimb(workshop.Editor);
                workshop.Commit(true);
                Assert.IsTrue(File.Exists(path), workshop.StoreError);

                var restored = Open(path);
                Assert.AreEqual(3, restored.PointCount);
                Assert.IsFalse(restored.Editor.Closed);
                CollectionAssert.AreEqual(workshop.Editor.Export().ids, restored.Editor.Export().ids);
                Assert.AreEqual(workshop.Editor.Points[1].Position, restored.Editor.Points[1].Position);
            }
            finally { Cleanup(path); }
        }
    }
}
