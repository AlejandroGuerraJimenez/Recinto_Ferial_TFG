using System.Collections.Generic;
using Fairground.Model.Attractions.RollerCoaster;
using Fairground.View.Attractions.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using V = System.Numerics.Vector3;

namespace Fairground.View
{
    public sealed class TrackMeshView : MonoBehaviour
    {
        readonly List<Vector3> vertices = new();
        readonly List<Vector3> normals = new();
        readonly List<Vector2> uv = new();
        readonly List<int> rails = new(), steel = new(), concrete = new();
        Mesh mesh;
        const int Sides = 10;
        readonly Vector2[] circle = new Vector2[Sides+1];
        int previewRings = -1;
        public static Vector3 U(V p) => new(p.X,p.Y,p.Z);

        // Cache source buffers once. All repetitions go into the assembly mesh, without per-tie objects.
        sealed class Module
        {
            public Vector3[] Points, Normals;
            public int[] Indices;

            public static Module Load(string name)
            {
                var asset = Resources.Load<GameObject>("Models/RollerCoaster/" + name);
                var filter = asset ? asset.GetComponentInChildren<MeshFilter>() : null;
                if (!filter || !filter.sharedMesh.isReadable) return null;
                var source = filter.sharedMesh;
                var points = source.vertices;
                var ns = source.normals;
                if (ns.Length != points.Length) return null;
                for (int i=0;i<points.Length;i++)
                {
                    points[i] = filter.transform.TransformPoint(points[i]);
                    ns[i] = filter.transform.TransformDirection(ns[i]);
                }
                return new Module { Points=points, Normals=ns, Indices=source.triangles };
            }
        }

        Module tie, footModule, column, cap;

        void Stamp(Module module,Vector3 position,Quaternion rotation,float height,List<int> indices)
        {
            int start = vertices.Count;
            for (int i=0;i<module.Points.Length;i++)
            {
                var p = module.Points[i];
                var n = module.Normals[i];
                p.y *= height;
                n.y /= height;
                vertices.Add(position + rotation*p);
                normals.Add(rotation*n.normalized);
                uv.Add(new Vector2(p.x,p.y));
            }
            foreach (var index in module.Indices) indices.Add(start+index);
        }

        void Awake()
        {
            for (int i=0;i<=Sides;i++)
            {
                float angle = 2*Mathf.PI*(i/(float)Sides);
                circle[i] = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            }
            tie = Module.Load("CrossTie");
            footModule = Module.Load("SupportBase");
            column = Module.Load("SupportColumn");
            cap = Module.Load("SupportHead");
            mesh = new Mesh { name = "Coaster • assembly", indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] {
                PrimitiveMaterialApplier.Shared(new Color(1,.12f,.045f)),
                PrimitiveMaterialApplier.Shared(new Color(.29f,.48f,.61f)),
                PrimitiveMaterialApplier.Shared(new Color(.74f,.79f,.83f))
            };
        }

        void OnDestroy() { if (mesh) Destroy(mesh); }

        public void Rebuild(TrackGeometry path, bool preview)
        {
            vertices.Clear(); normals.Clear(); uv.Clear();
            rails.Clear(); steel.Clear(); concrete.Clear();
            int rings = path.Samples.Count;
            while (rings>0 && path.Samples[rings-1].Segment<0) rings--;
            bool reuse = preview && rings == previewRings;
            previewRings = preview ? rings : -1;
            // Use alternate vertices around the tube during drag only. Keep every path sample.
            int sides = preview ? Sides / 2 : Sides;
            Rail(path,-.6f,-.075f,.075f,reuse ? null : rails,sides);
            Rail(path,.6f,-.075f,.075f,reuse ? null : rails,sides);
            if (!preview)
            {
                Rail(path,0,-.55f,.15f,steel);
                foreach (var t in path.Ties)
                {
                    var p = U(t.Position);
                    var up = U(t.Up);
                    if (tie!=null)
                    {
                        Stamp(tie,p-up*.075f,Quaternion.LookRotation(U(t.Tangent),up),1,steel);
                        continue;
                    }
                    var offset = U(t.Right)*.63f;
                    Beam(p-offset-up*.14f,p+offset-up*.14f,.095f,steel);
                    Beam(p-up*.14f,p-up*.55f,.10f,steel);
                }
                foreach (var s in path.Supports)
                {
                    var head = U(s.Position)-U(s.Up)*.55f;
                    var foot = new Vector3(head.x,0,head.z);
                    if (footModule!=null && column!=null && cap!=null && head.y>.68f)
                    {
                        var direction = Vector3.ProjectOnPlane(U(s.Tangent),Vector3.up);
                        var yaw = direction.sqrMagnitude>.0001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
                        Stamp(footModule,foot,yaw,1,concrete);
                        Stamp(column,foot+Vector3.up*.4f,yaw,head.y-.68f,steel);
                        Stamp(cap,head,yaw,1,steel);
                        continue;
                    }
                    Beam(foot,foot+Vector3.up*.35f,.48f,concrete);
                    Beam(foot+Vector3.up*.35f,head,.19f,steel);
                    Beam(head-U(s.Right)*.45f,head+U(s.Right)*.45f,.19f,concrete);
                }
            }
            if (!reuse) mesh.Clear();
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0,uv);
            if (!reuse)
            {
                mesh.subMeshCount = 3;
                mesh.SetTriangles(rails,0,false); mesh.SetTriangles(steel,1,false);
                mesh.SetTriangles(concrete,2,false);
            }
            mesh.RecalculateBounds();
        }

        static Vector3 Center(TrackSample s, float x, float y) =>
            U(s.Position)+U(s.Right)*x+U(s.Up)*y;

        void Rail(TrackGeometry path,float x,float y,float radius,List<int> indices,int sides = Sides)
        {
            var samples = path.Samples;
            for (int i=0;i<samples.Count;i++)
            {
                var s = samples[i];
                if (s.Segment < 0) break;
                var center = Center(s,x,y);
                var next = i+1<samples.Count && samples[i+1].Segment>=0 ? i+1 : i;
                var tangent = Center(samples[next],x,y)-Center(samples[Mathf.Max(i-1,0)],x,y);
                if (tangent.sqrMagnitude < 1e-8f) tangent = U(s.Tangent);
                var right = Vector3.Cross(U(s.Up),tangent).normalized;
                Ring(center,right,Vector3.Cross(tangent,right).normalized,radius,s.Distance,indices,i>0,sides);
            }
        }

        void Beam(Vector3 a,Vector3 b,float radius,List<int> indices)
        {
            var axis = b-a;
            if (axis.sqrMagnitude < .000001f) return;
            var rotation = Quaternion.FromToRotation(Vector3.forward,axis);
            var right = rotation*Vector3.right;
            var up = rotation*Vector3.up;
            Ring(a,right,up,radius,0,indices,false);
            Ring(b,right,up,radius,axis.magnitude,indices,true);
        }

        void Ring(Vector3 center,Vector3 right,Vector3 up,float radius,float distance,List<int> indices,bool join,int sides = Sides)
        {
            for (int i=0;i<=sides;i++)
            {
                float f = i/(float)sides;
                var radial = circle[i * Sides / sides];
                var normal = right*radial.x+up*radial.y;
                int k = vertices.Count;
                vertices.Add(center+normal*radius); normals.Add(normal); uv.Add(new Vector2(f,distance));
                if (!join || i==0 || indices==null) continue;
                int a = k-sides-2;
                indices.Add(a); indices.Add(a+1); indices.Add(k);
                indices.Add(a); indices.Add(k); indices.Add(k-1);
            }
        }
    }
}
