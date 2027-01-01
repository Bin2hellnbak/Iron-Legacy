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
        const float PinReturn=.89f;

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
            bool enabled=(group is 0 or 1 or 2 or 3 or 4 or 6 || group==7&&side<0)&&t<1.09f;
            if(enabled!=frame.gameObject.activeSelf)frame.gameObject.SetActive(enabled);
            if(!enabled)return;
            var root=rack.InverseTransformPoint(feed);
            float slide=1-Ease(.045f,.61f,t),wave=Sin(PI*slide);
            float extend=Ease(0,.024f,t)*(1-Ease(.89f,1.09f,t));
            // A collapsed rod still draws its end caps. Park the entire
            // pin with its seat before the saddle starts its return.
            bool pins=group==7 && t>0 && t<PinReturn;
            float height=group switch{0=>.196f,1=>.271f,2=>.267f,3=>.247f,4=>.295f,6=>.226f,_=>.088f};
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                if(forks[i] && forks[i].gameObject.activeSelf!=pins)
                    forks[i].gameObject.SetActive(pins);
                Vector3 foot;
                if(group is 0 or 2 or 6)
                {
                    // Route four catches to separate stations on a saddle.
                    // The boot jaws run across the width of the shoe. The
                    // thigh and helmet pairs are stacked vertically.
                    float gap=BayPanels.Clearance(group)*(1-Ease(.53f,.785f,t));
                    if(group==6)
                        foot=new(side*(.214f+.99f*slide+gap+.043f*wave),
                            1.628f+.60f*slide+.048f*wave,-.021f-.19f*slide+sign*.153f);
                    else
                    {
                        bool boot=group==0;
                        float x=boot?.294f:.302f;
                        float y=boot?.157f+.13f*slide+.048f*wave:.557f+.007f*slide-.03f*wave;
                        float z=boot?(sign<0?-.236f:.259f):-.025f+sign*.154f;
                        foot=new(side*(x+1.38f*slide),y,z+sign*(.29f*slide+gap+.043f*wave));
                    }
                }
                else if(group==1)
                {
                    float gap=1-Ease(.53f,.785f,t);
                    // Carry both greaves from the outside of the calf.
                    foot=new(side*(.323f+1.38f*slide),.204f+.13f*slide+.048f*wave,
                        -.036f+sign*(.173f+.29f*slide+.134f*gap+.043f*wave));
                }
                else if(group==7)
                {
                    foot=new(sign*.118f,1.877f+.76f*slide,.221f+.07f*slide+.18f*wave+.134f*(1-Ease(.53f,.785f,t)));
                }
                else
                {
                    float span=group==4?.169f:.118f;
                    float stand=group==4?.285f:side>0?.382f:.238f;
                    foot=new(sign*span+side*1.43f*slide,(group==4?1.236f:.916f)+.12f*slide+.048f*wave,
                        side*(stand+.52f*slide+.251f*TorsoGap(side,t)+.28f*wave));
                }
                feet[i]=Vector3.Lerp(root,foot,extend);
                Gauntlet.Span(rails[i],feet[i],feet[i]+(group==0?Vector3.left*side:Vector3.up)*(height*extend),.021f);
                shoes[i].localPosition=feet[i];
            }
            // Take the hydraulic feed to an outrigger past the end stop,
            // away from the lowest slide and its individual pushrod.
            var start=feet[0];
            var end=feet[1];
            if(group is 3 or 4)
            {
                var extension=Vector3.right*(.092f*extend);
                if(side<0)start-=extension;
                else end+=extension;
            }
            Gauntlet.Span(beam,start,end,.026f);
            // Between the paired slides the feed misses both pushrods.
            var joint=group is 1 or 7?(start+end)*.5f:side<0?start:end;
            Gauntlet.Span(stem,root,joint,.03f);
        }

        public void GuideVisor(Transform shell,float t)
        {
            if(!frame.gameObject.activeSelf || group!=7)return;
            for(int i=0;i<2;i++)
            {
                var contact=shell.TransformPoint(i==0?new Vector3(-.071f,.0207f,.0125f):new Vector3(.0712f,.0205f,.0097f));
                var point=rack.InverseTransformPoint(contact);
                float travel=Ease(0,.04f,t)*(1-Ease(.801f,PinReturn,t));
                Gauntlet.Span(forks[i],feet[i],Vector3.Lerp(feet[i],point,travel),.012f);
            }
        }

        public Vector3 Socket(Vector3 p,int face,bool middle)
        {
            if(middle)return rack.TransformPoint((feet[0]+feet[1])*.5f);
            int i=group is 0 or 1 or 2 or 6 ?(face<0?0:1):(p.x<(feet[0].x+feet[1].x)*.5f?0:1);
            var q=feet[i];
            if(group==0)q.x=side*Clamp(side*p.x,side*q.x-rails[i].localScale.y,side*q.x);
            else q.y=Clamp(p.y,q.y,q.y+rails[i].localScale.y);
            return rack.TransformPoint(q);
        }
    }
}
