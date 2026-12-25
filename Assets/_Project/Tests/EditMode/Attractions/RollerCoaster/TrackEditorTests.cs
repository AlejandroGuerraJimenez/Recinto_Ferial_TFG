using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.ViewModel.Attractions.RollerCoaster;
using NUnit.Framework;

namespace Fairground.Tests.EditMode.Attractions.RollerCoaster
{
    public sealed class TrackEditorTests
    {
        static TrackEditor Demo()
        {
            var editor = new TrackEditor();
            Assert.IsTrue(editor.Demo());
            return editor;
        }

        [Test]
        public void InvalidInputAndConnectorsCannotChangeDesign()
        {
            var editor = new TrackEditor();
            Assert.IsFalse(editor.Close());
            Assert.IsFalse(editor.Remove(-1));
            Assert.IsFalse(editor.Move(0, Vector3.Zero));
            Assert.IsFalse(editor.Add(TrackEditor.Exit));
            Assert.IsFalse(editor.Add(TrackEditor.Exit + 1.99f * Vector3.UnitZ));
            Assert.IsFalse(editor.Add(new Vector3(47, 2, 0)));
            Assert.IsFalse(editor.Add(new Vector3(0, -1, 0)));
            Assert.IsFalse(editor.Add(new Vector3(0, 3, float.NaN)));
            Assert.IsFalse(editor.Add(new Vector3(0, float.PositiveInfinity, 0)));
            Assert.IsNull(editor.PreviewClose());
            Assert.IsFalse(editor.CanUndo);
            Assert.AreEqual(0, editor.Revision);
            Assert.IsTrue(editor.Add(TrackEditor.Exit + 2 * Vector3.UnitZ));
            Assert.IsFalse(editor.Build().Valid);
            Assert.IsTrue(editor.Build().Issues.Any(i => i.Code == "open"));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        public void InsertionPreservesCurveAndHistory(int segment)
        {
            var editor = Demo();
            var curve = editor.Curve(segment);
            var before = editor.Build();
            var original = editor.Export();
            const float cut = .41f;
            Assert.IsTrue(editor.Insert(segment, cut));
            Assert.IsTrue(editor.Points[segment].Explicit);
            Assert.IsFalse(editor.Move(segment, editor.Points[segment].Position));
            var inserted = editor.Export();
            var reloaded = new TrackEditor();
            Assert.IsTrue(reloaded.Load(inserted));
            Assert.IsTrue(reloaded.Build().Valid);
            // Adaptive chord sums may differ slightly after changing the subdivision tree.
            Assert.AreEqual(before.Length, reloaded.Build().Length, .001f);
            var oldRide = new CoasterRide(before);
            var newRide = new CoasterRide(reloaded.Build());
            for (int step = 0; step < 100; step++)
            {
                oldRide.Advance(.25f);
                newRide.Advance(.25f);
                Assert.Less(Vector3.Distance(oldRide.Sample.Position, newRide.Sample.Position), .01f);
            }
            for (int i = 0; i <= 100; i++)
            {
                float t = i / 100f;
                var p = t <= cut ? reloaded.Curve(segment).Position(t / cut)
                    : reloaded.Curve(segment + 1).Position((t - cut) / (1 - cut));
                Assert.Less(Vector3.Distance(curve.Position(t), p), .00003f);
            }
            Assert.IsTrue(editor.Undo());
            CollectionAssert.AreEqual(original.coordinates, editor.Export().coordinates);
            CollectionAssert.AreEqual(original.ids, editor.Export().ids);
            Assert.IsTrue(editor.Redo());
            CollectionAssert.AreEqual(inserted.coordinates, editor.Export().coordinates);
            CollectionAssert.AreEqual(inserted.ids, editor.Export().ids);
        }

        [Test]
        public void FiftyMetreStraightHasParallelRailsAndUniformTies()
        {
            var editor = new TrackEditor();
            foreach (int x in new[] { -30, -25, 25, 30 })
                Assert.IsTrue(editor.Add(new Vector3(x, 3, 20)));
            var g = editor.Build();
            var straight = g.Samples.Where(s => s.Segment == 2).ToArray();
            Assert.That(straight.Length, Is.GreaterThan(2));
            Assert.AreEqual(50, straight.Last().Position.X + 25, .001f);
            foreach (var s in straight)
            {
                Assert.IsTrue(float.IsPositiveInfinity(s.Radius));
                Assert.AreEqual(1, Vector3.Dot(s.Tangent, Vector3.UnitX), .0001f);
                Assert.AreEqual(1, Vector3.Dot(straight[0].Right, s.Right), .0001f);
            }
            var ties = g.Ties.Where(t => t.Segment == 2).ToArray();
            Assert.That(ties.Length, Is.InRange(49, 51));
            for (int i = 1; i < ties.Length; i++)
                Assert.AreEqual(1, Vector3.Distance(ties[i-1].Position, ties[i].Position), .01f);
        }

        [Test]
        public void HistoryKeepsTheLastHundredChanges()
        {
            var editor = Demo();
            var id = editor.Points[0].Id;
            for (int i = 0; i < 105; i++)
                Assert.IsTrue(editor.Move(0, new Vector3(-25, 5 + i % 2, 18)));
            for (int i = 0; i < 100; i++) Assert.IsTrue(editor.Undo());
            Assert.IsFalse(editor.CanUndo);
            Assert.AreEqual(id, editor.Points[0].Id);
            for (int i = 0; i < 100; i++) Assert.IsTrue(editor.Redo());
            Assert.IsFalse(editor.CanRedo);
            Assert.AreEqual(id, editor.Points[0].Id);
        }

        [Test]
        public void NonFiniteCoordinatesAndHandlesCannotReplaceCurrentDesign()
        {
            var editor = Demo();
            var validated = editor.Build();
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                var data = editor.Export();
                for (int i = 0; i < data.coordinates.Length; i++)
                {
                    float original = data.coordinates[i];
                    data.coordinates[i] = invalid;
                    Assert.IsFalse(editor.Load(data), $"Component {i}");
                    data.coordinates[i] = original;
                }
                Assert.IsFalse(editor.Insert(1, invalid));
                Assert.IsNull(editor.PreviewMove(1, new Vector3(invalid, 5, 0)));
                Assert.Throws<ArgumentOutOfRangeException>(() => validated.At(invalid));
                Assert.Throws<ArgumentOutOfRangeException>(() => new CoasterRide(validated).Advance(invalid));
                Assert.AreSame(validated, editor.Build());
            }
        }

        [Test]
        public void LoadedDataCannotRotateFixedConnectors()
        {
            var editor = Demo();
            Assert.IsTrue(editor.Insert(0, .5f));
            Assert.IsTrue(editor.Insert(editor.SegmentCount - 1, .5f));
            var data = editor.Export();
            Assert.IsTrue(new TrackEditor().Load(data));
            data.coordinates[6] = 1;
            Assert.IsFalse(editor.Load(data));
            data = editor.Export();
            data.coordinates[data.coordinates.Length - 4] = 1;
            Assert.IsFalse(editor.Load(data));
        }

        [Test]
        public void ValidKnotsCanOvershootBoardBetweenEndpoints()
        {
            var editor = Demo();
            Assert.IsTrue(editor.Move(2, new Vector3(12, 9, 32)));
            var g = editor.Build();
            Assert.IsFalse(g.Valid);
            Assert.IsTrue(g.Issues.Any(i => i.Code == "bounds" && i.Limit == TrackGeometry.BoardHalfDepth &&
                i.Observed > TrackGeometry.BoardHalfDepth && i.Revision == editor.Revision));
            Assert.IsTrue(editor.Undo());
            Assert.IsTrue(editor.Build().Valid);
        }

        [Test]
        public void ProfileDistinguishesUphillDownhillAndRadius()
        {
            var editor = Demo();
            Assert.IsTrue(editor.Move(3, new Vector3(25, 36, 17)));
            var g = editor.Build();
            Assert.IsFalse(g.Valid);
            Assert.IsTrue(g.Issues.Any(i => i.Code == "slope" && i.Limit == TrackGeometry.MaxUphillDegrees &&
                i.Observed > TrackGeometry.MaxUphillDegrees));
            Assert.IsTrue(g.Issues.Any(i => i.Code == "slope" && i.Limit == TrackGeometry.MaxDownhillDegrees &&
                i.Observed < TrackGeometry.MaxDownhillDegrees));

            var tight = new TrackEditor();
            foreach (var p in new[]
            {
                new Vector3(-18, 3, 8), new Vector3(0, 3, 18), new Vector3(20, 3, 18),
                new Vector3(28, 3, 0), new Vector3(20, 3, -18), new Vector3(0, 3, -18),
                new Vector3(-18, 3, -8)
            }) Assert.IsTrue(tight.Add(p));
            Assert.IsTrue(tight.Close());
            var tightGeometry = tight.Build();
            Assert.IsFalse(tightGeometry.Valid);
            Assert.IsTrue(tightGeometry.Issues.Any(i => i.Code == "radius" && i.Limit == TrackGeometry.MinRadius &&
                i.Observed < TrackGeometry.MinRadius));
        }

        [Test]
        public void ReasonableUserCircuitIsValid()
        {
            var editor = new TrackEditor();
            foreach (var p in new[]
            {
                new Vector3(-22, 3, 12), new Vector3(-8, 3, 16), new Vector3(10, 3, 16),
                new Vector3(20, 3, 8), new Vector3(20, 3, -8), new Vector3(10, 3, -16),
                new Vector3(-8, 3, -16), new Vector3(-22, 3, -12)
            }) Assert.IsTrue(editor.Add(p));
            Assert.IsTrue(editor.Close());
            var g = editor.Build();
            Assert.IsTrue(g.Valid, string.Join(", ", g.Issues.Select(i => i.Code)));
            Assert.DoesNotThrow(() => new CoasterRide(g));
        }

        [Test]
        public void DragBufferMatchesIndependentSnapshotsAcrossEdits()
        {
            var editor = Demo();
            foreach (int i in new[] { 0, 4, 8, -1 })
            {
                if (i == -1) Assert.IsTrue(editor.Reopen());
                var origin = i < 0 ? new Vector3(-28, 4, -12) : editor.Points[i].Position;
                var buffer = editor.PreviewDrag(i, origin);
                foreach (float height in new[] { 3f, 9f, 0f })
                {
                    var point = origin + Vector3.UnitY * height;
                    var fresh = i < 0 ? editor.PreviewAdd(point) : editor.PreviewMove(i, point);
                    var drag = editor.PreviewDrag(i, point);
                    Assert.AreSame(buffer, drag);
                    CollectionAssert.AreEqual(fresh.Samples, drag.Samples);
                    CollectionAssert.AreEqual(fresh.Issues, drag.Issues);
                    Assert.AreEqual(fresh.MaxSlope, drag.MaxSlope);
                    Assert.AreEqual(fresh.MaxHeight, drag.MaxHeight);
                }
            }
        }

        [Test]
        public void PreviewIsDisposableAndDragIsOneOperation()
        {
            var editor = Demo();
            var validated = editor.Build();
            var start = editor.Points[2];
            for (int i = 1; i <= 10; i++)
            {
                var preview = editor.PreviewMove(2, start.Position + i * Vector3.UnitY);
                Assert.IsFalse(preview.Valid);
                Assert.AreSame(validated, editor.Build());
            }
            Assert.IsTrue(editor.Move(2, start.Position + Vector3.UnitY));
            Assert.AreEqual(start.Id, editor.Points[2].Id);
            Assert.IsTrue(editor.Undo());
            Assert.AreEqual(start.Position, editor.Points[2].Position);
            Assert.Greater(editor.Build().Revision, validated.Revision);
            Assert.IsTrue(editor.Remove(2));
            Assert.IsFalse(editor.CanRedo);
            Assert.IsTrue(editor.Reopen());
            Assert.IsFalse(editor.Closed);
            Assert.IsTrue(editor.Close());
            Assert.IsTrue(editor.Clear());
            Assert.IsTrue(editor.Undo());
            Assert.IsTrue(editor.Closed);
            Assert.AreEqual(8, editor.Points.Count);
        }

        [Test]
        public void DataRoundTripsAndInvalidLoadsAreAtomic()
        {
            var editor = Demo();
            Assert.IsTrue(editor.Insert(1, .5f));
            var copy = new TrackEditor();
            var data = editor.Export();
            Assert.IsTrue(copy.Load(data));
            CollectionAssert.AreEqual(data.coordinates, copy.Export().coordinates);
            CollectionAssert.AreEqual(data.pinned, copy.Export().pinned);
            var geometry = copy.Build();
            data.coordinates[9] = float.NaN;
            Assert.IsFalse(copy.Load(data));
            data = editor.Export();
            data.ids[1] = data.ids[2];
            Assert.IsFalse(copy.Load(data));
            data = editor.Export();
            data.version++;
            Assert.IsFalse(copy.Load(data));
            Assert.AreSame(geometry, copy.Build());
        }

        [Test]
        public void DemoHasContinuousFramesAndOneStation()
        {
            var g = Demo().Build();
            Assert.IsTrue(g.Valid, string.Join(", ", g.Issues.Select(i => i.Code)));
            Assert.AreEqual(12, g.Length - g.EditableLength, .001f);
            Assert.AreEqual(TrackEditor.Entry, g.At(g.EditableLength).Position);
            Assert.AreEqual(TrackEditor.Exit, g.At(g.Length).Position);
            Assert.Less(Vector3.Distance(Vector3.UnitX, g.At(g.EditableLength).Right), .0001f);
            for (int i = 1; i < g.Samples.Count; i++)
            {
                var a = g.Samples[i-1];
                var b = g.Samples[i];
                Assert.Greater(b.Distance, a.Distance);
                Assert.Greater(Vector3.Dot(a.Up, b.Up), .99f);
                Assert.AreEqual(0, Vector3.Dot(b.Right, b.Tangent), .0001f);
                Assert.AreEqual(1.2f, (1.2f * b.Right).Length(), .0001f);
            }
            Assert.Greater(g.Ties.Count, 0);
            Assert.IsTrue(g.Ties.All(t => t.Distance < g.EditableLength));
            float previous = 0;
            foreach (var support in g.Supports)
            {
                Assert.Greater(support.Position.Y, 1.45f);
                Assert.LessOrEqual(support.Distance - previous, 8.001f);
                previous = support.Distance;
            }
            Assert.LessOrEqual(g.EditableLength - previous, 8.001f);
        }

        [TestCase(3, true)]
        [TestCase(10, false)]
        public void CrossingTestsActualHeight(int height, bool blocked)
        {
            var editor = new TrackEditor();
            var eight = new[]
            {
                new Vector3(-25, 3, 18), new Vector3(-15, 3, 23), new Vector3(-7, height, 16),
                new Vector3(7, height, -16), new Vector3(15, 3, -23), new Vector3(25, 3, -18),
                new Vector3(30, 3, 0), new Vector3(25, 3, 18), new Vector3(15, 3, 23),
                new Vector3(7, 3, 16), new Vector3(-7, 3, -16), new Vector3(-15, 3, -23),
                new Vector3(-25, 3, -18)
            };
            foreach (var p in eight) Assert.IsTrue(editor.Add(p));
            Assert.IsTrue(editor.Close());
            var g = editor.Build();
            Assert.AreEqual(blocked, g.Issues.Any(i => i.Code == "crossing"));
            Assert.AreEqual(!blocked, g.Valid);
            if (!blocked) Assert.IsTrue(g.Issues.All(i => i.Warning));
        }

        [Test]
        public void InterpolatedLimitsBlockPlayback()
        {
            var editor = new TrackEditor();
            editor.Add(new Vector3(-30, 20, 10));
            editor.Add(new Vector3(-28, 0, 10));
            var g = editor.Build();
            Assert.IsTrue(g.Issues.Any(i => i.Code == "clearance"));
            Assert.IsTrue(g.Issues.Any(i => i.Code == "slope"));
            Assert.IsTrue(g.Issues.Any(i => i.Code == "radius"));
            Assert.Throws<ArgumentException>(() => new CoasterRide(g));
        }

        [Test]
        public void RideUsesValidatedSnapshotAndBrakesInStation()
        {
            var editor = Demo();
            var g = editor.Build();
            Assert.Throws<ArgumentException>(() => new CoasterRide(g, speed: 20));
            var ride = new CoasterRide(g);
            var fine = new CoasterRide(g);
            editor.Clear();
            ride.Advance(10);
            for (int i = 0; i < 1000; i++) fine.Advance(.01f);
            Assert.AreEqual(ride.Distance, fine.Distance, .0001f);
            Assert.AreEqual(8, ride.Speed);
            ride.Advance(100);
            Assert.IsTrue(ride.Finished);
            Assert.AreEqual(g.Length, ride.Distance);
            Assert.AreEqual(0, ride.Speed);
            Assert.AreEqual(TrackEditor.Exit, ride.Sample.Position);
            ride.Reset();
            Assert.AreEqual(0, ride.Distance);
            Assert.IsFalse(ride.Finished);
        }

        [Test]
        public void WorkshopViewModelKeepsEditorRulesAndSimulationGate()
        {
            string path = Path.Combine(Path.GetTempPath(), "coaster-vm-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new TrackStore(path, data => UnityEngine.JsonUtility.ToJson(data), text => UnityEngine.JsonUtility.FromJson<TrackData>(text));
                var workshop = new CoasterWorkshopViewModel(store);
                Assert.IsFalse(workshop.TryToggleSimulation());
                Assert.AreEqual("Corrige el recorrido antes de simular", workshop.Notice);
                Assert.IsTrue(workshop.Demo());
                var previous = workshop.Editor.Export().coordinates;
                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 1));
                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 1.1));
                workshop.CancelReplacement();
                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 2));
                Assert.IsTrue(workshop.ExpireReplacement(9));
                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Demo, 10));
                Assert.IsFalse(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 11));
                CollectionAssert.AreEqual(previous, workshop.Editor.Export().coordinates);
                Assert.IsTrue(workshop.RequestReplacement(CoasterWorkshopViewModel.Replacement.Clear, 12));
                Assert.AreEqual(0, workshop.Editor.Points.Count);
                Assert.IsTrue(workshop.Undo());
                CollectionAssert.AreEqual(previous, workshop.Editor.Export().coordinates);
                Assert.IsTrue(workshop.Editor.Build().Valid);
                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.IsNotNull(workshop.Ride);
                Assert.IsFalse(workshop.Paused);
                Assert.IsTrue(workshop.TryToggleSimulation());
                Assert.IsTrue(workshop.Paused);
                workshop.CycleRate();
                Assert.AreEqual(2f, workshop.Rate);
                workshop.StopSimulation();
                Assert.IsNull(workshop.Ride);
                Assert.IsTrue(workshop.Undo());
                Assert.IsFalse(workshop.Editor.Closed);
                workshop.Commit(true);
                Assert.IsTrue(File.Exists(path));
                var reloaded = new CoasterWorkshopViewModel(
                    new TrackStore(path, data => UnityEngine.JsonUtility.ToJson(data), text => UnityEngine.JsonUtility.FromJson<TrackData>(text)));
                CollectionAssert.AreEqual(workshop.Editor.Export().coordinates, reloaded.Editor.Export().coordinates);
            }
            finally
            {
                foreach (var suffix in new[] { "", ".bak", ".tmp", ".recovered", ".recovered.bak", ".recovered.tmp" })
                    File.Delete(path + suffix);
            }
        }
    }
}
