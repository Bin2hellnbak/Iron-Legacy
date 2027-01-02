using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Both supplied meshes have wrists but no finger joints. These pivots
    // are in the raised fitting pose, in metres from the pilot's origin.
    // Work in positive X and mirror the result for the other hand.
    static class FittingHands
    {
        static float Ease(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));

        static void Bend(ref Vector3 p,ref Quaternion basis,Vector3 pivot,float degrees)
        {
            var q=Quaternion.AngleAxis(degrees,Vector3.forward);
            p=pivot+q*(p-pivot);
            basis=q*basis;
        }

        static Vector3 Present(Vector3 v,out Quaternion basis)
        {
            float side=Sign(v.x),x=Abs(v.x);
            basis=Quaternion.identity;
            var p=new Vector3(x,v.y,v.z);
            float palm=Ease(.748f,.80f,x);
            var wrist=new Vector3(.774f,1.36f,.054f);
            basis=Quaternion.AngleAxis(-20*palm,Vector3.right);
            p=wrist+basis*(p-wrist);
            float thumb=Ease(.862f,.841f,x)*Ease(.071f,.084f,p.z)*Ease(1.348f,1.32f,p.y);
            Bend(ref p,ref basis,new(.884f,1.305f,0),3*Ease(1.323f,1.281f,p.y)*Ease(.853f,.883f,x)*(1-thumb));
            Bend(ref p,ref basis,new(.861f,1.338f,0),37*Ease(.837f,.879f,x)*(1-thumb));
            Bend(ref p,ref basis,new(.795f,1.33f,0),-19*thumb);
            p+=thumb*new Vector3(-.011f,.003f,.008f);
            Bend(ref p,ref basis,wrist,11*palm);
            Bend(ref p,ref basis,new(.21f,1.47f,0),(side>0?5.75f:6.67f)*Ease(.21f,.41f,x));
            // Blend the sleeve centre line towards the line between
            // shoulder and cuff. Preserve the ends for the glove fixtures.
            float elbow=Ease(.244f,.474f,p.x)*(1-Ease(.474f,.735f,p.x));
            p.z+=.044f*elbow;
            p.y-=.008f*elbow;
            p.x*=side;
            basis.y*=side;
            basis.z*=side;
            return p;
        }

        // Recover the displacement in bind space through the blended skin
        // matrix. The original wearable and the flight palm stay untouched.
        public static void Prepare(SkinnedMeshRenderer skin)
        {
            var mesh=skin.sharedMesh;
            var vertices=mesh.vertices;
            var weights=mesh.boneWeights;
            var bones=skin.bones;
            var pose=mesh.bindposes;
            for(int j=0;j<bones.Length;j++)
                pose[j]=skin.transform.worldToLocalMatrix*bones[j].localToWorldMatrix*pose[j];
            var surface=new HandSurface();
            var fingers=new System.Collections.Generic.List<(int vertex,Matrix4x4 inverse)>();
            var delta=new Vector3[vertices.Length];
            var tilt=mesh.normals;
            for(int i=0;i<vertices.Length;i++)
            {
                var n=tilt[i];
                tilt[i]=Vector3.zero;
                var bw=weights[i];
                if(bw.boneIndex0 is not (6 or 7 or 8 or 14 or 15 or 16))continue;
                var matrix=pose[bw.boneIndex0];
                if(bw.weight0<.9999f)
                    for(int j=0;j<16;j++)
                        matrix[j]=matrix[j]*bw.weight0+pose[bw.boneIndex1][j]*bw.weight1+
                            pose[bw.boneIndex2][j]*bw.weight2+pose[bw.boneIndex3][j]*bw.weight3;
                var p=matrix.MultiplyPoint3x4(vertices[i]);
                if(Abs(p.x)<.21f)continue;
                var opened=Present(p,out var rotation);
                var inv=matrix.inverse;
                if(Abs(p.x)>.744f)
                {
                    surface.Add(i,p,opened,rotation);
                    fingers.Add((i,inv));
                }
                delta[i]=inv.MultiplyVector(opened-p);
                tilt[i]=inv.MultiplyVector(rotation*matrix.MultiplyVector(n)).normalized-n;
            }
            surface.Solve(mesh.triangles);
            foreach(var (index,inv) in fingers) delta[index]+=inv.MultiplyVector(surface.Offset(index));
            mesh.AddBlendShapeFrame("Present hands",100,delta,tilt,null);
        }

        public static float Seam(Vector3 p)=>p.y-(p.x<0?1.431f:1.418f)+.17f*(p.z-.07f);

        // Signed distances for both the armour cuts and the visible pilot.
        public static float Wrist(Vector3 p)=>Abs(p.x)-.17f*(p.y-1.45f)-.742f;
        public static float Sleeve(Vector3 p)=>p.z+.035f-.25f*Max(0,Wrist(p)+.212f);
        public static float Thumb(Vector3 p)=>p.y-(p.x<0?1.431f:1.418f)-.51f*(p.z-.11f)+.014f
            +1.25f*Max(0,Abs(p.x)-.855f);

        public static Vector3 Open(Vector3 v,float amount,out Quaternion basis)
        {
            basis=Quaternion.identity;
            float side=Sign(v.x),x=Abs(v.x),y=v.y;
            float dx=side>0?.022f:0,dy=side>0?-.013f:0;
            var p=new Vector3(x,y,v.z);
            float thumb=Ease(.823f+dx,.797f+dx,x)*Ease(.081f,.107f,v.z)*Ease(1.43f+dy,1.39f+dy,y);
            float fingers=Ease(.801f+dx,.845f+dx,x);
            // Below the web there is air between the thumb and index.
            // A continuous ramp here would stretch the tip of the thumb.
            if(y<1.389f+dy) fingers=x>(side>0?.851f:.820f)?1:0;
            fingers*=amount;
            Bend(ref p,ref basis,new(.877f+dx,1.352f+dy,0),39*Ease(1.376f+dy,1.335f+dy,y)*fingers);
            Bend(ref p,ref basis,new(.864f+dx,1.394f+dy,0),36*Ease(1.419f+dy,1.366f+dy,y)*fingers);
            Bend(ref p,ref basis,new(.829f+dx,1.435f+dy,0),43*fingers);
            Bend(ref p,ref basis,new(.781f+dx,1.415f+dy,0),(side>0?25:44)*thumb*amount);
            p+=thumb*amount*new Vector3(side>0?.004f:.014f,side>0?.007f:-.01f,-.012f);
            // Blend the sleeve centre line towards the line between
            // shoulder and cuff. Preserve the ends for the glove fixtures.
            float elbow=Ease(.244f,.474f,p.x)*(1-Ease(.474f,.735f,p.x));
            p.z+=.044f*elbow;
            p.y-=.008f*elbow;
            p.x*=side;
            basis.z*=side;
            return p;
        }
    }
}
