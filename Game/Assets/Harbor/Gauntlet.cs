using UnityEngine;
using static UnityEngine.Mathf;
using static Titanium.Harbor.BayTools;

namespace Titanium.Harbor
{
    // A three-jaw fixture carries the open glove. The palm bed arrives
    // first, then the thumb gate, then the cover over the knuckles.
    sealed class Gauntlet
    {
        public const float Standoff=.21f;
        readonly Transform carrier;
        readonly Mesh relaxed;
        readonly MeshRenderer whole;
        readonly Vector3 centre;
        readonly Vector3[] rest, normals, pose, tilt, correction;
        readonly Leaf[] leaves=new Leaf[3];
        readonly Transform hub;
        bool closed;
        float last;

        sealed class Leaf
        {
            public Mesh mesh;
            public Transform plate, clevis, stem, ram, plunger;
            public Vector3 home, contact;
        }

        static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public Gauntlet(PlateCuts source,int id,Transform pivot,MeshRenderer renderer,
            PlateShell plate,BayCassette.Stock stock)
        {
            carrier=pivot;
            whole=renderer;
            centre=plate.centre;
            relaxed=plate.mesh;
            rest=relaxed.vertices;
            normals=relaxed.normals;
            pose=new Vector3[rest.Length];
            tilt=new Vector3[rest.Length];
            var surface=new HandSurface();
            correction=new Vector3[rest.Length];
            int[] triangles=relaxed.GetTriangles(0);
            int count=0;
            foreach(int i in triangles)count=Max(count,i+1);
            for(int i=0;i<count;i++)
            {
                Vector3 p=centre+rest[i];
                var opened=FittingHands.Open(p,1,out var basis);
                surface.Add(i,p,opened,basis);
            }
            surface.Solve(triangles);
            for(int i=0;i<count;i++)
            {
                correction[i]=surface.Offset(i);
                correction[i+count]=correction[i];
            }
            var split=new PlateCuts(source,id,correction);
            hub=new GameObject("Wrist fixture").transform;
            hub.SetParent(carrier,false);
            for(int i=0;i<leaves.Length;i++)
            {
                var part=new PlateShell(split,id,split.bins[i]);
                var obj=new GameObject(i==0?"Palm bed":i==1?"Knuckle cover":"Thumb gate");
                obj.transform.SetParent(carrier,false);
                obj.AddComponent<MeshFilter>().sharedMesh=part.mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterials=whole.sharedMaterials;
                var dir=i==0?Vector3.down:i==1?Vector3.up:Vector3.forward;
                var jaw=new GameObject("Slide "+i).transform;
                jaw.SetParent(hub,false);
                Piece(jaw,"Pad",stock.frame,Vector3.zero,new(.034f,.009f,.026f));
                Piece(jaw,"Key",stock.brass,new(0,.006f,0),new(.027f,.005f,.017f));
                var stem=Piece(hub,"Guide",stock.frame,Vector3.zero,Vector3.one);
                var ram=Piece(hub,"Piston",stock.steel,Vector3.zero,Vector3.one);
                Piece(ram,"Seal",stock.brass,new(0,.32f,0),new(1.25f,.075f,1.25f));
                var plunger=Piece(hub,"Return",stock.steel,Vector3.zero,Vector3.one);
                Piece(plunger,"Bush",stock.frame,new(0,-.3f,0),new(1.45f,.34f,1.45f));
                // Load the wrist end of the casting. The distal fingers
                // are thinner and leave no room for the returning slides.
                var load=dir*part.mesh.bounds.extents.magnitude;
                load.x=Sign(centre.x)*(i==2?.837f:.797f)-part.centre.x;
                var contact=Vector3.zero;
                float best=float.PositiveInfinity;
                var points=part.mesh.vertices;
                foreach(int k in part.mesh.GetTriangles(0))
                {
                    var diff=points[k]-load;
                    float cost=diff.sqrMagnitude+diff.x*diff.x*5;
                    if(cost>=best)continue;
                    best=cost;
                    contact=load+diff;
                }
                leaves[i]=new Leaf {plate=obj.transform,mesh=part.mesh,home=part.centre-centre,
                    contact=contact,clevis=jaw,stem=stem,ram=ram,plunger=plunger};
            }
            whole.enabled=false;
        }

        internal static void Span(Transform link,Vector3 a,Vector3 b,float width)
        {
            var v=b-a;
            link.localPosition=.5f*(a+b);
            link.localScale=new(width,v.magnitude,width);
            if(v.sqrMagnitude>1e-9f) link.localRotation=Quaternion.FromToRotation(Vector3.up,v);
        }

        // The hand opening and the three actual jaws use one clock.
        public static float Opening(int i,float t)
        {
            float seat=i==0?.60f*S(.405f,.614f,t)+.40f*S(.626f,.70f,t):
                i==1?.66f*S(.46f,.647f,t)+.34f*S(.651f,.719f,t):
                .60f*S(.463f,.636f,t)+.40f*S(.642f,.71f,t);
            return 1-seat;
        }

        public void Sample(float t,Vector3 wrist)
        {
            if(!closed && t>=.754f)
            {
                closed=true;
                whole.enabled=true;
                foreach(var leaf in leaves)leaf.plate.gameObject.SetActive(false);
            }
            float release=S(.754f,.891f,t);
            if(release<1)
            {
                var root=carrier.InverseTransformPoint(wrist);
                for(int i=0;i<leaves.Length;i++)
                {
                    var leaf=leaves[i];
                    var dir=i==0?Vector3.down:i==1?Vector3.up:Vector3.forward;
                    var travel=i==0?Vector3.down*.124f:i==1?Vector3.up*.132f:new Vector3(0,-.095f,.116f);
                    leaf.plate.localPosition=leaf.home+travel*Opening(i,t);
                    var tip=leaf.plate.localPosition+leaf.contact+dir*(.005f+S(0,.35f,release)*.047f);
                    var shoe=tip+dir*.054f;
                    var knee=new Vector3(root.x,shoe.y,shoe.z);
                    shoe=Vector3.Lerp(shoe,knee,S(.3f,.85f,release));
                    tip=Vector3.Lerp(tip,shoe,S(0,.3f,release));
                    float park=S(.85f,1,release);
                    tip=Vector3.Lerp(tip,root,park);
                    shoe=Vector3.Lerp(shoe,root,park);
                    knee=Vector3.Lerp(knee,root,park);
                    leaf.clevis.localPosition=tip;
                    leaf.clevis.localRotation=Quaternion.FromToRotation(Vector3.up,dir);
                    Span(leaf.stem,root,knee,.021f);
                    Span(leaf.ram,knee,shoe,.012f);
                    Span(leaf.plunger,shoe,tip,.011f);
                }
            }
            else if(hub.gameObject.activeSelf)hub.gameObject.SetActive(false);
            if(!closed)return;
            float amount=1-S(.891f,1.147f,t);
            if(amount==last)return;
            last=amount;
            for(int i=0;i<rest.Length;i++)
            {
                pose[i]=FittingHands.Open(centre+rest[i],amount,out var turn)-centre+correction[i]*amount;
                tilt[i]=turn*normals[i];
            }
            relaxed.vertices=amount>0?pose:rest;
            relaxed.normals=amount>0?tilt:normals;
            relaxed.RecalculateBounds();
        }

        public void Release()
        {
            foreach(var leaf in leaves)Object.Destroy(leaf.mesh);
        }
    }
}
