using UnityEngine;

namespace Titanium.Harbor
{
    // Pose the existing skeleton, never resize or translate individual limbs.
    internal sealed class FallPose
    {
        readonly Transform[] b;
        readonly Transform root;
        readonly Quaternion[] source=new Quaternion[21];
        Vector3 start;

        internal FallPose(Transform[] bones)
        {
            b=bones;
            root=b[0].parent;
        }

        void Snapshot()
        {
            start=b[0].localPosition;
            for(int i=0;i<21;i++) source[i]=b[i].localRotation;
        }

        void Mix(float w)
        {
            b[0].localPosition=Vector3.Lerp(start,b[0].localPosition,w);
            for(int i=0;i<21;i++) b[i].localRotation=Quaternion.Slerp(source[i],b[i].localRotation,w);
        }

        void Local(int i,float pitch,float twist=0,float tilt=0) =>
            b[i].localRotation=Quaternion.Euler(pitch,twist,tilt);

        internal void Dive(float w,float time)
        {
            if(w<=0) return;
            Snapshot();
            float wind=Mathf.Sin(time*4.1f), ripple=Mathf.Sin(time*6.3f);
            b[0].localPosition=new Vector3(0,.84f,0);
            Local(0,91+wind*2,2*ripple,2*wind);
            Local(1,-6);
            Local(2,-9,2*ripple);
            Local(3,-14); Local(4,-18,5*wind);
            for(int side=0;side<2;side++)
            {
                int k=5+side*8,s=2*side-1;
                Local(k,0,-3*s,14*s);
                Local(k+1,8+4*ripple,12*s,(58+3*wind*s)*s);
                Local(k+2,-15,0,(70+4*ripple*s)*s);
                Local(k+3,8,18*s,-5*s);
                Local(k+4,8+3*wind*s,0,13*s);
                Local(k+5,45+9*ripple*s);
                Local(k+6,22); Local(k+7,0);
            }
            Mix(w);
        }

        // Inverse kinematics in the body frame. Keep the raised knee outside
        // the chest and let the rear boot roll onto its toe.
        void Plant(int i,Vector3 ankle,Vector3 pole,float pitch)
        {
            var hip=b[i];var knee=b[i+1];var foot=b[i+2];
            Vector3 target=root.TransformPoint(ankle);
            float a=knee.localPosition.magnitude,c=foot.localPosition.magnitude;
            Vector3 dir=(target-hip.position).normalized;
            float d=Mathf.Clamp(Vector3.Distance(hip.position,target),.15f,a+c-.0001f);
            float f=(a*a+d*d-c*c)/(2*d);
            var bend=Vector3.ProjectOnPlane(root.TransformDirection(pole),dir).normalized;
            var mid=dir*f+bend*Mathf.Sqrt(Mathf.Max(0,a*a-f*f));
            hip.rotation=Quaternion.FromToRotation(root.rotation*knee.localPosition,mid)*root.rotation;
            knee.rotation=Quaternion.FromToRotation(root.rotation*foot.localPosition,dir*d-mid)*root.rotation;
            foot.rotation=root.rotation*Quaternion.Euler(pitch,0,0);
            Local(i+3,-pitch*.65f);
        }

        internal void Brace(float amount,float compression,bool recovery=false)
        {
            if(amount<=0) return;
            Snapshot();
            float h=recovery ? .602f : Mathf.Lerp(.68f,.45f,compression);
            b[0].localPosition=new Vector3(.01f,h,-.055f);
            Local(0,recovery ? 2 : 10);
            Local(1,(recovery ? 36 : 26)+22*compression,4,-7*compression);
            Local(2,11+13*compression,-11,-6*compression);
            Local(3,-18);
            Local(4,-20-18*compression,3);
            Local(5,0,-6,-6);
            b[6].rotation=root.rotation*Quaternion.Euler(64,-4,-34);
            Local(7,-32); Local(8,3);
            Local(13,0,4,-9);
            b[14].rotation=root.rotation*Quaternion.Euler(9,0,2);
            Local(15,5); Local(16,-7);
            Plant(9,recovery ? new Vector3(-.19f,.118f,.186f) : new Vector3(-.22f,.101f,.335f),new Vector3(-.64f,0,1),0);
            Plant(17,recovery ? new Vector3(.17f,.234f,-.512f) : new Vector3(.197f,.212f,-.501f),Vector3.forward,63);
            Mix(amount);
        }
    }
}
