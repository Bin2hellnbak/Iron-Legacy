using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Bind pose is in metres, +Z forward. Weighted vertices and seams are prepared offline.
    public sealed class WalkerRig
    {
        readonly Transform root;
        readonly Transform[] bone = new Transform[21];
        readonly SkinnedMeshRenderer renderer;
        float cycle, elapsed, speed, weight, air;
        const float Tau = 2 * Mathf.PI;
        public int Contact { get; private set; }
        public float Stride => Mathf.Repeat(cycle * 2, 1);
        public Vector3 Ankle(int foot) => bone[11 + 8 * foot].position;

        public WalkerRig(Transform player)
        {
            root = new GameObject("Walker").transform;
            root.SetParent(player, false);
            Joint(0, -1, "Pelvis", 0, .94f, -.015f);
            Joint(1, 0, "Spine", 0, 1.12f, -.02f);
            Joint(2, 1, "Chest", 0, 1.34f, -.028f);
            Joint(3, 2, "Neck", 0, 1.59f, -.022f);
            Joint(4, 3, "Head", 0, 1.664f, -.003f);
            for (int i = 0; i < 2; i++)
            {
                int k = 5 + 8 * i, s = i * 2 - 1;
                string side = s < 0 ? "Left " : "Right ";
                Joint(k, 2, side+"clavicle", .085f*s, 1.525f, -.027f);
                Joint(k+1, k, side+"arm", .204f*s, 1.49f, -.032f);
                Joint(k+2, k+1, side+"forearm", .239f*s, 1.223f, -.045f);
                Joint(k+3, k+2, side+"hand", .241f*s, .924f, .06f);
                Joint(k+4, 0, side+"thigh", .098f*s, .936f, -.014f);
                Joint(k+5, k+4, side+"shin", .143f*s, .521f, -.012f);
                Joint(k+6, k+5, side+"ankle", .178f*s, .098f, -.054f);
                Joint(k+7, k+6, side+"toe", .19f*s, .052f, .081f);
            }
            renderer = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = ReadMesh();
            renderer.bones = bone;
            renderer.rootBone = bone[0];
            renderer.localBounds = new Bounds(Vector3.zero, new Vector3(2.5f, 2.8f, 2.5f));
            var suit = new Material(Resources.Load<Material>("Harbor/Base"));
            suit.mainTexture = Resources.Load<Texture2D>("Harbor/Tailoring");
            suit.SetFloat("_Smoothness", .21f);
            renderer.sharedMaterial = suit;
        }

        void Joint(int index, int parent, string name, float x, float y, float z)
        {
            Transform t = bone[index] = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(x,y,z);
            if (parent >= 0) t.SetParent(bone[parent], true);
        }

        Mesh ReadMesh()
        {
            using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Harbor/Walker").bytes));
            int n = reader.ReadInt32(), count = reader.ReadInt32();
            var positions = new Vector3[n];
            var normals = new Vector3[n];
            var uv = new Vector2[n];
            var weights = new BoneWeight[n];
            var triangles = new int[count];
            var bind = new Matrix4x4[bone.Length];
            for (int i = 0; i < n; i++)
            {
                positions[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                normals[i] = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()).normalized;
                uv[i] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }
            for (int i = 0; i < n; i++)
                weights[i] = new BoneWeight {
                    boneIndex0 = reader.ReadByte(), boneIndex1 = reader.ReadByte(),
                    boneIndex2 = reader.ReadByte(), boneIndex3 = reader.ReadByte(),
                    weight0 = reader.ReadByte()/255f, weight1 = reader.ReadByte()/255f,
                    weight2 = reader.ReadByte()/255f, weight3 = reader.ReadByte()/255f
                };
            for (int i = 0; i < count; i++) triangles[i] = reader.ReadInt32();
            for (int i = 0; i < bone.Length; i++) bind[i] = bone[i].worldToLocalMatrix * root.localToWorldMatrix;
            var mesh = new Mesh { name = "Suited walker", indexFormat = IndexFormat.UInt32,
                vertices = positions, normals = normals, uv = uv, triangles = triangles, bindposes = bind, boneWeights = weights };
            mesh.RecalculateTangents();
            return mesh;
        }

        public void Show(bool visible) => renderer.shadowCastingMode = visible ?
            ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;

        public void Reset()
        {
            cycle = elapsed = speed = weight = air = 0;
            root.localRotation = Quaternion.identity;
            Animate(Vector3.zero, true, 0, 0);
        }

        public void Animate(Vector3 move, bool grounded, float vertical, float dt)
        {
            elapsed += dt;
            if (move.sqrMagnitude > .035f)
                root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(move), dt * 650);
            float response = 1 - Mathf.Exp(-15 * dt);
            speed = Mathf.Lerp(speed, move.magnitude, response);
            weight = Mathf.Lerp(weight, Mathf.SmoothStep(0, 1, speed / 1.4f), response);
            air = Mathf.Lerp(air, grounded ? 0 : 1, response);
            float run = Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.15f, 5.4f, speed));
            float stride = Mathf.Lerp(1.70f, 3.14f, run);
            float previous=cycle;
            cycle = Mathf.Repeat(cycle + dt * speed / stride * (1 - air), 1);
            Contact=-1;
            if (grounded && move.sqrMagnitude>.06f && air<.16f)
            {
                if (previous<.5f && cycle>=.5f) Contact=1;
                else if (cycle<previous) Contact=0;
            }
            float breath = Mathf.Sin(2.13f * elapsed);
            float swing = Mathf.Cos(Tau * cycle) * weight;
            float sway = Mathf.Sin(Tau * cycle) * weight;
            float lift = .5f - .5f * Mathf.Cos(Tau * cycle * 2);
            float h = .933f + .004f * breath - weight * (.097f + .025f * run - lift * (.085f + .02f * run));
            bone[0].localPosition = new Vector3(.016f*sway + .009f*Mathf.Sin(elapsed*1.23f)*(1-weight), h, -.015f);
            bone[0].localRotation = Quaternion.Euler(0, 7*swing, 2*sway);
            bone[1].localRotation = Quaternion.Euler(weight*(3+run*10) + 2*air, -8*swing, -3*sway);
            bone[2].localRotation = Quaternion.Euler(-.9f*breath, -8*swing + Mathf.Sin(elapsed)*1.5f, 1.5f*sway);
            bone[3].localRotation = Quaternion.Euler(-run*9, 5*swing, 0);
            bone[4].localRotation = Quaternion.Euler(.85f*breath, 4*swing + Mathf.Sin(.85f*elapsed)*4*(1-weight),0);

            for (int i=0; i<2; i++)
            {
                int s=i*2-1, k=5+i*8;
                float phase = Mathf.Repeat(cycle + i*.5f, 1);
                float counter = Mathf.Cos(Tau * (phase - .04f)) * weight;
                bone[k].localRotation = Quaternion.Euler(0, 4*s*counter, s*(.8f*breath+2*run));
                bone[k+1].localRotation = Quaternion.Euler(counter*(23+run*17)+run*12+weight*4+breath*1.3f, 0, s*(3+3*weight+13*air));
                bone[k+2].localRotation = Quaternion.Euler(-4-weight*15-run*42+counter*7-12*air, 0, 0);
                bone[k+3].localRotation = Quaternion.Euler(6*counter, -6*s, 0);

                float stance = Mathf.Lerp(.52f, .29f, run);
                float travel = stance * stride;
                float recovery = Mathf.Clamp01((phase-stance)/(1-stance));
                float arc = Mathf.Sin(Mathf.PI * recovery);
                float forward = phase < stance ? ( .5f-phase/stance)*travel :
                    (Mathf.SmoothStep(0,1,recovery)-.5f)*travel - .075f*run*Mathf.Sin(recovery*Tau);
                float raise = arc * (.15f + .26f*run) * (1.24f - .57f*recovery);
                float toe = Mathf.Lerp(-7*Mathf.Max(0,1-phase*10), 25+18*run, arc * (1-recovery)*1.7f);
                Vector3 ankle = new(s*Mathf.Lerp(.178f,.10f,weight), .098f+weight*raise, -.054f+weight*forward);
                ankle = Vector3.Lerp(ankle,new Vector3(.13f*s, s>0?.31f:.22f, s>0?.23f:-.34f),air);
                SolveLeg(k+4,ankle, Mathf.Lerp(toe*weight, Mathf.Clamp(25-vertical,12,39),air),grounded);
            }
        }

        // Two-link IK plants the ankle on slopes and keeps the knee pointing forward.
        void SolveLeg(int k, Vector3 goal, float pitch, bool grounded)
        {
            Transform hip=bone[k], knee=bone[k+1], foot=bone[k+2];
            Vector3 target=root.TransformPoint(goal);
            if (grounded && Physics.Raycast(target+Vector3.up*.36f,Vector3.down,out var ground,1,1))
                target.y += Mathf.Clamp(ground.point.y-root.position.y,-.18f,.23f);
            float a=knee.localPosition.magnitude, b=foot.localPosition.magnitude;
            Vector3 dir=(target-hip.position).normalized;
            float d=Mathf.Clamp(Vector3.Distance(hip.position,target),.16f,a+b-.0002f);
            float along=(a*a-b*b+d*d)/(2*d);
            Vector3 bend=Vector3.ProjectOnPlane(root.forward,dir).normalized;
            Vector3 mid=dir*along + bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            hip.rotation=Quaternion.FromToRotation(root.rotation*knee.localPosition,mid)*root.rotation;
            knee.rotation=Quaternion.FromToRotation(root.rotation*foot.localPosition,dir*d-mid)*root.rotation;
            foot.rotation=root.rotation*Quaternion.Euler(pitch,0,0);
            bone[k+3].localRotation=Quaternion.Euler(-pitch*.6f,0,0);
        }
    }
}
