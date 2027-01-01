using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Preserve the street rig and hide cloth only as its plate closes.
    // Work on the disposable fitting mesh. Each cut keeps a narrow collar
    // under the rim so a view along the seam cannot see through the pilot.
    sealed class FitCloth
    {
        const int Layers=5;
        public const int CrownLayer=Layers;
        readonly Vector3[] vertices;
        readonly int[] triangles;
        readonly int[] section;
        int count, trimmed;
        public readonly LowerWindow Lower;

        public FitCloth(SkinnedMeshRenderer skin,int[] face)
        {
            var mesh=skin.sharedMesh;
            vertices=mesh.vertices;
            triangles=mesh.triangles;
            count=triangles.Length;
            section=new int[vertices.Length];
            var weights=mesh.boneWeights;
            var crown=new Vector3[vertices.Length];
            var deltas=new Vector3[Layers][];
            for(int i=0;i<Layers;i++) deltas[i]=new Vector3[vertices.Length];
            for(int i=0;i<vertices.Length;i++)
            {
                var v=vertices[i];
                float y=v.y, x=Abs(v.x), s=Sign(v.x);
                var w=weights[i];
                float sleeve=Arm(w.boneIndex0)*w.weight0+Arm(w.boneIndex1)*w.weight1
                    +Arm(w.boneIndex2)*w.weight2+Arm(w.boneIndex3)*w.weight3;
                section[i]=6;
                // Let the shirt roll under the neck ring as the front bank
                // arrives. Keep the beard, ears and chin clear of the fold.
                if(y>1.558f && y<1.642f && x<.192f)
                {
                    float collar=Blend(1.558f,1.571f,y)*(1-Blend(1.599f,1.642f,y))
                        *(1-Blend(.049f,.077f,v.z));
                    float seam=1-Blend(.151f,.192f,x);
                    var folded=new Vector3(Clamp(.65f*v.x,-.052f,.052f),y,-.046f+.465f*(v.z+.046f));
                    deltas[4][i]=(folded-v)*(collar*seam);
                    // Let the soft material under the chin follow the lower
                    // lip. The retained face is explicitly excluded below.
                    float throat=Blend(1.597f,1.611f,y)*(1-Blend(1.618f,1.64f,y))
                        *Blend(.002f,.026f,v.z)*(1-Blend(.03f,.06f,x));
                    crown[i]=new Vector3(0,.009f,-.004f)*throat;
                    if(y<1.583f || (x>.132f && y<1.595f))section[i]=4;
                    continue;
                }
                if(y>1.593f && x<.12f)
                {
                    float hair=Blend(1.68f,1.758f,y)*(1-Blend(.012f,.065f,v.z));
                    float cap=Blend(1.792f,1.852f,y);
                    // Tuck the swept fringe under the crown, leaving the
                    // eyes, ears, nose and jaw at their original landmarks.
                    float fringe=Blend(1.796f,1.833f,y)*Blend(.016f,.066f,v.z);
                    crown[i]=new Vector3(-v.x*(.16f*hair+.18f*fringe+.14f*cap),
                        -.023f*cap-.009f*fringe,-v.z*.13f*hair-.032f*fringe);
                    float nape=Blend(1.64f,1.683f,y)*(1-Blend(1.70f,1.74f,y))
                        *(1-Blend(-.085f,-.032f,v.z));
                    crown[i]+=new Vector3(-.16f*v.x,0,.012f)*nape;
                    continue;
                }
                if(sleeve>.09f || y>1.125f && x>.235f)
                {
                    section[i]=5;
                    // Keep the free surface of the upper arm. Just the
                    // stitched inner gusset folds into the shoulder opening.
                    float inner=Blend(1.2f,1.3f,y)*(1-Blend(1.39f,1.46f,y))
                        *(1-Blend(.18f,.64f,sleeve));
                    deltas[4][i]=new Vector3(.023f*s,0,-.43f*(v.z+.03f))*inner;
                    float socket=Blend(.138f,.169f,x)*(1-Blend(.226f,.27f,x))
                        *Blend(1.215f,1.29f,y)*(1-Blend(1.39f,1.45f,y));
                    deltas[4][i]+=new Vector3(.051f*s,s<0 ? .054f : .041f,-.62f*(v.z+.025f))*socket;
                    continue;
                }

                // Use the same sloped knees, hip and waist as PlateCuts.
                // Only the edge of the cloth rolls inside the adjoining rim.
                var trunk=new Vector3(0,y,-.03f);
                void Band(int layer,float d)
                {
                    float cutoff=layer<3 ? .003f : layer==4 ? -.007f : -.014f;
                    if(d<cutoff) section[i]=Min(section[i],layer);
                    if(layer<3)
                    {
                        // Only points of a triangle straddling the sloped
                        // opening can remain below its rim. Roll that short
                        // edge up to the lip without scaling either leg.
                        if(d>-.04f && d<.001f)deltas[layer][i]=Vector3.up*(.001f-d);
                        return;
                    }
                    if(d<-.06f || d>.018f)return;
                    float fold=SmoothStep(0,1,InverseLerp(.018f,-.014f,d));
                    deltas[layer][i]=(trunk-v)*(.32f*fold);
                }
                Band(0,y-.132f+.10f*v.z);
                Band(1,y-.523f+.12f*v.z);
                Band(2,y-.816f-.21f*x);
                Band(3,y-1.184f-.19f*x);
                Band(4,y-1.59f);
                if(y>1.53f && x>.115f)section[i]=Min(section[i],5);
            }
            // The jaw and the top of the shirt share the same height band.
            // Exclude the actual face and matching UV splits from the shirt
            // fold so releasing the cloth at helmet lock cannot move the chin.
            if(face!=null)
            {
                var keep=new HashSet<Vector3>();
                foreach(int i in face) keep.Add(vertices[i]);
                for(int i=0;i<vertices.Length;i++)
                    if(vertices[i].y>1.55f && keep.Contains(vertices[i]))
                    {
                        deltas[4][i]=Vector3.zero;
                        if(vertices[i].y<1.69f)crown[i]=Vector3.zero;
                    }
            }
            Lower=new LowerWindow(skin,section,deltas);
            for(int i=0;i<Layers;i++)mesh.AddBlendShapeFrame("Rim "+i,100,deltas[i],null,null);
            mesh.AddBlendShapeFrame("Hair under helmet",100,crown,null,null);
        }

        static float Blend(float a,float b,float y)=>SmoothStep(0,1,InverseLerp(a,b,y));

        // The suit's face uses the original street vertices in a different
        // order. Remap just the indices, keeping UV seams distinct. Replacing
        // the skinned mesh at lock can leave one frame with only the eyes.
        public static int[] FaceIndices(Mesh suit,Mesh mesh)
        {
            var vertices=mesh.vertices;
            var uv=mesh.uv;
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

        public HandWindow PrepareHands(SkinnedMeshRenderer skin,Mesh pose)
        {
            FittingHands.Prepare(skin);
            // Match the raised pose, including the hand presentation.
            for(int i=0;i<=Layers+1;i++)skin.SetBlendShapeWeight(i,i==Layers?0:100);
            skin.BakeMesh(pose);
            for(int i=0;i<=Layers+1;i++)skin.SetBlendShapeWeight(i,0);
            return new HandWindow(skin,pose,section,Gusset);
        }

        public static float Fold(int layer,float t)=>layer<3 ? Blend(.562f,.629f,t) :
            layer==4 ? Blend(.581f,.675f,t) : Blend(.645f,.735f,t);

        public void Tuck(SkinnedMeshRenderer skin,float time,float lift)
        {
            for(int i=0;i<Layers;i++)
            {
                float t=time-i*BayTools.Beat;
                float fold=Fold(i,t);
                skin.SetBlendShapeWeight(i,100*fold);
            }
            skin.SetBlendShapeWeight(Layers,100*Blend(.597f,.721f,time-6*BayTools.Beat));
            skin.SetBlendShapeWeight(Layers+1,100*lift);
            while(trimmed<5 && time>=trimmed*BayTools.Beat+(trimmed==4?.671f:LowerWindow.Start))
                RemoveCovered(skin,trimmed++);
            Lower.Sample(time);
            float arm=time-5*BayTools.Beat;
            if(trimmed==5 && arm>=HandWindow.Start)RemoveCovered(skin,trimmed++);
        }

        // Both the jacket and the temporary sleeve mesh must retire the
        // same mixed triangles once the shoulder rim covers the gusset.
        bool Gusset(int a,int b,int c) =>
            Max(section[a],Max(section[b],section[c]))==5
            && Min(section[a],Min(section[b],section[c]))<=4
            && Min(vertices[a].y,Min(vertices[b].y,vertices[c].y))<1.37f;

        void RemoveCovered(SkinnedMeshRenderer skin,int closed)
        {
            int write=0;
            for(int i=0;i<count;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                if(closed==4 && Gusset(a,b,c))continue;
                if(section[a]<=closed && section[b]<=closed && section[c]<=closed)continue;
                triangles[write++]=a;
                triangles[write++]=b;
                triangles[write++]=c;
            }
            count=write;
            skin.sharedMesh.SetTriangles(triangles,0,count,0,false);
        }
    }
}
