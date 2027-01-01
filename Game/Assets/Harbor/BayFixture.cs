using UnityEngine;
using static UnityEngine.Mathf;
using static Titanium.Harbor.BayTools;

namespace Titanium.Harbor
{
    // One reusable routing frame per wrist. The long cylinders feed a common
    // saddle. Only short plungers run from its rails to the individual catches.
    sealed class BayFixture
    {
        readonly Transform rack,frame,stem,beam;
        readonly Transform[] rails=new Transform[2];
        readonly Transform[] shoes=new Transform[2];
        readonly Transform[] forks=new Transform[2];
        readonly Vector3[] feet=new Vector3[2];
        readonly int side;
        int group;

        public BayFixture(Transform rack,int side,BayCassette.Stock stock)
        {
            this.rack=rack;
            this.side=side;
            frame=new GameObject("Travelling saddle").transform;
            frame.SetParent(rack,false);
            stem=Piece(frame,"Feed",stock.steel,Vector3.zero,Vector3.one);
            Piece(stem,"Cylinder",stock.frame,new(0,-.19f,0),new(1.46f,.58f,1.46f));
            Piece(stem,"Seal",stock.brass,new(0,.09f,0),new(1.53f,.025f,1.53f));
            beam=Piece(frame,"Crosshead",stock.frame,Vector3.zero,Vector3.one);
            for(int i=0;i<2;i++)
            {
                if(side<0)
                {
                    forks[i]=Piece(frame,"Temple pin",stock.steel,Vector3.zero,Vector3.one);
                    Piece(forks[i],"Seat",stock.frame,new(0,.42f,0),new(1.6f,.16f,1.6f));
                    Piece(forks[i],"Key",stock.brass,new(0,-.35f,0),new(1.4f,.25f,1.4f));
                }
                rails[i]=Piece(frame,"Track",stock.frame,Vector3.zero,Vector3.one);
                Piece(rails[i],"Keyway",stock.steel,new(0,0,.48f),new(.38f,.93f,.12f));
                Piece(rails[i],"Cap",stock.brass,new(0,.46f,0),new(1.18f,.045f,1.18f));
                shoes[i]=Piece(frame,"Guide shoe",stock.steel,Vector3.zero,new(.036f,.038f,.036f));
                Piece(shoes[i],"Pin",stock.brass,new(0,0,.55f),new(.57f,.57f,.16f));
            }
            frame.gameObject.SetActive(false);
        }

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));

        public static float TorsoGap(int side,float t)=>1-Ease(.53f,side<0?.743f:.785f,t);

        // The rear saddle seats first. The front beam runs below the light.
        public void Sample(float time,Vector3 feed)
        {
            group=FloorToInt(time/Beat);
            float t=time-group*Beat;
            bool enabled=((group is 1 or 3 or 4)||group==7&&side<0)&&t<1.09f;
            if(enabled!=frame.gameObject.activeSelf)frame.gameObject.SetActive(enabled);
            if(!enabled)return;
            var root=rack.InverseTransformPoint(feed);
            float slide=1-Ease(.045f,.61f,t),wave=Sin(PI*slide);
            float extend=Ease(0,.045f,t)*(1-Ease(.89f,1.09f,t));
            float height=group switch{1=>.271f,3=>.247f,4=>.295f,_=>.088f};
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                if(forks[i] && forks[i].gameObject.activeSelf!=(group==7))
                    forks[i].gameObject.SetActive(group==7);
                Vector3 foot;
                if(group==1)
                {
                    float gap=1-Ease(.53f,.785f,t);
                    // Carry both greaves from the outside of the calf.
                    foot=new(side*(.323f+1.38f*slide),.204f+.13f*slide+.048f*wave,
                        -.036f+sign*(.173f+.29f*slide+.134f*gap+.043f*wave));
                }
                else if(group==7)
                {
                    foot=new(sign*.118f,1.877f+.76f*slide,.221f+.28f*slide+.18f*wave+.134f*(1-Ease(.53f,.785f,t)));
                }
                else
                {
                    float span=group==4?.169f:.118f;
                    float stand=group==4?.252f:side>0?.382f:.215f;
                    foot=new(sign*span+side*1.43f*slide,(group==4?1.236f:.916f)+.12f*slide+.048f*wave,
                        side*(stand+.52f*slide+.251f*TorsoGap(side,t)+.28f*wave));
                }
                feet[i]=Vector3.Lerp(root,foot,extend);
                Gauntlet.Span(rails[i],feet[i],feet[i]+Vector3.up*(height*extend),.021f);
                shoes[i].localPosition=feet[i];
            }
            Gauntlet.Span(beam,feet[0],feet[1],.026f);
            Gauntlet.Span(stem,root,group==7?(feet[0]+feet[1])*.5f:feet[side<0?0:1],.03f);
        }

        public void GuideVisor(Transform shell,float t)
        {
            if(!frame.gameObject.activeSelf || group!=7)return;
            for(int i=0;i<2;i++)
            {
                var contact=shell.TransformPoint(i==0?new Vector3(-.071f,.0207f,.0125f):new Vector3(.0712f,.0205f,.0097f));
                var point=rack.InverseTransformPoint(contact);
                float travel=Ease(0,.04f,t)*(1-Ease(.801f,.89f,t));
                Gauntlet.Span(forks[i],feet[i],Vector3.Lerp(feet[i],point,travel),.012f);
            }
        }

        public Vector3 Socket(Vector3 p,int face,bool middle)
        {
            if(middle)return rack.TransformPoint((feet[0]+feet[1])*.5f);
            int i=group==1?(face<0?0:1):(p.x<(feet[0].x+feet[1].x)*.5f?0:1);
            var q=feet[i];
            q.y=Clamp(p.y,q.y,q.y+rails[i].localScale.y);
            return rack.TransformPoint(q);
        }
    }
}
