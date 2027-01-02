using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Both outfits share this head joint. Build only the visible spherical caps
    // and a narrow rim which follows the original cheek and brow exactly.
    public sealed class CharacterEyes : MonoBehaviour
    {
        internal const float Radius = 16.5f; // Model millimetres
        const int Columns = 48, Rows = 32;
        readonly EyeMotion motion = new(System.Environment.TickCount);
        SkinnedMeshRenderer body;
        MeshRenderer eyes;
        Material finish;
        Mesh surface;
        internal bool Portrait;
        internal Vector2 PortraitOffset;
        float lastYaw;
        int gazeId;

        internal static void Attach(SkinnedMeshRenderer body, Transform head, Texture colour)
        {
            var node = new GameObject("Eyes") { layer = body.gameObject.layer };
            node.transform.SetParent(head, false);
            var rig = node.AddComponent<CharacterEyes>();
            rig.body = body;
            rig.lastYaw = body.transform.eulerAngles.y;
            rig.gazeId = Shader.PropertyToID("_Gaze");
            rig.surface = BuildSurface(body, head);
            node.AddComponent<MeshFilter>().sharedMesh = rig.surface;
            rig.eyes = node.AddComponent<MeshRenderer>();
            rig.eyes.shadowCastingMode = ShadowCastingMode.Off;
            rig.finish = new Material(Resources.Load<Shader>("Harbor/Eyes"));
            rig.finish.SetTexture("_Skin", colour);
            rig.eyes.sharedMaterial = rig.finish;
        }

        void LateUpdate()
        {
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            float yaw = body.transform.eulerAngles.y;
            float speed = dt > 0 ? Mathf.DeltaAngle(lastYaw, yaw) / dt : 0;
            lastYaw = yaw;
            motion.Step(dt, speed);
            eyes.enabled = body.enabled && body.shadowCastingMode != ShadowCastingMode.ShadowsOnly;
            if (Portrait) finish.SetFloat("_OnLink",1);
            if (eyes.enabled)
                finish.SetVector(gazeId, new Vector4(motion.Gaze.x+PortraitOffset.x, motion.Gaze.y+PortraitOffset.y, motion.Lid, Radius));
        }

        void OnDestroy()
        {
            if (surface) Destroy(surface);
            if (finish) Destroy(finish);
        }

        // Interpolate the supplied face mesh in bind space. At each sample
        // keep the frontmost triangle, including across texture seams.
        sealed class Face
        {
            readonly Vector3[] vertices;
            readonly Vector2[] uv;
            readonly List<int> triangles = new();

            public Face(Mesh mesh)
            {
                vertices = mesh.vertices;
                uv = mesh.uv;
                var indices = mesh.triangles;
                for (int i=0; i<vertices.Length; i++) vertices[i] *= 1000;
                for (int i=0; i<indices.Length; i+=3)
                {
                    Vector3 a=vertices[indices[i]], b=vertices[indices[i+1]], c=vertices[indices[i+2]];
                    if (Mathf.Max(a.y, Mathf.Max(b.y,c.y)) < 1734 ||
                        Mathf.Min(a.y, Mathf.Min(b.y,c.y)) > 1760 || Mathf.Max(a.z, Mathf.Max(b.z,c.z)) < 50) continue;
                    triangles.Add(indices[i]);
                    triangles.Add(indices[i+1]);
                    triangles.Add(indices[i+2]);
                }
            }

            public Vector2 Sample(float x, float y, out float depth)
            {
                depth = 0;
                Vector2 result = default;
                for (int i=0; i<triangles.Count; i+=3)
                {
                    int a=triangles[i], b=triangles[i+1], c=triangles[i+2];
                    Vector3 p=vertices[a], u=vertices[b]-p, v=vertices[c]-p;
                    float d=u.x*v.y-u.y*v.x;
                    if (Mathf.Abs(d)<.00001f) continue;
                    float s=((x-p.x)*v.y-(y-p.y)*v.x)/d;
                    float t=((y-p.y)*u.x-(x-p.x)*u.y)/d;
                    if (s<-.0001f || t<-.0001f || s+t>1.0001f) continue;
                    float z=p.z+s*u.z+t*v.z;
                    if (z<=depth) continue;
                    depth=z;
                    result=uv[a]+s*(uv[b]-uv[a])+t*(uv[c]-uv[a]);
                }
                return result;
            }
        }

        static Mesh BuildSurface(SkinnedMeshRenderer body, Transform head)
        {
            var face = new Face(body.sharedMesh);
            var points = new List<Vector3>();
            var sockets = new List<Vector3>();
            var skin = new List<Vector4>();
            var triangles = new List<int>();
            var toHead = head.worldToLocalMatrix * body.transform.localToWorldMatrix;
            for (int side=-1; side<=1; side+=2)
            {
                float centre = side<0 ? -30.4f : 36.4f;
                float height = side<0 ? 1746.8f : 1746.3f;
                for (int col=0; col<=Columns; col++)
                {
                    float x = (2f*col/Columns-1)*20;
                    float px = centre+x;
                    Vector2 upper=face.Sample(px,height+8.1f,out _);
                    // The underside is split across three UV islands. Sample a
                    // continuous strip or the interpolator crosses unrelated textures.
                    float below = side>0 ? x*.36f-6 : x*.78f;
                    Vector2 lower=face.Sample(centre+below,height-8.2f,out _);
                    for (int row=0; row<=Rows; row++)
                    {
                        float y = (2f*row/Rows-1)*11;
                        face.Sample(px,height+y,out float depth);
                        if (depth < 50) throw new System.InvalidOperationException("Eye outside face");
                        float ball = 68.1f+Mathf.Sqrt(Mathf.Max(0, Radius*Radius-x*x-y*y));
                        float blend = Mathf.SmoothStep(1,0,Mathf.Max((Mathf.Abs(x)-11)/7,(Mathf.Abs(y)-4)/6));
                        float z = Mathf.Lerp(depth+.28f,Mathf.Max(depth+.28f,ball),blend);
                        points.Add(toHead.MultiplyPoint3x4(new Vector3(px,height+y,z)*.001f));
                        sockets.Add(new Vector3(x,y,side));
                        skin.Add(new Vector4(upper.x,upper.y,lower.x,lower.y));
                        if (row==0 || col==0) continue;
                        int d = points.Count-1, a = d-Rows-2;
                        triangles.Add(a); triangles.Add(d-1); triangles.Add(d);
                        triangles.Add(a); triangles.Add(d); triangles.Add(a+1);
                    }
                }
            }
            var mesh = new Mesh { name="Corneas and eyelids" };
            mesh.SetVertices(points);
            mesh.SetUVs(0,sockets);
            mesh.SetUVs(1,skin);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
