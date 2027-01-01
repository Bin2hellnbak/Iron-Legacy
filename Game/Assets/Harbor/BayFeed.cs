using UnityEngine;
using static UnityEngine.Mathf;
using static Titanium.Harbor.BayTools;

namespace Titanium.Harbor
{
    // A bank stays on the same slide from storage to pickup. Front and
    // rear shells use opposite shelves. Gloves load from the side, the
    // visor from above. Nothing on the pilot is parented to a moving tool.
    sealed class BayFeed
    {
        readonly Transform beam, piston, shoe;
        readonly Vector3 axis, dock, shift, target;
        readonly float launch;
        float last=float.NaN;

        static float S(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public BayFeed(Transform rack,BayCassette.Stock stock,int group,int side,int face,bool glove)
        {
            var root=new GameObject("Magazine "+group+" "+side+" "+face).transform;
            root.SetParent(rack,false);
            launch=group==5 ? BayPose.Ready : group*BayPose.Shot;
            float y=group switch {0=>.194f,1=>.45f,2=>.69f,3=>1.15f,4=>1.50f,5=>1.51f,_=>2.32f};
            float tier=group switch {0=>.19f,1=>.54f,2=>.99f,3=>1.42f,4=>1.91f,5=>2.45f,_=>3.01f};
            float x=group switch {5=>.934f,6=>1.131f,_=>group>=3?1.43f:1.535f};
            float depth=group switch {3 or 4=>1.06f,5=>.563f,6=>.46f,_=>.70f};
            axis=Vector3.forward*face;
            target=new Vector3(side*x,y,face*depth);
            dock=new Vector3(side*1.51f,tier,face*2.21f);
            if(glove)
            {
                axis=Vector3.right*side;
                target=new Vector3(side*1.458f,1.412f,.054f);
                dock=new Vector3(side*2.36f,1.412f,.054f);
            }
            if(group==7)
            {
                axis=Vector3.up;
                target=new Vector3(0,2.715f,.51f);
                dock=new Vector3(0,3.317f,.51f);
            }
            shift=dock-target;
            Piece(root,"Socket",stock.frame,dock+axis*.095f,new(.118f,.116f,.177f));
            beam=Piece(root,"Tube",stock.frame,Vector3.zero,Vector3.one);
            piston=Piece(root,"Slide rod",stock.steel,Vector3.zero,Vector3.one);
            shoe=Piece(root,"Shuttle",stock.brass,Vector3.zero,new(.071f,.052f,.062f));
            Piece(shoe,"Status",stock.lamp,-.502f*axis,new(.56f,.21f,.48f));
        }

        public static void Racks(Transform rack,Material frameMetal,Material steel)
        {
            var frame=new GameObject("Magazine frame").transform;
            frame.SetParent(rack,false);
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    var rail=new Vector3(i*1.51f,1.624f,j*2.40f);
                    Piece(frame,"Column",frameMetal,rail,new(.128f,3.248f,.096f));
                    Piece(frame,"Track",steel,rail-Vector3.forward*(j*.05f),new(.036f,3.23f,.014f));
                    Piece(frame,"Plinth",frameMetal,new(rail.x,.07f,rail.z),new(.26f,.25f,.31f));
                }
                Piece(frame,"Overhead rail",frameMetal,new(i*1.51f,3.286f,0),new(.14f,.096f,4.89f));
                Piece(frame,"Outrigger",steel,new(i*2.214f,1.412f,.054f),new(.47f,.086f,.09f));
            }
            Piece(frame,"Bridge",frameMetal,new(0,3.45f,.51f),new(3.15f,.108f,.142f));
            for(int i=-1;i<=1;i+=2)
                Piece(frame,"Riser",steel,new(i*1.51f,3.356f,.51f),new(.094f,.21f,.10f));
        }

        public Vector3 Axis=>axis;
        public Vector3 Tip=>shoe.localPosition;

        public Transform Fork(Vector3 socket, BayCassette.Stock stock)
        {
            // A transverse support ends in a short magnetic stud on the casting.
            Vector3 delta=socket-target;
            var pivot=new GameObject("Pickup").transform;
            pivot.SetParent(shoe.parent,false);
            var bar=Piece(pivot,"Yoke",stock.steel,Vector3.zero,Vector3.one);
            var pin=Piece(pivot,"Stud",stock.brass,Vector3.zero,Vector3.one);
            var bend=delta-axis*Vector3.Dot(delta,axis);
            Gauntlet.Span(bar,Vector3.zero,bend,.012f);
            Gauntlet.Span(pin,bend,delta,.009f);
            return pivot;
        }

        public Vector3 Sample(float elapsed,float phase,Transform fork)
        {
            float t=elapsed-launch;
            // The main drive is at full extension before the fork withdraws.
            float outstroke=S(-1.35f,-.028f,t);
            float unload=S(.037f,.162f,phase);
            float reach=outstroke*(1-unload);
            var back=shift*(1-reach);
            if(last!=reach)
            {
                last=reach;
                var basePoint=dock+axis*.062f;
                var tip=target+back;
                var joint=Vector3.Lerp(basePoint,tip,.52f);
                Gauntlet.Span(beam,basePoint,joint,.046f);
                Gauntlet.Span(piston,joint,tip,.025f);
                shoe.localPosition=tip;
            }
            if(fork)fork.localPosition=shoe.localPosition;
            return back;
        }
    }
}
