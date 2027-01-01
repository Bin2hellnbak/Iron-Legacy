using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace Titanium.Harbor
{
    // All surfaces on a carriage travel as a single rigid unit. Only the
    // last few millimetres of travel are taken up by individual catches.
    sealed class BayPanels
    {
        sealed class Panel
        {
            public Transform pivot, shell;
            public BayCassette drive;
            public AirPlate air;
            public BayFeed loader;
            public Transform fork;
            public Vector3 staged;
            public Gauntlet hand;
            public Vector3 centre, normal, feed, clearance;
            public float start;
            public bool glove, seated, central;
            public int group, side, bank;
        }
        // The existing wrist brings six sleeve latches to the station.
        // Feed them from two elevated guides. A direct line from the
        // wrist to the cuff passes straight through the open fingers.
        sealed class SleeveGuides
        {
            readonly Transform rack,frame,post;
            readonly Transform[] arms=new Transform[2],rails=new Transform[2];
            readonly int side;

            public SleeveGuides(Transform rack,int side,BayCassette.Stock stock)
            {
                this.rack=rack;
                this.side=side;
                frame=new GameObject("Sleeve guides").transform;
                frame.SetParent(rack,false);
                post=BayTools.Piece(frame,"Upright",stock.frame,Vector3.zero,Vector3.one);
                for(int j=0;j<2;j++)
                {
                    arms[j]=BayTools.Piece(frame,"Bridge",stock.frame,Vector3.zero,Vector3.one);
                    rails[j]=BayTools.Piece(frame,"Guide",stock.steel,Vector3.zero,Vector3.one);
                    BayTools.Piece(rails[j],"End stop",stock.brass,new(0,.48f,0),new(1.2f,.025f,1.2f));
                }
                frame.gameObject.SetActive(false);
            }

            public void Sample(float t,Vector3 tool)
            {
                bool present=t>=0 && t<1.09f;
                if(present!=frame.gameObject.activeSelf)frame.gameObject.SetActive(present);
                if(!present)return;
                var root=rack.InverseTransformPoint(tool);
                float feed=Ease(.012f,.027f,t)*(1-Ease(.90f,1.09f,t));
                float slide=1-Ease(.045f,.61f,t);
                var top=Vector3.Lerp(root,new Vector3(root.x,1.788f,root.z),feed);
                Gauntlet.Span(post,root,top,.028f);
                for(int j=0;j<2;j++)
                {
                    var elbow=Vector3.Lerp(top,new Vector3(root.x,1.788f,(2*j-1)*(.203f+.305f*slide)),feed);
                    Gauntlet.Span(arms[j],top,elbow,.022f);
                    var end=elbow;
                    end.x=Mathf.Lerp(elbow.x,side*(.24f+.435f*slide),feed);
                    Gauntlet.Span(rails[j],elbow,end,.016f);
                }
            }

            public Vector3 Feed(Panel p)
            {
                var bar=rails[p.clearance.z<0?0:1];
                float x=Mathf.Clamp(Mathf.Abs(p.pivot.localPosition.x),Mathf.Abs(bar.localPosition.x)-bar.localScale.y*.5f,
                    Mathf.Abs(bar.localPosition.x)+bar.localScale.y*.5f);
                return rack.TransformPoint(side*x,bar.localPosition.y,bar.localPosition.z);
            }
        }
        readonly BayFixture[] fixtures=new BayFixture[2];
        readonly SleeveGuides[] guides=new SleeveGuides[2];
        readonly List<Panel> parts=new();
        readonly BayCassette.Stock stock=new();
        public int Latched { get; private set; }
        readonly SkinnedMeshRenderer skin, pilot;
        readonly Armour outfit;
        readonly Material finish;
        readonly Mesh clothes, liner;
        readonly GameObject rack;
        readonly bool airborne;
        int[] face;
        FitCloth tailoring;
        HandWindow opening;
        IEnumerator assembly;
        bool covered, started;
        public int Count => started?parts.Count:0;
        public int Seated { get; private set; }
        public int IndexCount { get; private set; }

        // A toe box and heel cup, then opposing leg and torso halves.
        // Slide the entire glove down the raised arm. Lower the helmet
        // around the ears and keep the visor on the overhead press.
        static Panel Path(int id,Vector3 centre)
        {
            int group=id/16, side=(id&8)==0?-1:1, detail=id%8;
            int face=group==0 ? (detail<2?-1:1) : (detail%2==0?-1:1);
            float start=group*BayTools.Beat;
            if(group is 3 or 4) side=face;
            Vector3 feed=new(side*1.38f,.13f,face*.29f);
            Vector3 clamp=Vector3.forward*face;
            Vector3 normal=new Vector3(side*.35f,.12f,face).normalized;
            if(group==0) normal=new Vector3(side*(detail%2==0?-.52f:.52f),.52f,face).normalized;
            switch(group)
            {
                case 3: case 4:
                    feed=new(side*1.43f,.12f,face*.52f);
                    normal=new Vector3(centre.x*4,.08f,face).normalized;
                    break;
                case 5:
                    feed=new(side*.435f,.04f,face*.22f);
                    if(detail==6)
                    {
                        feed=new(side*.435f,0,0);
                        clamp=Vector3.zero;
                    }
                    break;
                case 6:
                    normal=new Vector3(side,.63f,face*.38f).normalized;
                    feed=new(side*.99f,.60f,-.19f);
                    clamp=Vector3.right*side;
                    break;
                case 7:
                    normal=clamp=Vector3.forward;
                    feed=new(0,.76f,.28f);
                    break;
            }
            return new Panel {group=group,side=side,bank=face,centre=centre,start=start,normal=normal,
                central=id==71,glove=group==5 && detail==6,feed=feed,clearance=clamp};
        }

        public BayPanels(WalkerRig rig,bool airborne=false)
        {
            this.airborne=airborne;
            pilot=rig.Skin;
            outfit=rig.Outfit;
            clothes=pilot.sharedMesh;
            var suit=rig.Outfit.Plates;
            finish=rig.Outfit.Finish;
            finish.SetFloat("_Portrait",1);
            rack=new GameObject("MK3 plates");
            rack.transform.SetParent(pilot.transform,false);
            rack.SetActive(false);
            // Isolate the morphing clothing from the permanent renderer.
            // Both use the same skeleton, so no transform has to be copied
            // on the frame where the player takes control.
            rack.layer=pilot.gameObject.layer;
            skin=rack.AddComponent<SkinnedMeshRenderer>();
            skin.bones=pilot.bones;
            skin.rootBone=pilot.rootBone;
            skin.sharedMaterials=pilot.sharedMaterials;
            skin.updateWhenOffscreen=true;
            liner=Object.Instantiate(clothes);
            // The disposable fitting rig owns its layer indices starting at zero.
            liner.ClearBlendShapes();
            for(int j=0;!airborne && j<2;j++)
            {
                guides[j]=new SleeveGuides(rack.transform,2*j-1,stock);
                fixtures[j]=new BayFixture(rack.transform,2*j-1,stock);
            }
            assembly=Prepare(rig,suit);
        }

        // Spread preparation over the walk-in shot. Never leave the live rig
        // in the raised-arm fitting pose between frames.
        public void Warm()
        {
            if(assembly!=null && !assembly.MoveNext()) assembly=null;
        }

        PlateCuts Bake(WalkerRig rig,Mesh suit)
        {
            var pose=new Mesh();
            var bones=rig.Bones;
            var rotations=new Quaternion[bones.Length];
            for(int i=0;i<bones.Length;i++) rotations[i]=bones[i].localRotation;
            Vector3 pelvis=bones[0].localPosition;
            try
            {
                rig.Brace(1);
                BayPose.Arms(bones,BayPose.Ready,1);
                skin.sharedMesh=liner;
                opening=tailoring.PrepareHands(skin,pose);
                skin.sharedMesh=suit;
                skin.BakeMesh(pose);
                return new PlateCuts(suit,pose);
            }
            finally
            {
                skin.sharedMesh=liner;
                skin.localBounds=pilot.localBounds;
                bones[0].localPosition=pelvis;
                for(int i=0;i<bones.Length;i++) bones[i].localRotation=rotations[i];
                Object.Destroy(pose);
            }
        }

        IEnumerator Prepare(WalkerRig rig,Mesh suit)
        {
            face=FitCloth.FaceIndices(suit,clothes);
            yield return null;
            skin.sharedMesh=liner;
            tailoring=new FitCloth(skin,face);
            yield return null;
            var cuts=Bake(rig,suit);
            yield return null;
            IndexCount=cuts.SourceIndices;
            var magazine=new Dictionary<(int,int,int),BayFeed>();
            Material[] surfaces={finish,stock.frame,stock.steel};
            foreach(var pair in cuts.bins)
            {
                int id=pair.Key;
                var plate=new PlateShell(cuts,id,pair.Value);
                var p=Path(id,plate.centre);
                var obj=new GameObject(plate.mesh.name);
                p.pivot=new GameObject("Carrier "+id).transform;
                p.pivot.SetParent(rack.transform,false);
                p.shell=obj.transform;
                p.shell.SetParent(p.pivot,false);
                obj.AddComponent<MeshFilter>().sharedMesh=plate.mesh;
                var renderer=obj.AddComponent<MeshRenderer>();
                if(p.group==7) renderer.sharedMaterial=finish;
                else renderer.sharedMaterials=surfaces;
                if(p.glove && !airborne) p.hand=new Gauntlet(cuts,id,p.pivot,renderer,plate,stock);
                else
                {
                    var anchor=plate.Socket(id==71?new Vector3(0,-.64f,1).normalized:p.normal);
                    p.drive=new BayCassette(p.pivot,p.shell,stock,anchor,p.normal,plate.mesh.bounds.size.magnitude,id);
                    if(airborne)p.air=new AirPlate(id,p.pivot,p.normal,p.clearance,anchor,stock.lamp);
                }
                if(!airborne)
                {
                    int lane=p.glove ? 0 : p.group==6 ? -1 : p.clearance.z<0 ? -1 : 1;
                    var key=(p.group,p.side,lane);
                    if(!magazine.TryGetValue(key,out p.loader))
                        magazine[key]=p.loader=new BayFeed(rack.transform,stock,p.group,p.side,lane,p.glove);
                    float gap=Clearance(p.group);
                    p.staged=p.centre+p.feed+p.clearance*gap;
                    if(p.group==2)p.staged.y-=.123f;
                    if(p.group==7)p.pivot.localRotation=Quaternion.AngleAxis(-40,Vector3.right);
                    p.shell.localPosition=.006f*p.clearance;
                    // The glove already has three pads. Other shells use a
                    // separate loading point away from the powered catch.
                    if(!p.glove)
                    {
                        var direction=p.loader.Axis+Vector3.up*((id&2)==0?.62f:-.62f);
                        if(p.group is 3 or 4)direction+=Vector3.left*Mathf.Sign(p.centre.x)*.77f;
                        if(p.group==5)direction=p.loader.Axis-Vector3.up*.84f;
                        if(p.group==7)direction=Vector3.up+Vector3.right*.63f;
                        var socket=p.staged+p.pivot.localRotation*(p.shell.localPosition+
                            plate.Socket(Quaternion.Inverse(p.pivot.localRotation)*direction.normalized));
                        p.fork=p.loader.Fork(socket,stock);
                    }
                }
                parts.Add(p);
                yield return null;
            }
        }

        void Load(float elapsed,float time)
        {
            foreach(var p in parts)
            {
                var back=p.loader.Sample(elapsed,time-p.start,p.fork);
                if(time>=p.start)continue;
                p.pivot.localPosition=p.staged+back;
                if(p.glove)p.hand.Sample(0,rack.transform.TransformPoint(p.loader.Tip));
            }
        }

        public void Prime(float elapsed)
        {
            Warm();
            if(elapsed< -1.42f)return;
            while(assembly!=null)Warm();
            // Only the magazines are visible while the pilot gets into place.
            skin.enabled=false;
            Load(elapsed,-1);
            if(!rack.activeSelf)rack.SetActive(true);
        }

        public void Sample(float time,BayTools tools,float lift,float elapsed)
        {
            if(!started)
            {
                // Also handle large time steps and very low frame rates.
                while(assembly!=null) Warm();
                started=true;
                skin.enabled=true;
                pilot.forceRenderingOff=true;
                outfit.Portrait(true);
                rack.SetActive(true);
            }
            if(!airborne)
            {
                for(int j=0;j<2;j++)
                {
                    guides[j].Sample(time-5*BayTools.Beat,tools.Feed(2*j-1,false));
                    fixtures[j].Sample(time,tools.Feed(2*j-1,time>=7*BayTools.Beat));
                }
                Load(elapsed,time);
            }
            int station=Mathf.FloorToInt(time/BayTools.Beat);
            float lastPress=1;
            Seated=Latched=0;
            foreach(var p in parts)
            {
                float t=time-p.start;
                if(airborne)
                {
                    float age=elapsed-p.start-(p.group>=5 ? BayPose.Ready-BayPose.Raise : 0);
                    if(p.group==station)lastPress=Mathf.Min(lastPress,p.air.Press(age));
                    if(!p.air.Visible(age)) {p.pivot.gameObject.SetActive(false);continue;}
                    if(!p.pivot.gameObject.activeSelf)p.pivot.gameObject.SetActive(true);
                    if(p.seated) {Seated++; Latched++; continue;}
                    float travel=p.air.Travel(age,p.pivot,p.centre);
                    p.shell.localPosition=p.clearance*(.012f*(1-travel));
                    if(travel>0)p.drive.Advance(travel,p.pivot.position);
                    if(p.drive.Closed)Latched++;
                    if(travel>=1) {p.seated=true; Seated++;}
                    continue;
                }
                if(t<0)continue;
                if(p.seated)
                {
                    if(p.glove)p.hand.Sample(t,Vector3.zero);
                    Seated++; Latched++;
                    continue;
                }
                if(t>=.92f) {p.seated=true; Seated++;}
                float slide=1-Ease(.045f,.61f,t);
                float gap=1-Ease(.53f,.785f,t);
                if(p.group==5)gap=SleeveGap(p.clearance.z,t);
                float sweep=Mathf.Sin(Mathf.PI*slide);
                bool torso=p.group is 3 or 4;
                if(torso)gap=BayFixture.TorsoGap(p.side,t);
                float clearance=Clearance(p.group);
                var offset=p.feed*slide+p.clearance*(clearance*gap);
                if(p.glove)
                {
                    p.pivot.localPosition=p.centre+p.feed*(1-Ease(.045f,.405f,t));
                    var grip=Vector3.Lerp(rack.transform.TransformPoint(p.loader.Tip),
                        tools.Feed(p.side,false),Ease(.012f,.045f,t));
                    p.hand.Sample(t,grip);
                    if(t>=.891f)Latched++;
                    continue;
                }
                if(p.group==7)
                {
                    offset+=Vector3.forward*.18f*sweep;
                    p.pivot.localRotation=Quaternion.AngleAxis(-40*(1-Ease(.16f,.67f,t)),Vector3.right);
                }
                else
                {
                    // Keep the breastplate and belt outside the hanging arms.
                    offset+=p.clearance*(torso?.28f:.043f)*sweep;
                    // Bring thigh shells under the fingertips before they rise.
                    if(p.group==2) offset.y-=.123f*slide+.078f*sweep;
                    else offset.y+=.048f*sweep;
                }
                // The greave cut rises towards the rear. Keep the front
                // edge on its own plane while the last gap closes.
                if(p.group==1 && p.bank>0)
                    offset.y-=.12f*(offset.z+.006f*(1-Ease(.70f,.785f,t)))*(1-slide);
                p.pivot.localPosition=p.centre+offset;
                p.shell.localPosition=p.clearance*(.006f*(1-Ease(.70f,.785f,t)));
                if(!p.drive.Closed)
                {
                    int k=p.side<0?0:1;
                    if(p.group==7)fixtures[0].GuideVisor(p.shell,t);
                    Vector3 tool=p.group switch
                    {
                        0 or 1 or 2 or 3 or 4 or 6 => fixtures[k].Socket(p.pivot.localPosition,p.bank,p.central),
                        5 => guides[k].Feed(p),
                        7 => fixtures[0].Socket(p.pivot.localPosition,0,true),
                        _ => tools.Feed(p.side,false)
                    };
                    p.drive.Advance(DriveClock(t),tool);
                }
                if(p.drive.Closed) Latched++;
            }
            if(covered) return;
            if(airborne && station>=0)
            {
                // Individual deliveries are staggered. Keep the pilot visible
                // until the last inbound piece starts its actual docking stroke.
                float stroke=lastPress<=0?0:Mathf.Lerp(.53f,.79f,lastPress);
                time=station*BayTools.Beat+stroke;
            }
            tailoring.Tuck(skin,time,lift);
            opening.Sample(time-5*BayTools.Beat);
            // The fringe is still visible after the side plates latch.
            // Retire it only when the visor hides the entire opening.
            if(Seated==parts.Count)
            {
                // Keep the live skin and its buffers across the helmet lock.
                covered=true;
                if(face!=null)
                {
                    liner.SetTriangles(face,0,false);
                    // Keep the hair tucked until the helmet leaves this rig.
                    // Reset every clothing weight on the original face.
                    for(int i=0;i<liner.blendShapeCount;i++)
                        skin.SetBlendShapeWeight(i,i==FitCloth.CrownLayer?100:0);
                }
            }
        }
        public static float Clearance(int group)=>group switch {0=>.239f,3 or 4=>.251f,_=>.134f};

        // The toe bridge is sloped. Project its vertical travel onto the
        // front/back cut as well as the carrier and catch travel.
        public static float LowerLimit(int group,int sign,float t)
        {
            float slide=1-Ease(.045f,.61f,t);
            float wave=Mathf.Sin(Mathf.PI*slide);
            bool belt=group==3;
            float gap=belt?BayFixture.TorsoGap(sign,t):1-Ease(.53f,.785f,t);
            float limit=(belt?.52f:.29f)*slide+Clearance(group)*gap+(belt?.28f:.043f)*wave
                +.006f*(1-Ease(.70f,.785f,t));
            if(group==0)limit-=sign*.37f*(.13f*slide+.048f*wave);
            return limit-.0015f;
        }

        static float SleeveGap(float side,float t)=>1-Ease(side<0?.510f:.555f,.705f,t);

        // Use the carrier stroke and latch take-up for both cloth boundaries.
        public static float SleeveLimit(float side,float t)
        {
            float slide=1-Ease(.045f,.61f,t);
            return .22f*slide+.134f*SleeveGap(side,t)+.043f*Mathf.Sin(Mathf.PI*slide)
                +.006f*(1-Ease(.70f,.785f,t));
        }

        // Engage the telescope before the rail moves, keep it extended
        // through the final stroke, then withdraw before station handoff.
        static float DriveClock(float t)
        {
            if(t<.045f) return .095f*Ease(.024f,.045f,t);
            if(t<.785f) return Mathf.Lerp(.095f,.60f,Mathf.InverseLerp(.045f,.785f,t));
            return Mathf.LerpUnclamped(.60f,.82f,(t-.785f)/.105f);
        }
        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Release(bool seal=false)
        {
            assembly=null;
            rack.SetActive(false);
            if(started)
            {
                if(!seal) outfit.Portrait(false);
                pilot.forceRenderingOff=false;
            }
            finish.SetFloat("_Portrait",0);
            foreach(var p in parts)
            {
                p.hand?.Release();
                Object.Destroy(p.shell.GetComponent<MeshFilter>().sharedMesh);
            }
            opening?.Release();
            tailoring?.Lower.Release();
            stock.Release();
            Object.Destroy(rack);
            Object.Destroy(liner);
        }
    }
}
