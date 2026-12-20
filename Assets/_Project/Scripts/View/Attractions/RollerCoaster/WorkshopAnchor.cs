using System;
using System.Threading;
using Fairground.Core.Planes;
using Fairground.ViewModel;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace Fairground.View
{
    // One saved reference per visit. Never interpret old scene coordinates as a live XR pose.
    internal static class WorkshopAnchor
    {
        const string Pending = "RollerCoaster.Anchor";
        public static bool Desktop => Application.isEditor && !Attractions.AttractionDesktopPlay.IsLiveHeadset();

        public static Pose PoseOf(DetectedPlane plane)
        {
            var p = plane.Pose;
            return new Pose(new Vector3(p.PositionX,p.PositionY,p.PositionZ),
                new Quaternion(p.RotationX,p.RotationY,p.RotationZ,p.RotationW));
        }

        public static Bounds BoundsOf(DetectedPlane plane)
        {
            var b = new Bounds();
            for (int i = 0; i < plane.Boundary.Count; i++)
            {
                var point = plane.Boundary[i];
                var v = new Vector3(point.X,0,point.Y);
                if (i == 0) b.center = v;
                b.Encapsulate(v);
            }
            return b;
        }

        public static DetectedPlane At(DetectedPlane plane, Pose pose)
        {
            var p = pose.position;
            var q = pose.rotation;
            return new DetectedPlane(plane.Id,new PlanePose(p.x,p.y,p.z,q.x,q.y,q.z,q.w),
                plane.Boundary,plane.Classification,plane.Alignment);
        }

        static async Awaitable<ARAnchorManager> Manager(CancellationToken token)
        {
            var planes = UnityEngine.Object.FindAnyObjectByType<ARPlaneManager>();
            if (!planes) throw new InvalidOperationException("No ARPlaneManager");
            if (!planes.TryGetComponent<ARAnchorManager>(out var manager))
                manager = planes.gameObject.AddComponent<ARAnchorManager>();
            while (manager && (manager.subsystem == null || !manager.subsystem.running))
                await Awaitable.NextFrameAsync(token);
            return manager;
        }

        public static async Awaitable Save(FairgroundVisitState visit, CancellationToken token)
        {
            if (Desktop || visit.AnchorId != Guid.Empty || !visit.SelectedPlane.HasValue) return;
            var plane = visit.SelectedPlane.Value;
            try
            {
                var manager = await Manager(token);
                if (Guid.TryParse(PlayerPrefs.GetString(Pending),out var previous))
                {
                    if (!(await manager.TryEraseAnchorAsync(new SerializableGuid(previous),token)).IsSuccess()) return;
                    PlayerPrefs.DeleteKey(Pending);
                }
                var pose = PoseOf(plane);
                pose.position += pose.rotation * BoundsOf(plane).center;
                var added = await manager.TryAddAnchorAsync(pose);
                if (!added.status.IsSuccess()) return;
                var anchor = added.value;
                while (anchor && anchor.trackingState != TrackingState.Tracking)
                    await Awaitable.NextFrameAsync(token);
                token.ThrowIfCancellationRequested();
                var origin = PoseOf(plane);
                var local = anchor.transform.InverseTransformPoint(origin.position);
                var rotation = Quaternion.Inverse(anchor.transform.rotation) * origin.rotation;
                var saved = await manager.TrySaveAnchorAsync(anchor,token);
                if (!saved.status.IsSuccess()) return;
                PlayerPrefs.SetString(Pending,saved.value.guid.ToString());
                PlayerPrefs.Save();
                token.ThrowIfCancellationRequested();
                visit.AnchorOffset = new PlanePose(local.x,local.y,local.z,rotation.x,rotation.y,rotation.z,rotation.w);
                visit.AnchorId = saved.value.guid;
            }
            catch (Exception e) { Debug.LogWarning("Anclaje del taller: " + e.Message); }
        }

        public static async Awaitable<ARAnchor> Load(FairgroundVisitState visit, CancellationToken token)
        {
            if (Desktop || visit == null || visit.AnchorId == Guid.Empty) return null;
            try
            {
                var manager = await Manager(token);
                var result = await manager.TryLoadAnchorAsync(new SerializableGuid(visit.AnchorId),token);
                if (!result.status.IsSuccess()) return null;
                while (result.value && result.value.trackingState != TrackingState.Tracking)
                    await Awaitable.NextFrameAsync(token);
                return result.value;
            }
            catch (Exception e) { Debug.LogWarning("Localización del taller: " + e.Message); return null; }
        }

        public static Pose Resolve(ARAnchor anchor, FairgroundVisitState visit)
        {
            var p = visit.AnchorOffset;
            return new Pose(anchor.transform.TransformPoint(new Vector3(p.PositionX,p.PositionY,p.PositionZ)),
                anchor.transform.rotation * new Quaternion(p.RotationX,p.RotationY,p.RotationZ,p.RotationW));
        }

        public static async void Release(FairgroundVisitState visit)
        {
            if (visit == null || visit.AnchorId == Guid.Empty) return;
            var id = visit.AnchorId;
            visit.AnchorId = Guid.Empty;
            var manager = UnityEngine.Object.FindAnyObjectByType<ARAnchorManager>();
            if (!manager || manager.subsystem == null || !manager.subsystem.running) return;
            try
            {
                if ((await manager.TryEraseAnchorAsync(new SerializableGuid(id))).IsSuccess()
                    && PlayerPrefs.GetString(Pending) == id.ToString()) PlayerPrefs.DeleteKey(Pending);
            }
            catch (Exception e) { Debug.LogWarning(e.Message); }
        }
    }
}
