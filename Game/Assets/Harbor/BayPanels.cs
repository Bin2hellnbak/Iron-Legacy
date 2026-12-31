using UnityEngine;
using System.Collections.Generic;

namespace Titanium.Harbor
{
    // The imported shell is one continuous skin. Separate its triangles in
    // bind space, then mount the posed pieces on individual local pivots.
    sealed class BayPanels
    {
        sealed class Panel
        {
            public Transform pivot, shell;
            public BayCassette drive;
            public Vector3 centre, normal, axis;
            public float start, angle, rate, arc;
            public int group, side;
        }
        readonly List<Panel> parts=new();
        readonly BayCassette.Stock stock=new();
        public int Latched { get; private set; }
        readonly SkinnedMeshRenderer skin;
        readonly Material finish;
        readonly Mesh clothes, liner;
        readonly GameObject rack;
        readonly Mesh face;
        readonly GameObject head;
        readonly List<int> visible=new();
        readonly int[][] layers;
        int covered;
        public int Count => parts.Count;
        public int Seated { get; private set; }
        public int IndexCount { get; private set; }

        // Low three bits select a detail inside one of the opposed jaws.
        static int Cut(int joint,Vector3 p)
        {
            int side=p.x>0?8:0;
            float h=p.y;
            bool front=p.z>-.024f;
            if(joint==21) return 7*16;
            if(joint==3 || joint==4)
                return 6*16+side+(h<1.646f?0:h>1.813f?3:front?2:1);
            if(joint>=13) joint-=8;
            if(joint>=11) return side+(p.y<.039f?0:p.z>.06f?3:p.z<-.078f?1:2);
            if(joint==10) return 16+side+(h>.44f?3:h<.20f?0:front?2:1);
            if(joint==9) return 32+side+(h<.61f?0:h>.818f?3:front?2:1);
            if(joint>=5) return 80+side+(h>1.38f?0:h>1.21f?1:h>1.105f?2:
                h>1.014f?3:h>.936f?4:h>.85f?5:6);
            if(h<1.211f) return 48+side+((h<1?0:h<1.11f?2:4)+(front?1:0));
            if(front && Mathf.Abs(p.x)<.072f && Mathf.Abs(h-1.438f)<.073f) return 64+7;
            return 64+side+((h<1.336f?0:h<1.50f?2:4)+(front?1:0));
        }

        public BayPanels(WalkerRig rig)
        {
            skin=rig.Skin;
            clothes=skin.sharedMesh;
            var suit=rig.Outfit.Plates;
            finish=rig.Outfit.Finish;
            finish.SetFloat("_Portrait",1);
            rack=new GameObject("MK3 plates");
            rack.transform.SetParent(skin.transform,false);
            var pose=new Mesh();
            skin.sharedMesh=suit;
            skin.BakeMesh(pose);
            skin.sharedMesh=clothes;
            var v=pose.vertices;
            var n=pose.normals;
            var t=pose.tangents;
            var uv=suit.uv;
            var rest=new List<Vector4>();
            suit.GetUVs(1,rest);
            var weights=suit.boneWeights;
            var tris=suit.GetTriangles(0);
            IndexCount=tris.Length;
            var bins=new SortedDictionary<int,List<int>>();
            for(int i=0;i<tris.Length;i+=3)
            {
                int a=tris[i],b=tris[i+1],c=tris[i+2];
                int joint=weights[a].boneIndex0;
                if(weights[b].boneIndex0==weights[c].boneIndex0) joint=weights[b].boneIndex0;
                int id=Cut(joint,(rest[a]+rest[b]+rest[c])/3);
                if(!bins.TryGetValue(id,out var bin)) bins[id]=bin=new List<int>();
                bin.Add(a); bin.Add(b); bin.Add(c);
            }
            foreach(var pair in bins)
            {
                int id=pair.Key, group=id/16, side=(id&8)==0?-1:1, detail=id%8;
                var ids=pair.Value;
                var map=new Dictionary<int,int>();
                var points=new List<Vector3>();
                var normals=new List<Vector3>();
                var tangents=new List<Vector4>();
                var tex=new List<Vector2>();
                var bind=new List<Vector4>();
                var bounds=new Bounds(v[ids[0]],Vector3.zero);
                for(int j=0;j<ids.Count;j++)
                {
                    int src=ids[j];
                    if(!map.TryGetValue(src,out int local))
                    {
                        map[src]=local=points.Count;
                        points.Add(v[src]); normals.Add(n[src]); tangents.Add(t[src]);
                        tex.Add(uv[src]); bind.Add(rest[src]); bounds.Encapsulate(v[src]);
                    }
                    ids[j]=local;
                }
                Vector3 centre=bounds.center;
                for(int j=0;j<points.Count;j++) points[j]-=centre;
                var mesh=new Mesh {name="MK3 "+group+" / "+side+" / "+detail};
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetTangents(tangents);
                mesh.SetUVs(0,tex); mesh.SetUVs(1,bind); mesh.SetTriangles(ids,0);
                var obj=new GameObject(mesh.name);
                var pivot=new GameObject("Carrier "+id).transform;
                pivot.SetParent(rack.transform,false);
                obj.transform.SetParent(pivot,false);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=finish;

                bool central=id==71||group==7;
                float face=group==3||group==4 ? (detail%2==0?-1:1) : Mathf.Clamp(centre.z*10,-1,1);
                Vector3 normal=central?Vector3.forward:new Vector3(side*.78f,group==6?.54f:.08f,face).normalized;
                // Pick a real surface point near the middle of the outer skin.
                // A bounds centre can land inside a hollow boot or glove.
                Vector3 outward=group==5 ? new Vector3(.2f*side,.42f,1).normalized : normal;
                Vector3 target=outward*bounds.extents.magnitude;
                Vector3 anchor=points[0];
                foreach(var point in points)
                    if((point-target).sqrMagnitude<(anchor-target).sqrMagnitude) anchor=point;
                var drive=new BayCassette(pivot,obj.transform,stock,anchor,outward,bounds.size.magnitude,id);
                parts.Add(new Panel{pivot=pivot,shell=obj.transform,drive=drive,centre=centre,normal=outward,group=group,side=side,
                    axis=group==7?Vector3.right:Vector3.Cross(normal,detail%2==0?Vector3.up:Vector3.forward).normalized,
                    angle=group==7?-49:(detail%2==0?1:-1)*(19+id*13%23),
                    rate=1+.025f*(id*11%7), arc=.046f+.013f*(id*5%8),
                    start=group*BayTools.Beat+.028f*detail+(side>0?.054f:0)});
            }
            // Use the same unscaled face as the wearable open helmet.
            face=pose;
            face.subMeshCount=1;
            face.SetTriangles(suit.GetTriangles(1),0);
            head=new GameObject("Inside helmet");
            head.transform.SetParent(rack.transform,false);
            head.AddComponent<MeshFilter>().sharedMesh=face;
            head.AddComponent<MeshRenderer>().sharedMaterial=skin.sharedMaterial;
            head.SetActive(false);
            // Retire covered fabric under the metal without distorting the
            // pilot, the eyes or the source mesh. Keep overlap at the seams.
            liner=Object.Instantiate(clothes);
            var dressed=liner.vertices;
            var w=liner.boneWeights;
            var layer=new List<int>[8];
            for(int j=0;j<layer.Length;j++) layer[j]=new List<int>();
            var cloth=liner.triangles;
            for(int i=0;i<cloth.Length;i+=3)
            {
                int a=cloth[i],b=cloth[i+1],c=cloth[i+2];
                var centre=(dressed[a]+dressed[b]+dressed[c])/3;
                int bone=w[a].boneIndex0;
                int part=Cut(bone,centre)/16;
                if(bone==0 && centre.y<.837f) part=2;
                if(part==1 && centre.y<.165f) part=0;
                layer[part].Add(a); layer[part].Add(b); layer[part].Add(c);
            }
            layers=new int[8][];
            for(int i=0;i<8;i++) layers[i]=layer[i].ToArray();
            skin.sharedMesh=liner;
        }

        public void Sample(float time,BayTools tools)
        {
            Seated=Latched=0;
            foreach(var p in parts)
            {
                float t=(time-p.start)*p.rate;
                if(t<0) {p.pivot.gameObject.SetActive(false);continue;}
                if(!p.pivot.gameObject.activeSelf) p.pivot.gameObject.SetActive(true);
                if(t>=.92f) Seated++;
                // The outer lid stays cocked while the two catches slide home.
                float open=1-Ease(.48f,.83f,t);
                p.shell.localPosition=(p.normal*.093f+Vector3.up*.041f)*open;
                p.shell.localRotation=Quaternion.AngleAxis(p.angle*.85f*open,p.axis);
                float slide=1-Ease(.06f,.61f,t);
                float latch=1-Ease(.56f,.78f,t);
                float seat=Ease(.77f,.84f,t)-Ease(.84f,.92f,t);
                float turn=1-Ease(.22f,.74f,t);
                var feed=p.group==7 ? new Vector3(0,.76f,.28f) :
                    new Vector3(p.side*(1.51f-Mathf.Abs(p.centre.x)),.16f,-.33f);
                var clearance=p.normal*(.148f*latch+.006f*seat);
                // Pass the body on the outside of the leading edge, then
                // close the jaws transversely for the last few centimetres.
                float curve=Mathf.Sin(Mathf.PI*slide);
                var pass=p.group==7 ? Vector3.forward*.19f :
                    Vector3.up*p.arc + Vector3.forward*(p.normal.z*.31f);
                var offset=feed*slide+clearance+pass*curve;
                p.pivot.localPosition=p.centre+offset;
                p.pivot.localRotation=Quaternion.AngleAxis(p.angle*turn+seat*1.1f,p.axis);
                p.pivot.localScale=Vector3.one*Ease(0,.095f,t);
                if(!p.drive.Closed) p.drive.Advance(t,tools.Feed(p.side,p.group==7));
                if(p.drive.Closed) Latched++;
            }
            while(covered<7 && time>=covered*BayTools.Beat+(covered==5?1f:.94f))
            {
                covered++;
                visible.Clear();
                for(int i=covered;i<layers.Length;i++) visible.AddRange(layers[i]);
                liner.SetTriangles(visible,0,false);
                if(covered==7) head.SetActive(true);
            }
        }
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Release()
        {
            rack.SetActive(false);
            skin.sharedMesh=clothes;
            finish.SetFloat("_Portrait",0);
            foreach(var p in parts) Object.Destroy(p.shell.GetComponent<MeshFilter>().sharedMesh);
            stock.Release();
            Object.Destroy(rack);
            Object.Destroy(liner);
            Object.Destroy(face);
        }
    }
}
