using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    sealed class FitCloth
    {
        const int Layers=7;
        const int Underarm=Layers;
        static float Blend(float a,float b,float y)=>SmoothStep(0,1,InverseLerp(a,b,y));

        readonly Vector3[] vertices;
        readonly int[] triangles;
        int count, trimmed;

        public FitCloth(Mesh mesh)
        {
            vertices=mesh.vertices;
            triangles=mesh.triangles;
            count=triangles.Length;
            var weights=mesh.boneWeights;
            var deltas=new Vector3[Layers+1][];
            for(int i=0;i<deltas.Length;i++) deltas[i]=new Vector3[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var v=vertices[i];
                float y=v.y, s=Sign(v.x);
                var w=weights[i];
                float sleeve=Arm(w.boneIndex0)*w.weight0+Arm(w.boneIndex1)*w.weight1
                    +Arm(w.boneIndex2)*w.weight2+Arm(w.boneIndex3)*w.weight3;
                // Blend smoothly across the shoulder and hem. Keep the original
                // collar and the head above it independent of the chest piece.
                float leg=1-Blend(.718f,.875f,y);
                float shin=Blend(.106f,.191f,y), thigh=Blend(.44f,.54f,y);
                float belt=Blend(.862f,.962f,y), chest=Blend(1.207f,1.30f,y);
                var line=new Vector3(s*leg*Lerp(.173f,.099f,y),y,-.014f);
                var tuck=(line-v)*Lerp(.46f,.33f,leg)*(1-sleeve)*(1-Blend(1.536f,1.605f,y));
                // Draw the hem clear of the gap between the thigh plates.
                float hem=Blend(.6f,.746f,y)*(1-Blend(.77f,.955f,y))*(1-sleeve);
                tuck.y+=hem*.116f;
                deltas[0][i]=tuck*(1-shin)+Vector3.up*(.065f-y)*.28f*(1-shin);
                deltas[1][i]=tuck*(shin-thigh);
                deltas[2][i]=tuck*(thigh-belt);
                deltas[3][i]=tuck*(belt-chest);
                deltas[4][i]=tuck*chest;
                float wrist=1-Blend(.92f,1.22f,y);
                var arm=new Vector3(s*Lerp(.297f,.254f,Blend(1.22f,1.5f,y)),y,Lerp(-.036f,.061f,wrist));
                // Compress only the hair behind the moving rim. Leave the
                // brow, eyes, nose and jaw still while the crown settles.
                float hair=Blend(1.68f,1.758f,y)*(1-Blend(.012f,.065f,v.z));
                float cap=Blend(1.78f,1.85f,y);
                deltas[6][i]=new Vector3(-v.x*.22f*hair,-.031f*cap,-v.z*.17f*hair);
                // In the supplied coat some of the inner sleeve shares the
                // chest weights. Gather that fabric high into the armhole
                // before lifting, instead of pulling out a triangular web.
                float seam=Blend(.015f,.2f,sleeve)*(1-Blend(.6f,.97f,sleeve));
                float gather=Blend(1.193f,1.243f,y)*(1-Blend(1.394f,1.46f,y))*seam;
                deltas[Underarm][i]=new Vector3(.014f*s,1.436f-y,0)*gather;
                // Lifting turns the sleeve's lateral axis upwards. Centre
                // the cloth on the raised gauntlet before the jaws close.
                deltas[5][i]=sleeve*((arm-v)*.58f+new Vector3(.046f*s,.024f,0)*wrist);
            }
            for(int i=0;i<deltas.Length;i++) mesh.AddBlendShapeFrame("Fit "+i,100,deltas[i],null,null);
        }

        // The suit's face uses the original street vertices in a different
        // order. Remap just the indices, keeping UV seams distinct. Replacing
        // the skinned mesh at lock can leave one frame with only the eyes.
        public int[] FaceIndices(Mesh suit,Vector2[] uv)
        {
            var face=suit.GetTriangles(1);
            var posed=suit.vertices;
            var tex=suit.uv;
            var lookup=new Dictionary<(Vector3,Vector2),int>();
            for(int i=0;i<vertices.Length;i++)
                if(vertices[i].y>1.45f) lookup[(vertices[i],uv[i])]=i;
            for(int i=0;i<face.Length;i++)
            {
                int index=face[i];
                // Keep the visible head if a replacement asset no longer matches.
                if(!lookup.TryGetValue((posed[index],tex[index]),out face[i])) return null;
            }
            return face;
        }

        static float Arm(int k) => k is >=6 and <=8 or >=14 and <=16 ? 1 : 0;

        public void Tuck(SkinnedMeshRenderer skin,float time)
        {
            for(int i=0;i<Layers;i++)
                skin.SetBlendShapeWeight(i,100*Blend(i==5?.48f:.64f,.825f,time-i*BayTools.Beat));

            skin.SetBlendShapeWeight(Underarm,100*Blend(.76f,1.08f,time-4*BayTools.Beat));

            // Trim deep inside fully seated plates only. One continuous layer
            // stays visible above the overlap, even during a dropped frame.
            if(trimmed<1 && time>=2*BayTools.Beat+.97f) Trim(skin,.68f);
            if(trimmed<2 && time>=5*BayTools.Beat+.854f) Trim(skin,1.496f);
        }

        void Trim(SkinnedMeshRenderer skin,float height)
        {
            int write=0;
            for(int i=0;i<count;i+=3)
            {
                int a=triangles[i], b=triangles[i+1], c=triangles[i+2];
                if(vertices[a].y<height && vertices[b].y<height && vertices[c].y<height) continue;
                triangles[write++]=a;
                triangles[write++]=b;
                triangles[write++]=c;
            }
            count=write;
            skin.sharedMesh.SetTriangles(triangles,0,count,0,false);
            trimmed++;
        }
    }
}
