#if UNITY_EDITOR
using System.Collections;
using Fairground.Core.Attractions;
using Fairground.Core.Planes;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.View;
using Fairground.ViewModel;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Fairground.Tests.PlayMode.Attractions
{
    public class CoasterWorkshopTests
    {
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
            FairgroundVisit.Deliver(visit);
            yield return SceneManager.LoadSceneAsync(AttractionScenes.RollerCoaster);
            yield return null;
            var workshop = Object.FindAnyObjectByType<CoasterWorkshop>();
            Assert.IsNotNull(workshop);
            var table = GameObject.Find("Plane reference").transform;
            Assert.Less(Vector3.Distance(table.position,new Vector3(2,.8f,1)),.001f);
            var workspace = table.Find("Workspace");
            Assert.IsNotNull(workspace.Find("Tracks").GetComponent<MeshFilter>().sharedMesh);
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
            FairgroundVisit.Close();
        }
    }
}
#endif
