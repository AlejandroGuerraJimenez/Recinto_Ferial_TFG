using Fairground.Model.Attractions.RollerCoaster;
using Fairground.ViewModel.Attractions.RollerCoaster;
using Replacement = Fairground.ViewModel.Attractions.RollerCoaster.CoasterWorkshopViewModel.Replacement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARSubsystems;
using XR = UnityEngine.XR;
using V = System.Numerics.Vector3;
using static Fairground.View.TrackMeshView;

namespace Fairground.View
{
    public sealed partial class CoasterWorkshop
    {
        static readonly string[] Actions = {"Simular / pausa","Detener","× Velocidad","Cerrar / abrir","Avisos","Salir",
            "Deshacer","Rehacer","Centrar","Reubicar","Demo","Limpiar"};
        static Vector3 ButtonPosition(int i) => new((i%6-2.5f)*.158f,.112f,-.308f-.062f*(i/6));
        readonly RightControllerAim aim = new(null);
        bool? lastPointerRight;
        bool waitForRelease;
        bool desktop, prevTrigger, prevGrip, prevA, prevB, prevX, prevStick, precision;
        int grab=-1, deleting=-1, hands;
        float hold, altitude=3, adjust, turnCooldown;
        Vector3 lastLeft,lastRight,grabPoint,dragAt,previewAt;
        bool previewing;
        Ray ray;
        Transform panelCursor;
        static V N(Vector3 p) => new(p.x,p.y,p.z);
        static bool Press(bool down,ref bool previous)
        {
            bool pressed = down && !previous;
            previous = down;
            return pressed;
        }

        void CancelGesture()
        {
            grab = deleting = -1;
            hands = 0;
            hold = 0;
            if (previewing && track) track.Rebuild(editor.Build(),false);
            previewing = false;
            if (pointer) pointer.gameObject.SetActive(false);
            if (status) RefreshStatus();
        }

        void Commit(bool changed)
        {
            session.CancelReplacement();
            CancelGesture();
            if (changed) UpdateDesign();
            else { notice = editor.Error; RefreshStatus(); }
        }

        void Action(int i)
        {
            CancelGesture();
            if (i == 10 || i == 11)
            {
                if (session.RequestReplacement(i == 10 ? Replacement.Demo : Replacement.Clear, Time.unscaledTimeAsDouble))
                    Commit(true);
                else RefreshStatus();
                return;
            }
            session.CancelReplacement();
            notice = "";
            switch (i)
            {
                case 0:
                    if (!session.TryToggleSimulation()) break;
                    if (!paused) FairFeedback.Play(FairCue.Rail);
                    car.gameObject.SetActive(true);
                    break;
                case 1: session.StopSimulation(); car.gameObject.SetActive(false); break;
                case 2: session.CycleRate(); break;
                case 3: Commit(session.ToggleClosed()); return;
                case 4: session.NextIssue(); break;
                case 5: RequestExit(); return;
                case 6: Commit(session.Undo()); return;
                case 7: Commit(session.Redo()); return;
                case 8: Center(); break;
                case 9: Relocate(); return;
            }
            RefreshStatus();
        }

        void Update()
        {
            if (ExitPrompt.BlocksPlay)
            {
                waitForRelease = true;
                if (ready && session.Pending.HasValue)
                {
                    session.CancelReplacement();
                    RefreshStatus();
                }
                if (ready && (grab >= 0 || previewing || hands > 0))
                    CancelGesture();
                return;
            }
            var kb = Keyboard.current;
            if (kb!=null && kb.backspaceKey.wasPressedThisFrame) { RequestExit(); return; }
            var left = XR.InputDevices.GetDeviceAtXRNode(XR.XRNode.LeftHand);
            var right = XR.InputDevices.GetDeviceAtXRNode(XR.XRNode.RightHand);
            if (!ready)
            {
                if (QuestSelect.MenuHeld(false) || Press(QuestSelect.SecondaryHeld(true),ref prevB)) Exit();
                return;
            }
            if (!table || anchor && anchor.trackingState!=TrackingState.Tracking)
            {
                session.CancelReplacement();
                if (lostSince==0)
                {
                    CancelGesture();
                    lostSince=Time.unscaledTime;
                    paused=true;
                    session.EnterRecovery(CoasterWorkshopViewModel.TrackingLostNotice);
                    Present(session.Notice, 4.5f);
                }
                if (table) table.gameObject.SetActive(false);
                if (Time.unscaledTime-lostSince>4) Relocate();
                return;
            }
            if (lostSince>0)
            {
                table.gameObject.SetActive(true);
                lostSince=0;
                session.EnterEditing();
            }
            if (session.ExpireReplacement(Time.unscaledTimeAsDouble)) RefreshStatus();
            if (Time.unscaledTime-startTime<.55f) return;
            if (ride!=null)
            {
                if (!paused) ride.Advance(Time.deltaTime*rate);
                var s = ride.Sample;
                car.localPosition = U(s.Position);
                car.localRotation = Quaternion.LookRotation(U(s.Tangent),U(s.Up));
                if (Time.frameCount%6==0) RefreshStatus();
            }
            for (int i=0;i<handles.Count;i++)
            {
                bool show = ride==null && i<editor.Points.Count+2;
                handles[i].gameObject.SetActive(show);
                if (!show) continue;
                if (i>=2 && i!=grab+2) handles[i].localPosition = U(editor.Points[i-2].Position);
                handles[i].localScale = Vector3.one*Mathf.Clamp(.019f/workspace.lossyScale.x,.6f,3);
            }
            if (desktop) DesktopInput(kb);
            else TouchInput(left,right);
        }

        int PanelButton()
        {
            if (!panelCursor)
                panelCursor=Part(table,Vector3.zero,Vector3.one*.011f,Gold,PrimitiveType.Sphere);
            panelCursor.gameObject.SetActive(false);
            var plane = new Plane(table.up,table.TransformPoint(ButtonPosition(0)));
            if (!plane.Raycast(ray,out float d)) return -1;
            var point = table.InverseTransformPoint(ray.GetPoint(d));
            for (int i=0;i<Actions.Length;i++)
            {
                var delta = point-ButtonPosition(i);
                if (Mathf.Abs(delta.x)<.076f && Mathf.Abs(delta.z)<.028f)
                {
                    panelCursor.localPosition=point+Vector3.up*.013f;
                    panelCursor.gameObject.SetActive(true);
                    return i;
                }
            }
            return -1;
        }

        void DesktopInput(Keyboard k)
        {
            var m = Mouse.current;
            if (m==null || k==null || !Camera.main) return;
            ray = Camera.main.ScreenPointToRay(m.position.ReadValue());
            if (k.escapeKey.wasPressedThisFrame) { session.CancelReplacement(); CancelGesture(); return; }
            if (k.ctrlKey.isPressed && k.zKey.wasPressedThisFrame) { Action(6); return; }
            if (k.ctrlKey.isPressed && k.yKey.wasPressedThisFrame) { Action(7); return; }
            if (k.spaceKey.wasPressedThisFrame) { Action(0); return; }
            float wheel = Mathf.Sign(m.scroll.ReadValue().y);
            if (m.scroll.ReadValue().y==0) wheel=0;
            if (k.ctrlKey.isPressed && wheel!=0) Zoom(Mathf.Pow(1.12f,wheel));
            else if (grab>=0) adjust+=wheel;
            else altitude=Mathf.Clamp(altitude+wheel,1.5f,40);
            var delta = m.delta.ReadValue();
            if (m.rightButton.isPressed) workspace.Rotate(0,delta.x*.4f,0);
            if (m.middleButton.isPressed) workspace.localPosition+=new Vector3(delta.x,0,delta.y)*.001f;
            bool click=m.leftButton.wasPressedThisFrame;
            int panel=PanelButton();
            if (grab<0 && panel>=0) { if (click) Action(panel); else if (previewing) CancelGesture(); return; }
            if (ride!=null) return;
            var level = grab>=0 ? grabPoint.y : altitude;
            var plane=new Plane(workspace.up,workspace.TransformPoint(Vector3.up*level));
            if (!plane.Raycast(ray,out var distance)) return;
            var cursor = workspace.InverseTransformPoint(ray.GetPoint(distance));
            int nearest = Nearest(cursor,true);
            if (k.deleteKey.wasPressedThisFrame && nearest>=0) { Commit(editor.Remove(nearest)); return; }
            if (k.iKey.wasPressedThisFrame) { Insert(cursor); return; }
            if (click && nearest>=0)
            {
                cursor = U(editor.Points[nearest].Position);
                BeginDrag(nearest,cursor);
            }
            precision=k.shiftKey.isPressed;
            Edit(cursor,click && nearest<0,m.leftButton.isPressed);
        }

        void TouchInput(XR.InputDevice left,XR.InputDevice right)
        {
            if (!aim.TryGetRay(out ray))
            {
                lastPointerRight = null;
                waitForRelease = true;
                if (panelCursor) panelCursor.gameObject.SetActive(false);
                if (session.Pending.HasValue)
                {
                    session.CancelReplacement();
                    notice = "Mando sin seguimiento. Confirmación cancelada.";
                    RefreshStatus();
                }
                if (grab>=0 || previewing || hands>0) CancelGesture();
                return;
            }
            bool primary = RightControllerAim.UsingRight;
            if (lastPointerRight.HasValue && primary != lastPointerRight.Value)
            {
                session.CancelReplacement();
                CancelGesture();
                waitForRelease = true;
            }
            lastPointerRight = primary;
            if (waitForRelease)
            {
                if (QuestSelect.TriggerHeld(primary) || QuestSelect.GripHeld(primary)
                    || QuestSelect.PrimaryHeld(primary) || QuestSelect.GripHeld(!primary)
                    || QuestSelect.PrimaryHeld(!primary) || QuestSelect.SecondaryHeld(true)
                    || QuestSelect.MenuHeld(false)) return;
                prevTrigger = prevGrip = prevA = prevX = waitForRelease = false;
            }
            var tip = ray.GetPoint(.07f);
            var cursor = workspace.InverseTransformPoint(tip);
            bool trigger=Press(QuestSelect.TriggerHeld(primary),ref prevTrigger);
            bool grip=QuestSelect.GripHeld(primary);
            bool startGrip=Press(grip,ref prevGrip);
            bool a=QuestSelect.PrimaryHeld(primary);
            bool startA=Press(a,ref prevA);
            if (Press(QuestSelect.SecondaryHeld(true) || QuestSelect.MenuHeld(false),ref prevB)) { session.CancelReplacement(); CancelGesture(); return; }
            if (Press(QuestSelect.PrimaryHeld(!primary),ref prevX)) { Action(6); return; }
            if (Press(QuestSelect.StickClicked(primary),ref prevStick))
            {
                precision=!precision;
                if (grab>=0) { grabPoint=handles[grab+2].localPosition; dragAt=cursor; adjust=0; }
            }
            if (QuestSelect.StickClicked(!primary)) Center();
            if (grab<0 && QuestSelect.GripHeld(!primary) && QuestSelect.TryDevicePosition(!primary,out var l))
            {
                var origin = Camera.main.transform.parent;
                Manipulate(origin ? origin.TransformPoint(l) : l,tip,grip);
                return;
            }
            if (hands!=0) { hands=0; return; }
            if (QuestSelect.TryStick(!primary,out var stick)
                && Mathf.Abs(stick.x)>.7f && Time.unscaledTime>turnCooldown)
            {
                workspace.Rotate(0,15*Mathf.Sign(stick.x),0); turnCooldown=Time.unscaledTime+.32f;
            }
            int panel=PanelButton();
            if (panel>=0 && grab<0)
            {
                if (trigger) Action(panel);
                else if (previewing || deleting>=0) CancelGesture();
                return;
            }
            if (ride!=null) return;
            int nearest=Nearest(cursor,false);
            if (startGrip && nearest>=0) BeginDrag(nearest,cursor);
            if (grab<0 && startA && nearest<0) { Insert(cursor); return; }
            if (grab<0 && a && nearest>=0 && (startA || deleting==nearest))
            {
                if (startA) { deleting=nearest; hold=0; Preview(editor.PreviewRemove(nearest)); }
                hold+=Time.deltaTime;
                status.text=$"Eliminar punto {nearest+1}   {Mathf.Min(100,hold/.7f*100):0}%";
                if (hold>=.7f) Commit(editor.Remove(nearest));
                return;
            }
            if (deleting>=0) CancelGesture();
            if (QuestSelect.TryStick(primary,out var axis))
                adjust+=axis.y*Time.deltaTime*5;
            Edit(cursor,trigger,grip);
            var device = primary ? right : left;
            if (trigger && device.isValid) device.SendHapticImpulse(0,.35f,.04f);
        }

        void Manipulate(Vector3 l,Vector3 r,bool both)
        {
            int count=both ? 2 : 1;
            if (hands==count)
            {
                if (!both) workspace.position+=l-lastLeft;
                else
                {
                    var before=lastRight-lastLeft; var after=r-l;
                    var pivot=workspace.InverseTransformPoint((lastLeft+lastRight)*.5f);
                    if (before.magnitude>.08f && after.magnitude>.08f)
                    {
                        Zoom(after.magnitude/before.magnitude);
                        before.y=after.y=0;
                        if (before.magnitude>.04f && after.magnitude>.04f)
                            workspace.Rotate(0,Vector3.SignedAngle(before,after,Vector3.up),0);
                    }
                    workspace.position+=(l+r)*.5f-workspace.TransformPoint(pivot);
                }
            }
            else CancelGesture();
            hands=count; lastLeft=l; lastRight=r;
        }

        void Zoom(float ratio) => workspace.localScale=Vector3.one*Mathf.Clamp(workspace.localScale.x*ratio,.0025f,.04f);

        float Distance(Vector3 p,Vector3 cursor)
        {
            var world=workspace.TransformPoint(p);
            return desktop ? Vector3.Cross(world-ray.origin,ray.direction).magnitude :
                Vector3.Distance(world,workspace.TransformPoint(cursor));
        }

        int Nearest(Vector3 cursor,bool mouse)
        {
            float best=mouse ? .015f : .042f;
            int index=-1;
            for (int i=0;i<editor.Points.Count;i++)
            {
                float d=Distance(U(editor.Points[i].Position),cursor);
                if (d>=best) continue;
                best=d; index=i;
            }
            return index;
        }

        void Insert(Vector3 cursor)
        {
            var samples=editor.Build().Samples;
            float best=.04f, t=0;
            int segment=-1;
            for (int i=1;i<samples.Count;i++)
            {
                var end=samples[i]; var start=samples[i-1];
                if (end.Segment<0) break;
                var p=U(start.Position); var dir=U(end.Position)-p;
                var a=workspace.TransformPoint(p); var b=workspace.TransformVector(dir);
                var v=desktop ? Vector3.ProjectOnPlane(b,ray.direction) : b;
                var diff=desktop ? ray.origin-a : workspace.TransformPoint(cursor)-a;
                float f=Mathf.Clamp01(Vector3.Dot(diff,v)/Mathf.Max(1e-10f,v.sqrMagnitude));
                float d=Distance(p+dir*f,cursor);
                if (d>=best) continue;
                best=d; segment=end.Segment;
                t=Mathf.Lerp(start.Segment==segment ? start.T : 0,end.T,f);
            }
            if (segment>=0) Commit(editor.Insert(segment,t));
        }

        void BeginDrag(int index,Vector3 cursor)
        {
            grab=index; dragAt=cursor; adjust=0;
            grabPoint=U(editor.Points[index].Position);
        }

        void Preview(TrackGeometry path)
        {
            if (path!=null) { track.Rebuild(path,true); previewing=true; }
            else if (previewing) { track.Rebuild(editor.Build(),false); previewing=false; }
        }

        void Edit(Vector3 cursor,bool place,bool held)
        {
            if (editor.Closed && grab<0) { pointer.gameObject.SetActive(false); return; }
            if (grab>=0) cursor=grabPoint+(cursor-dragAt)*(precision ? .2f : 1);
            cursor.y+=adjust;
            bool close=grab<0 && editor.Points.Count>1 && Distance(U(TrackEditor.Entry),cursor)<(desktop ? .024f : .06f);
            if (close) cursor=U(TrackEditor.Entry);
            if (grab>=0)
            {
                handles[grab+2].localPosition=cursor;
                if (!held) { Commit(editor.Move(grab,N(cursor))); adjust=0; return; }
            }
            else if (place) { Commit(close ? editor.Close() : editor.Add(N(cursor))); return; }
            if (Mathf.Abs(cursor.x)>46 || Mathf.Abs(cursor.z)>32 || cursor.y<1.5f || cursor.y>40)
            {
                pointer.gameObject.SetActive(false);
                if (previewing) Preview(null);
                return;
            }
            pointer.gameObject.SetActive(true);
            pointer.localPosition=cursor;
            pointer.localScale=Vector3.one*Mathf.Clamp(.015f/workspace.lossyScale.x,.6f,3);
            if (previewing && (previewAt-cursor).sqrMagnitude<.001f) return;
            if (Time.unscaledTime<nextPreview) return;
            nextPreview=Time.unscaledTime+.04f;
            previewAt=cursor;
            var g=close ? editor.PreviewClose() : editor.PreviewDrag(grab,N(cursor));
            Preview(g);
            status.text= g==null ? editor.Error : close ? "Confirmar cierre" :
                $"H {cursor.y:0.0} m   |   {g.Length:0.0} m   |   Pendiente máx. {g.MaxSlope:0}°";
        }

        float nextPreview;
    }
}
