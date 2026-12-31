using UnityEngine;

namespace Titanium.Harbor
{
    // Verlet ragdoll. The solver moves joint centres, then drives rotations on
    // the original rig. Soft cross braces limit shoulder and knee inversion.
    internal sealed class LandingRagdoll
    {
        const int N=21;
        readonly Transform[] b;
        readonly int[] parent={-1,0,1,2,3,2,5,6,7,0,9,10,11,2,13,14,15,0,17,18,19};
        readonly int[] tip={1,2,3,4,-1,6,7,8,-1,10,11,12,-1,14,15,16,-1,18,19,20,-1};
        readonly float[] radius={.175f,.154f,.182f,.116f,.158f,.119f,.115f,.08f,.076f,
            .153f,.127f,.111f,.078f,.119f,.115f,.08f,.076f,.153f,.127f,.111f,.078f};
        readonly Vector3[] p=new Vector3[N], prev=new Vector3[N], rest=new Vector3[N];
        readonly Quaternion[] seed=new Quaternion[N], recovery=new Quaternion[N];
        readonly float[] floor=new float[N];
        float baseY, approach;
        Vector3 velocity;
        int first;
        internal bool Touching => approach<=0;
        internal Vector3 Contact => p[first]-Vector3.up*radius[first];

        internal LandingRagdoll(Transform[] bones) => b=bones;

        internal void Begin(Vector3 speed)
        {
            timer=0;
            baseY=b[0].parent.position.y;
            velocity=speed;
            approach=float.PositiveInfinity;
            for(int i=0;i<N;i++)
            {
                p[i]=rest[i]=b[i].position;
                seed[i]=b[i].rotation;
                Vector3 spin=Vector3.Cross(b[0].parent.forward*1.5f+b[0].parent.right*1.1f,p[i]-p[0]);
                // The capsule stops above the prone body. Keep its full incoming
                // speed up to the first actual joint contact. The remaining
                // energy after that strike drives the constrained links.
                float distance=p[i].y-Support(i);
                float delay=Mathf.Max(0,distance)/Mathf.Max(.01f,-speed.y);
                if(delay<approach) { first=i; approach=delay; }
                Vector3 residual=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(speed,Vector3.up),4);
                residual.y=Mathf.Max(-6.4f,speed.y*.46f);
                prev[i]=p[i]-(residual+spin)/100;
            }
        }

        void Link(int i,int j,float stiffness)
        {
            Vector3 delta=p[j]-p[i];
            float length=delta.magnitude;
            if(length<.0001f)return;
            var shift=delta*(.5f*stiffness*(1-(rest[j]-rest[i]).magnitude/length));
            p[i]+=shift;
            p[j]-=shift;
        }

        float Support(int i)
        {
            var sample=p[i];
            sample.y=baseY+.68f;
            float ground=baseY;
            if(Physics.Raycast(sample,Vector3.down,out var hit,1.52f,1,QueryTriggerInteraction.Ignore))
                ground=hit.point.y;
            return ground+radius[i];
        }

        void Integrate()
        {
            for(int i=0;i<N;i++)
            {
                Vector3 x=p[i];
                Vector3 delta=(x-prev[i])*.986f;
                prev[i]=x;
                p[i]+=delta+Vector3.down*.0015f;
                floor[i]=Support(i);
                if(p[i].y<=floor[i])
                {
                    prev[i].x+=delta.x*.29f;
                    prev[i].z+=delta.z*.29f;
                    prev[i].y=floor[i]+Mathf.Min(0,delta.y)*.15f;
                }
            }
            for(int k=0;k<7;k++)
            {
                for(int i=1;i<N;i++)
                {
                    Link(parent[i],i,1);
                    int grand=parent[parent[i]];
                    if(grand>=0) Link(grand,i,.32f);
                }
                Link(6,14,.91f); Link(9,17,.95f);
                Link(6,17,.74f); Link(14,9,.74f);
                Link(10,18,.21f); Link(7,15,.15f);
                Link(0,4,.63f); Link(0,7,.1f); Link(0,15,.1f);
                for(int i=0;i<N;i++) p[i].y=Mathf.Max(floor[i],p[i].y);
            }
        }

        // A spherical blend from prone to kneeling can swing a tucked toe
        // through the ground. Rotate the leg links about their own pivots,
        // preserving both bone lengths and the orientation of the boot.
        void ClearGround(int joint,float clearance,int side)
        {
            Transform start=b[joint], end=b[joint+1];
            Vector3 link=end.position-start.position;
            float floorY=baseY+clearance;
            if(end.position.y>=floorY) return;
            float y=Mathf.Clamp(floorY-start.position.y,-link.magnitude,link.magnitude);
            float span=Mathf.Sqrt(Mathf.Max(0,link.sqrMagnitude-y*y));
            Vector3 horizontal=Vector3.ProjectOnPlane(link,Vector3.up);
            if(horizontal.sqrMagnitude<.008f)
                horizontal+=b[0].parent.right*(side*.11f);
            Vector3 goal=horizontal.normalized*span+Vector3.up*y;
            start.rotation=Quaternion.FromToRotation(link,goal)*start.rotation;
        }

        void ClearLeg(int leg,int side)
        {
            Transform ankle=b[leg+2];
            Quaternion angle=ankle.rotation;
            // The heel, ball and toe have different heights during rollover.
            Vector3 sole=angle*Vector3.down*.098f;
            float pitch=(angle*Vector3.forward).y;
            float depth=-sole.y+Mathf.Max(-.2f*pitch,.074f*pitch);
            ClearGround(leg,.132f,side);
            ClearGround(leg+1,Mathf.Max(.103f,depth),side);
            ankle.rotation=angle;
        }

        // During the short get-up, joint limits alone cannot account for
        // shoe soles and bent fingers. Reuse one scratch mesh to put the
        // actual lowest surface on the landing plane, then release it.
        Mesh contact;
        SkinnedMeshRenderer skin;
        internal void Release()
        {
            if(contact) Object.Destroy(contact);
            contact=null;
        }

        float timer;
        internal void Pose(float dt,float weight)
        {
            // Fractional time counts even when a frame is shorter than one solver tick.
            if(approach>0)
            {
                float step=Mathf.Min(approach,dt);
                approach-=step;
                dt-=step;
                for(int i=0;i<N;i++)
                {
                    p[i]+=velocity*step;
                    prev[i]+=velocity*step;
                }
            }
            timer+=dt;
            while(timer>=.01f)
            {
                Integrate();
                timer-=.01f;
            }
            for(int i=0;i<N;i++) recovery[i]=b[i].localRotation;
            b[0].position=Vector3.Lerp(b[0].position,p[0]+Vector3.up*(approach>0 ? 0 : .016f),weight);
            for(int i=0;i<N;i++)
            {
                int j=tip[i];
                var target=seed[i];
                if(j>=0) target=Quaternion.FromToRotation(rest[j]-rest[i],p[j]-p[i])*target;
                // Preserve hip roll as well as pitch, so the lower leg does
                // not inherit the twist of the spine on an oblique impact.
                if(i==0)
                {
                    Vector3 axis=(p[1]-p[0]).normalized;
                    Vector3 hips=Vector3.ProjectOnPlane(p[17]-p[9],axis);
                    Vector3 right=Vector3.ProjectOnPlane(target*Vector3.right,axis);
                    float roll=Mathf.Clamp(Vector3.SignedAngle(right,hips,axis),-22,22);
                    target=Quaternion.AngleAxis(roll,axis)*target;
                }
                b[i].rotation=target;
                b[i].localRotation=Quaternion.Slerp(recovery[i],b[i].localRotation,weight);
            }
            if(weight>0 && weight<1)
            {
                ClearLeg(9,-1);
                ClearLeg(17,1);
                if(!contact)
                {
                    contact=new Mesh {name="Get-up support"};
                    contact.MarkDynamic();
                    skin=b[0].parent.GetComponent<SkinnedMeshRenderer>();
                }
                skin.BakeMesh(contact);
                contact.RecalculateBounds();
                float offset=Mathf.Clamp(.003f-contact.bounds.min.y,-.11f,.06f);
                b[0].position+=Vector3.up*offset;
            }
            else if(weight<=0 && contact) Release();
        }
    }
}
