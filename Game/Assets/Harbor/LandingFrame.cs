using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Titanium.Harbor
{
    // The landing solver is nonlinear. Transmit its actual joint state only
    // during recovery, rather than simulating a second impact on the observer.
    internal struct LandingFrame : INetworkSerializable
    {
        const int Count=21; // the faceplate has its own hinge
        FixedList128Bytes<uint> joints;
        Vector3 pelvis;
        internal Vector3 Point;
        internal float Speed;
        internal byte Damage;

        internal LandingFrame(HarborWalk pilot) : this(pilot.Rig.Bones)
        {
            Point=pilot.Falls.StrikePoint;
            Speed=pilot.Falls.StrikeSpeed;
            Damage=(byte)pilot.Falls.Damage;
        }

        internal LandingFrame(Transform[] bones) : this()
        {
            pelvis=bones[0].localPosition;
            for(int i=0;i<Count;i++)
            {
                Quaternion rotation=bones[i].localRotation;
                joints.Add(QuaternionCompressor.CompressQuaternion(ref rotation));
            }
        }

        internal bool Valid => joints.Length==Count && pelvis.sqrMagnitude<100 &&
            Point.sqrMagnitude<1e10f && Speed>=0 && Speed<200 && Damage<=LandingHealth.Maximum;

        Quaternion Joint(int i)
        {
            Quaternion q=default;
            QuaternionCompressor.DecompressQuaternion(ref q,joints[i]);
            return float.IsNaN(q.w) || float.IsNaN(q.x) || float.IsNaN(q.y) || float.IsNaN(q.z)
                ? Quaternion.identity : q;
        }

        internal void Apply(Transform[] bones,in LandingFrame previous,float t)
        {
            bool blend=previous.joints.Length==Count;
            bones[0].localPosition=Vector3.Lerp(blend?previous.pelvis:bones[0].localPosition,pelvis,t);
            for(int i=0;i<Count;i++)
            {
                var start=blend?previous.Joint(i):bones[i].localRotation;
                bones[i].localRotation=Quaternion.Slerp(start,Joint(i),t);
            }
        }

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T:IReaderWriter
        {
            s.SerializeValue(ref pelvis);
            s.SerializeValue(ref Point);
            s.SerializeValue(ref Speed);
            s.SerializeValue(ref Damage);
            if(s.IsReader) joints.Clear();
            for(int i=0;i<Count;i++)
            {
                uint value=s.IsReader?0:joints[i];
                s.SerializeValue(ref value);
                if(s.IsReader) joints.Add(value);
            }
        }
    }
}
