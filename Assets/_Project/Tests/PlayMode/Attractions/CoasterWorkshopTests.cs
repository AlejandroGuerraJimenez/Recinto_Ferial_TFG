#if UNITY_EDITOR
using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.Tests.PlayMode.Support;
using Fairground.View;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.RollerCoaster;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public class CoasterWorkshopTests
    {
        readonly ProgressSaveGuard _save = new ProgressSaveGuard();

        [SetUp]
        public void SetUp() => _save.Capture();

        [TearDown]
        public void TearDown() => _save.Restore();

        [UnityTest]
        public IEnumerator DemoBuildsStableMeshWithImportedModules()
        {
            var design = new TrackEditor();
            Assert.IsTrue(design.Demo());
            var geometry = design.Build();
            Assert.IsTrue(geometry.Valid);
            foreach (string part in new[] {"SupportBase","SupportColumn","SupportHead","CrossTie"})
            {
                var asset = Resources.Load<GameObject>("Models/RollerCoaster/"+part);
                Assert.IsNotNull(asset,part);
                var source = asset.GetComponentInChildren<MeshFilter>().sharedMesh;
                Assert.IsTrue(source.isReadable,part);
                if (part=="CrossTie") Assert.AreEqual(1.44f,source.bounds.size.x,.03f);
            }
            var root = new GameObject("Test track");
            try
            {
                var view = root.AddComponent<TrackMeshView>();
                view.Rebuild(geometry,false);
                var mesh = root.GetComponent<MeshFilter>().sharedMesh;
                int count = mesh.vertexCount;
                Assert.Greater(mesh.GetIndexCount(2),0);
                Assert.Less(mesh.bounds.size.x,92);
                Assert.Greater(mesh.bounds.size.x,58);
                view.Rebuild(geometry,true);
                Assert.Less(mesh.vertexCount,count);
                int[] previewIndices = mesh.GetTriangles(0);
                Assert.Greater(previewIndices.Length, 0);
                Assert.IsTrue(System.Array.TrueForAll(previewIndices, i => i >= 0 && i < mesh.vertexCount));
                view.Rebuild(geometry,true);
                CollectionAssert.AreEqual(previewIndices, mesh.GetTriangles(0));
                view.Rebuild(geometry,false);
                Assert.AreEqual(count,mesh.vertexCount);
            }
            finally { Object.Destroy(root); }
            yield return null;
        }

        [UnityTest]
        public IEnumerator ReusesSelectedTableAndReturnsWithOriginalVisit()
        {
            var visit = new FairgroundVisitState();
            var outline = new[] {new PlanePoint(-.6f,-.5f), new PlanePoint(.6f,-.5f),
                new PlanePoint(.6f,.5f), new PlanePoint(-.6f,.5f)};
            visit.Remember(new DetectedPlane("workshop-test",new PlanePose(2,.8f,1,0,0,0,1),
                outline,PlaneSemanticClassification.Table,PlaneAlignmentKind.HorizontalUp));
            visit.Progress.RecordMatch(AttractionId.BalloonThrow, AttractionDifficulty.Easy, true, 4);
            FairgroundProgressStore.Save(visit.Progress);
            FairgroundVisit.Deliver(visit);
            yield return SceneManager.LoadSceneAsync(AttractionScenes.RollerCoaster);
            yield return null;
            var workshop = Object.FindAnyObjectByType<CoasterWorkshop>();
            Assert.IsNotNull(workshop);
            Assert.IsTrue(workshop.WorkshopReady);
            Assert.AreEqual(WorkshopPhase.Editing, workshop.Session.Phase);
            var table = GameObject.Find("Plane reference").transform;
            Assert.Less(Vector3.Distance(table.position,new Vector3(2,.8f,1)),.001f);
            var solid = table.Find("TableSolid");
            Assert.IsNotNull(solid, "J05 table collider must stay on the workshop table.");
            var box = solid.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            var workspace = table.Find("Workspace");
            Assert.IsNotNull(workspace.Find("Tracks").GetComponent<MeshFilter>().sharedMesh);
            float tableTop = solid.TransformPoint(box.center + Vector3.up * box.size.y * 0.5f).y;
            float handleY = workspace.TransformPoint(new Vector3(-0.30f, 0.03f, 0.06f)).y;
            Assert.Greater(handleY, tableTop, "The table collider must stay below the station handles.");
            var initial = workspace.localPosition;
            workspace.localPosition += Vector3.forward;
            workshop.SendMessage("Center");
            Assert.AreEqual(initial,workspace.localPosition);
            workshop.SendMessage("Exit");
            for (int i=0;i<300 && SceneManager.GetActiveScene().name!="Fairground";i++) yield return null;
            yield return null;
            Assert.AreEqual("Fairground",SceneManager.GetActiveScene().name);
            Assert.IsTrue(FairgroundVisit.TryReceive(out var restored));
            Assert.AreSame(visit,restored);
            Assert.AreEqual("workshop-test",restored.SelectedPlane.Value.Id);
            Assert.IsTrue(restored.Progress.IsHardUnlocked(AttractionId.BalloonThrow));
            FairgroundVisit.Close();
        }

        [UnityTest]
        public IEnumerator RelocateKeepsTheTrackAndAsksForANewSurface()
        {
            var visit = new FairgroundVisitState();
            var outline = new[] {new PlanePoint(-.6f,-.5f), new PlanePoint(.6f,-.5f),
                new PlanePoint(.6f,.5f), new PlanePoint(-.6f,.5f)};
            visit.Remember(new DetectedPlane("workshop-relocate",new PlanePose(1.5f,.8f,.4f,0,0,0,1),
                outline,PlaneSemanticClassification.Table,PlaneAlignmentKind.HorizontalUp));
            FairgroundVisit.Deliver(visit);
            yield return SceneManager.LoadSceneAsync(AttractionScenes.RollerCoaster);
            yield return null;
            var workshop = Object.FindAnyObjectByType<CoasterWorkshop>();
            Assert.IsNotNull(workshop);
            Assert.IsTrue(workshop.WorkshopReady);
            int points = workshop.Session.PointCount;
            var ids = workshop.Session.Editor.Export().ids;
            workshop.SendMessage("Relocate");
            yield return null;
            Assert.IsFalse(workshop.WorkshopReady);
            Assert.AreEqual(WorkshopPhase.Recovery, workshop.Session.Phase);
            Assert.AreEqual(CoasterWorkshopViewModel.RelocateNotice, workshop.Session.Notice);
            Assert.AreEqual(points, workshop.Session.PointCount);
            CollectionAssert.AreEqual(ids, workshop.Session.Editor.Export().ids);
            Assert.IsNull(GameObject.Find("Plane reference"));
            FairgroundVisit.Close();
        }
    }
}
#endif
