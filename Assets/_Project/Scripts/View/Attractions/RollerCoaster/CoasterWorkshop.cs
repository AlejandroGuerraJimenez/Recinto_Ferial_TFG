using System.Collections.Generic;
using System.IO;
using System.Threading;
using Fairground.Core.Planes;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.View.Attractions;
using Fairground.View.Attractions.Rendering;
using Fairground.ViewModel;
using Fairground.ViewModel.Attractions.RollerCoaster;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using static Fairground.View.TrackMeshView;

namespace Fairground.View
{
    [DefaultExecutionOrder(80)]
    public sealed partial class CoasterWorkshop : MonoBehaviour
    {
        [SerializeField] PlaneSelectionView planeSelection;
        CoasterWorkshopViewModel session;
        readonly List<Transform> handles = new();
        FairgroundVisitState visit;
        ARAnchor anchor;
        Transform table, workspace, car, pointer, issueMarker;
        TrackMeshView track;
        TextMeshPro status;
        readonly TextMeshPro[] buttonLabels = new TextMeshPro[12];
        bool ready;
        float startTime, lostSince;
        static readonly Color Ink = new(.04f,.09f,.16f), Cyan = new(.04f,.85f,.95f), Gold = new(1,.67f,.06f);

        TrackEditor editor => session.Editor;
        TrackStore store => session.Store;
        CoasterRide ride { get => session.Ride; set => session.Ride = value; }
        bool paused { get => session.Paused; set => session.Paused = value; }
        int issue { get => session.Issue; set => session.Issue = value; }
        float rate { get => session.Rate; set => session.Rate = value; }
        string notice { get => session.Notice; set => session.Notice = value; }
        internal CoasterWorkshopViewModel Session => session;
        internal bool WorkshopReady => ready;

        async Awaitable Start()
        {
            desktop = WorkshopAnchor.Desktop;
            session = new CoasterWorkshopViewModel(new TrackStore(Path.Combine(Application.persistentDataPath,"coaster.json"),
                d => JsonUtility.ToJson(d), s => JsonUtility.FromJson<TrackData>(s)));
            if (!FairgroundVisit.TryReceive(out visit)) visit = new FairgroundVisitState();
            if (!planeSelection)
            {
                Debug.LogWarning("[Workshop] CoasterWorkshop is missing the serialized PlaneSelectionView.");
                return;
            }
            planeSelection.PlaneSelected += Manual;
            if (!visit.SelectedPlane.HasValue)
            {
                RecoverPlacement(CoasterWorkshopViewModel.MissingSurfaceNotice, false);
                return;
            }
            var plane = visit.SelectedPlane.Value;
            if (desktop) { Place(plane); return; }
            session.BeginWaitingForAnchor();
            Present(session.Notice, 5f);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
            timeout.CancelAfter(5000);
            var loaded = await WorkshopAnchor.Load(visit,timeout.Token);
            if (!this || ready) return;
            if (CoasterWorkshopViewModel.ResolveAnchor(false, true, loaded) == WorkshopAnchorOutcome.AnchorPose)
            {
                anchor = loaded;
                Place(WorkshopAnchor.At(plane,WorkshopAnchor.Resolve(anchor,visit)));
                Present(CoasterWorkshopViewModel.AnchorRecoveredNotice, 2f);
                return;
            }

            RecoverPlacement(CoasterWorkshopViewModel.AnchorFailedNotice, false);
        }

        void OnDestroy()
        {
            if (planeSelection) planeSelection.PlaneSelected -= Manual;
        }

        void Manual(DetectedPlane plane)
        {
            anchor = null;
            Place(plane);
        }

        void Place(DetectedPlane plane)
        {
            var bounds = WorkshopAnchor.BoundsOf(plane);
            var pose = WorkshopAnchor.PoseOf(plane);
            var width = Mathf.Min(1, .9f*Mathf.Min(bounds.size.x,bounds.size.z/.8f));
            while (width>=.25f && !Fits(plane,bounds.center,width)) width *= .9f;
            if (width<.25f)
            {
                RecoverPlacement(CoasterWorkshopViewModel.TableTooSmallNotice, false);
                Invoke(nameof(Relocate),.55f);
                return;
            }
            planeSelection.ShowWorkshop(true);
            var basis = new GameObject("Plane reference").transform;
            basis.SetPositionAndRotation(pose.position+pose.rotation*bounds.center,pose.rotation);
            if (anchor) basis.SetParent(anchor.transform,true);
            table = basis;
            bool floor = plane.Classification == PlaneSemanticClassification.Floor;
            if (floor) table.position += Vector3.up*.76f;
            table.localScale = Vector3.one*width;
            if (desktop)
            {
                var cam = Camera.main;
                if (cam)
                {
                    cam.transform.position = table.TransformPoint(new Vector3(0,1.05f,-.89f));
                    cam.transform.LookAt(table.TransformPoint(Vector3.up*.10f),table.up);
                }
            }
            BuildTable(floor);
            AttractionPhysicsLayers.ApplySceneMatrix();
            AttractionCollider.SolidBox(table, "TableSolid", new Vector3(0f, 0.03f, 0f), new Vector3(1.05f, 0.08f, 0.85f));
            ready = true;
            startTime = Time.unscaledTime;
            UpdateDesign(false);
            session.EnterEditing();
        }

        static bool Fits(DetectedPlane plane,Vector3 c,float width)
        {
            // Exclude notches that cut into the rectangle, even when all corners lie inside.
            var rect = new Rect(-width/2,-width*.4f,width,width*.8f);
            var boundary = plane.Boundary;
            bool inside = false;
            for (int i=0;i<boundary.Count;i++)
            {
                var a = boundary[i]; var b = boundary[(i+1)%boundary.Count];
                Vector2 p = new(a.X-c.x,a.Y-c.z), q = new(b.X-c.x,b.Y-c.z);
                if (rect.Contains(p)) return false;
                if ((p.y>0)!=(q.y>0) && p.x-p.y*(q.x-p.x)/(q.y-p.y)>0) inside = !inside;
                for (int k=0;k<4;k++)
                {
                    var r = k==0 ? rect.min : k==1 ? new Vector2(rect.xMax,rect.yMin) :
                        k==2 ? rect.max : new Vector2(rect.xMin,rect.yMax);
                    var edge = k==0 ? Vector2.right*width : k==1 ? Vector2.up*rect.height :
                        k==2 ? Vector2.left*width : Vector2.down*rect.height;
                    if (Mathf.Abs(Cross(q-p,edge))<1e-8f) continue;
                    float t = Cross(r-p,edge)/Cross(q-p,edge), u = Cross(r-p,q-p)/Cross(q-p,edge);
                    if (t>=0 && t<=1 && u>=0 && u<=1) return false;
                }
            }
            return inside;
        }

        static float Cross(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;

        void Relocate()
        {
            CancelGesture();
            ready = false;
            paused = true;
            lostSince = 0;
            session.EnterRecovery(CoasterWorkshopViewModel.RelocateNotice);
            Present(session.Notice);
            if (table) Destroy(table.gameObject);
            handles.Clear();
            planeSelection.ShowWorkshop(false);
            planeSelection.RestartSelection();
        }

        void RecoverPlacement(string message, bool restartSelection)
        {
            CancelGesture();
            ready = false;
            paused = true;
            lostSince = 0;
            session.EnterRecovery(message);
            Present(session.Notice);
            if (table) Destroy(table.gameObject);
            handles.Clear();
            if (!planeSelection) return;
            planeSelection.ShowWorkshop(false);
            if (restartSelection) planeSelection.RestartSelection();
        }

        static void Present(string message, float seconds = 8f)
        {
            if (!string.IsNullOrEmpty(message))
                PlaneDetectionStatusView.Transition(message, seconds);
        }

        void RequestExit()
        {
            ExitPrompt.ToggleLeave(visit);
        }

        void Exit()
        {
            visit.ReturningFromWorkshop = true;
            AttractionExit.ReturnToFairground(visit);
        }

        static Transform Child(Transform parent,string name,Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false); t.localPosition = position;
            return t;
        }

        static Transform Part(Transform parent,Vector3 position,Vector3 scale,Color color,
            PrimitiveType shape=PrimitiveType.Cube)
        {
            var obj = GameObject.CreatePrimitive(shape);
            Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = position; obj.transform.localScale = scale;
            PrimitiveMaterialApplier.Apply(obj,color);
            return obj.transform;
        }

        static Transform Model(Transform parent,string name,Vector3 pos,Vector3 fallback,Color color)
        {
            var src = Resources.Load<GameObject>("Models/RollerCoaster/"+name);
            if (!src) return Part(parent,pos+Vector3.up*fallback.y*.5f,fallback,color);
            var t = Instantiate(src,parent,false).transform;
            t.localPosition = pos;
            foreach (var renderer in t.GetComponentsInChildren<Renderer>())
            {
                var mats = renderer.sharedMaterials;
                for (int i=0;i<mats.Length;i++)
                {
                    var key = mats[i] ? mats[i].name.ToLowerInvariant() : "";
                    var tint = key.Contains("cyan") ? Cyan : key.Contains("yellow") ? Gold :
                        key.Contains("red") ? Color.red : key.Contains("steel") ? Color.gray :
                        key.Contains("body") ? new Color(.82f,.86f,.91f) :
                        key.Contains("hardware") || key.Contains("gunmetal") ? Ink : color;
                    mats[i] = PrimitiveMaterialApplier.Shared(tint);
                }
                renderer.sharedMaterials = mats;
            }
            return t;
        }

        TextMeshPro Label(string text,Vector3 pos,float width,float height)
        {
            var t = Child(table,"Label",pos);
            t.localRotation = Quaternion.Euler(90,0,0);
            var label = t.gameObject.AddComponent<TextMeshPro>();
            label.font = TmpFontResolver.Font();
            label.rectTransform.sizeDelta = new Vector2(width,height);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = .055f; label.fontSizeMax = .17f;
            label.text = text;
            return label;
        }

        void BuildTable(bool floor)
        {
            Model(table,"Table",Vector3.zero,new Vector3(1,.06f,.8f),Ink);
            if (floor)
            {
                var pedestal = Model(table,"Pedestal",Vector3.down*.76f,new Vector3(.38f,.76f,.32f),Ink);
                var scale = pedestal.localScale;
                scale.y /= table.localScale.x;
                pedestal.localScale = scale;
                pedestal.localPosition /= table.localScale.x;
            }
            workspace = Child(table,"Workspace",Vector3.zero);
            Center();
            Part(workspace,Vector3.down*.1f,new Vector3(92,.2f,64),Ink);
            for (int j=-45;j<=45;j+=5)
            {
                var tint = new Color(.14f,.29f,.37f);
                Part(workspace,new Vector3(j,.01f,0),new Vector3(.07f,.02f,64),tint);
                if (Mathf.Abs(j)<=30) Part(workspace,new Vector3(0,.01f,j),new Vector3(92,.02f,.07f),tint);
            }
            Model(workspace,"Station",new Vector3(-30,3,0),new Vector3(5,.25f,12),Gold);
            car = Model(workspace,"Vehicle",Vector3.zero,new Vector3(2,1.5f,3),Gold);
            track = Child(workspace,"Tracks",Vector3.zero).gameObject.AddComponent<TrackMeshView>();
            pointer = Part(workspace,Vector3.zero,Vector3.one,Cyan,PrimitiveType.Sphere);
            issueMarker = Part(workspace,Vector3.zero,Vector3.one*2,Color.red,PrimitiveType.Sphere);
            for (int i=0;i<Actions.Length;i++)
            {
                var p = ButtonPosition(i);
                Part(table,p,new Vector3(.152f,.01f,.056f),i==0 ? new Color(.02f,.44f,.35f) : Ink);
                buttonLabels[i] = Label(Actions[i],p+Vector3.up*.006f,.148f,.048f);
            }
            Part(table,new Vector3(0,.093f,.376f),new Vector3(.95f,.012f,.058f),Ink);
            status = Label("",new Vector3(0,.101f,.376f),.93f,.054f);
        }

        void Center()
        {
            workspace.localPosition = new Vector3(0,.073f,.04f);
            workspace.localScale = Vector3.one*.01f;
            workspace.localRotation = Quaternion.identity;
        }

        void UpdateDesign(bool save=true)
        {
            var geometry = session.Commit(save);
            car.gameObject.SetActive(false);
            track.Rebuild(geometry,false);
            for (int i=0;i<editor.Points.Count+2;i++)
            {
                if (handles.Count<=i) handles.Add(Part(workspace,Vector3.zero,Vector3.one,
                    i<2 ? Gold : Color.white,PrimitiveType.Sphere));
                handles[i].localPosition = U(i==0 ? TrackEditor.Exit : i==1 ? TrackEditor.Entry : editor.Points[i-2].Position);
            }
            RefreshStatus();
        }

        void RefreshStatus()
        {
            var g = editor.Build();
            string info = g.Valid ? "Listo para simular" : "";
            issueMarker.gameObject.SetActive(g.Issues.Count>0 && ride==null);
            if (g.Issues.Count>0)
            {
                var d = g.Issues[issue%g.Issues.Count];
                issueMarker.localPosition = U(d.Position);
                string warning = $"{issue+1}/{g.Issues.Count}  {d.Message}";
                info = g.Valid ? "Listo para simular · " + warning : warning;
            }
            if (ride!=null) info = $"{ride.Speed:0.0} m/s   ×{rate}   {(paused ? "Pausa" : ride.Finished ? "Fin" : "Simulación")}";
            status.text = $"{g.Length:0.0} m   |   H {g.MaxHeight:0.0} m   |   {editor.Points.Count} pts   |   "+(string.IsNullOrEmpty(notice)?info:notice);
            PaintButtons();
        }

        void PaintButtons()
        {
            if (buttonLabels[0] != null)
                buttonLabels[0].text = ride == null ? "Simular" : paused ? "Reanudar" : "Pausa";
            if (buttonLabels[2] != null)
                buttonLabels[2].text = "×" + rate.ToString("0.#");
            if (buttonLabels[3] != null)
                buttonLabels[3].text = editor.Closed ? "Abrir" : "Cerrar";
        }
    }
}
