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
        readonly FootPlant[] feet = { new(), new() };
        float pelvisDrop, cycle, elapsed, speed, weight, air, turn, brake, landing;
        bool wasGrounded;
        const float Tau = 2 * Mathf.PI;
        public int Contact { get; private set; }
        public float Stride => Mathf.Repeat(cycle * 2, 1);
        public Vector3 Heel(int foot) => bone[11 + 8 * foot].TransformPoint(0, -.098f, -.057f);

        public Armour Outfit { get; }

        public WalkerRig(Transform player, bool testing)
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
            renderer.sharedMesh = ReadMesh("Walker");
            renderer.bones = bone;
            renderer.rootBone = bone[0];
            renderer.localBounds = new Bounds(Vector3.zero, new Vector3(2.5f, 2.8f, 2.5f));
            var suit = new Material(Resources.Load<Material>("Harbor/Base"));
            suit.mainTexture = Resources.Load<Texture2D>("Harbor/Tailoring");
            suit.SetFloat("_Smoothness", .21f);
            renderer.sharedMaterial = suit;
            // Capture both bind poses before the first animation tick.
            Outfit = new Armour(renderer, ReadMesh("Armour"), testing);
        }

        void Joint(int index, int parent, string name, float x, float y, float z)
        {
            Transform t = bone[index] = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(x,y,z);
            if (parent >= 0) t.SetParent(bone[parent], true);
        }

        Mesh ReadMesh(string resource)
        {
            using var reader = new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Harbor/"+resource).bytes));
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
            var mesh = new Mesh { name = resource, indexFormat = IndexFormat.UInt32,
                vertices = positions, normals = normals, uv = uv, triangles = triangles, bindposes = bind, boneWeights = weights };
            mesh.RecalculateTangents();
            return mesh;
        }

        public void Show(bool visible) => renderer.shadowCastingMode = visible ?
            ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;

        public void Reset()
        {
            pelvisDrop = cycle = elapsed = speed = weight = air = turn = brake = landing = 0;
            wasGrounded = true;
            foreach (var foot in feet) foot.Release();
            Animate(Vector3.zero, true, 0, 0, 0, 0, 0);
        }

        public void Animate(Vector3 move, bool grounded, float vertical, float dt,
            float heading, float yawRate, float braking)
        {
            elapsed += dt;
            root.rotation = Quaternion.Euler(0, heading, 0);
            float response = 1 - Mathf.Exp(-16 * dt);
            float forwardSpeed = Vector3.Dot(move, root.forward);
            float pivot = Mathf.Clamp01(Mathf.Abs(yawRate) / 400);
            float pace = Mathf.Max(move.magnitude, pivot * 1.23f);
            speed = Mathf.Lerp(speed, pace, response);
            weight = Mathf.Lerp(weight, Mathf.SmoothStep(0, 1, speed / 1.24f), response);
            air = Mathf.Lerp(air, grounded ? 0 : 1, response);
            turn = Mathf.Lerp(turn, Mathf.Clamp(yawRate / 400, -1, 1), response);
            brake = Mathf.Lerp(brake, braking, response);
            if (grounded && !wasGrounded && vertical < -3.5f)
                landing = Mathf.InverseLerp(3.5f, 7, -vertical);
            landing *= Mathf.Exp(-10 * dt);
            wasGrounded = grounded;

            float run = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.1f, 5.55f, speed));
            float stride = Mathf.Lerp(Mathf.Lerp(.87f, 1.5f, Mathf.Clamp01(pace / 1.83f)), 3.18f, run);
            float previous = cycle;
            cycle = Mathf.Repeat(cycle + dt * Mathf.Min(2.05f, pace / stride) * (1 - air), 1);
            Contact = -1;
            if (grounded && move.sqrMagnitude > .06f && air < .16f)
            {
                if (previous < .5f && cycle >= .5f) Contact = 1;
                else if (cycle < previous) Contact = 0;
            }

            float drive = weight * Mathf.Lerp(.26f, 1, Mathf.InverseLerp(0, 1.45f, forwardSpeed));
            float breath = Mathf.Sin(2.13f * elapsed);
            float swing = Mathf.Cos(Tau * cycle) * drive;
            float sway = Mathf.Sin(Tau * cycle) * weight;
            float rise = Mathf.Cos(2 * Tau * (cycle - .035f - .092f * run));
            float sink = Mathf.Lerp(.034f, .058f, run) + rise * Mathf.Lerp(.017f, .038f, run);
            float height = .927f + .0035f * breath - weight * sink - .043f * brake - .073f * landing;
            float lean = turn * (4 + 7 * run);
            float idle = Mathf.Sin(elapsed * 1.23f) * (1 - weight);
            bone[0].localPosition = new Vector3(-.023f * sway + .009f * idle, height, -.015f - .033f * brake);
            bone[0].localRotation = Quaternion.Euler(0, 6 * swing + 3 * turn, -2.4f * sway - .18f * lean);
            bone[1].localRotation = Quaternion.Euler(drive * (3 + run * 10) - 6 * brake + 7 * landing,
                -8 * swing + 6 * turn, 3 * sway - .5f * lean);
            bone[2].localRotation = Quaternion.Euler(-.8f * breath + 3 * air, -7 * swing + 6 * turn + idle,
                -1.3f * sway - .32f * lean);
            bone[3].localRotation = Quaternion.Euler(-8 * run, 4 * swing + 6 * turn, .3f * lean);
            bone[4].localRotation = Quaternion.Euler(.76f * breath - 3 * run, 4 * swing + 7 * turn + 3 * idle, .24f * lean);

            float drop = 0;
            // Shoulder and elbow trails are offset from heel strike. Hands clear the hem at mid-swing.
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1, k = 5 + 8 * i;
                float phase = Mathf.Repeat(cycle + i * .5f, 1);
                float counter = Mathf.Cos(Tau * (phase - .045f)) * drive;
                float follow = Mathf.Cos(Tau * (phase - .092f)) * drive;
                float lift = (2 + 3 * weight + 11 * air + 4 * brake) * s;
                bone[k].localRotation = Quaternion.Euler(0, 3 * s * counter, s * (.68f * breath + 1.8f * run));
                bone[k+1].localRotation = Quaternion.Euler(counter * (19 + 14 * run) + run * 6 + weight * 3 + breath,
                    s * (2 + 6 * run), lift);
                bone[k+2].localRotation = Quaternion.Euler(-3 - weight * 10 - run * 44 + follow * (4 + run * 4) - 12 * air, 0, 0);
                bone[k+3].localRotation = Quaternion.Euler(4 * follow - 2, -5 * s, -s * 2);

                drop = Mathf.Max(drop, feet[i].Pose(root, bone[k+4], bone[k+5], bone[k+6], s,
                    phase, weight, drive, stride, run, air, vertical, grounded, pivot));
            }
            // A downhill supporting leg can run out of reach. Lower both hips before
            // solving either leg and ease back up once the shoe leaves the surface.
            pelvisDrop = Mathf.Max(drop, Mathf.MoveTowards(pelvisDrop, 0, dt * .62f));
            bone[0].localPosition -= Vector3.up * pelvisDrop;
            for (int i = 0; i < 2; i++)
            {
                int k = 9 + 8 * i;
                feet[i].Apply(root, bone[k], bone[k+1], bone[k+2], bone[k+3]);
            }
        }
    }
}
