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
            public Vector3 centre, normal, feed, clearance;
            public float start;
            public bool glove, seated;
            public int group, side;
        }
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
                    feed=new(side*1.04f,.17f,face*.29f);
                    if(detail==6)
                    {
                        feed=new(side*.92f,-.25f,0);
                        normal=clamp=feed.normalized;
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
            return new Panel {group=group,side=side,centre=centre,start=start,normal=normal,
                glove=group==5 && detail==6,feed=feed,clearance=clamp};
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
            tailoring=new FitCloth(liner);
            yield return null;
            face=tailoring.FaceIndices(suit,clothes.uv);
            yield return null;
            var cuts=Bake(rig,suit);
            yield return null;
            IndexCount=cuts.SourceIndices;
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
                var anchor=plate.Socket(id==71?new Vector3(0,-.64f,1).normalized:p.normal);
                p.drive=new BayCassette(p.pivot,p.shell,stock,anchor,p.normal,plate.mesh.bounds.size.magnitude,id);
                if(airborne) p.air=new AirPlate(id,p.pivot,p.normal,p.clearance,anchor,stock.lamp);
                parts.Add(p);
                yield return null;
            }
        }

        public void Sample(float time,BayTools tools,float elapsed=0)
        {
            if(!started)
            {
                // Also handle large time steps and very low frame rates.
                while(assembly!=null) Warm();
                started=true;
                pilot.forceRenderingOff=true;
                outfit.Portrait(true);
                rack.SetActive(true);
            }
            Seated=Latched=0;
            foreach(var p in parts)
            {
                float t=time-p.start;
                if(airborne) t=elapsed-p.start-(p.group>=5 ? BayPose.Ready-BayPose.Raise : 0);
                if(airborne ? !p.air.Visible(t) : t<0) {p.pivot.gameObject.SetActive(false);continue;}
                if(!p.pivot.gameObject.activeSelf) p.pivot.gameObject.SetActive(true);
                if(p.seated) {Seated++; Latched++; continue;}
                if(airborne)
                {
                    float travel=p.air.Travel(t,p.pivot,p.centre);
                    p.shell.localPosition=p.clearance*(.012f*(1-travel));
                    if(travel>0) p.drive.Advance(travel,p.pivot.position);
                    if(p.drive.Closed) Latched++;
                    if(travel>=1) {p.seated=true; Seated++;}
                    continue;
                }
                if(t>=.92f) {p.seated=true; Seated++;}
                float slide=1-Ease(.045f,.61f,t);
                float gap=1-Ease(.53f,.815f,t);
                float lockIn=Ease(.79f,.84f,t)-Ease(.84f,.92f,t);
                float sweep=Mathf.Sin(Mathf.PI*slide);
                bool torso=p.group is 3 or 4;
                float clearance=torso?.251f:.134f;
                var offset=p.feed*slide+p.clearance*(clearance*gap+.004f*lockIn);
                if(p.glove)
                {
                    // Lead with the open cuff, then move along the wrist.
                    offset.y-=.064f*sweep+.036f*gap;
                }
                else if(p.group==7)
                {
                    offset+=Vector3.forward*.18f*sweep;
                    p.pivot.localRotation=Quaternion.AngleAxis(-40*(1-Ease(.16f,.67f,t)),Vector3.right);
                }
                else
                {
                    // Keep the breastplate and belt outside the hanging arms.
                    offset+=p.clearance*(torso?.28f:.043f)*sweep;
                    // Bring thigh shells under the fingertips before they rise.
                    if(p.group==2) offset.y-=.123f*slide+.052f*sweep;
                    else offset.y+=.048f*sweep;
                }
                p.pivot.localPosition=p.centre+offset;
                p.shell.localPosition=p.clearance*(.006f*(1-Ease(.59f,.82f,t)));
                if(!p.drive.Closed) p.drive.Advance(t,tools.Feed(p.side,p.group==7));
                if(p.drive.Closed) Latched++;
            }
            if(covered) return;
            tailoring.Tuck(skin,time);
            if(time-6*BayTools.Beat>=.92f)
            {
                // Keep the live skin and its buffers across the helmet lock.
                covered=true;
                if(face!=null)
                {
                    liner.SetTriangles(face,0,false);
                    // Only the original head is left. Retire all cloth morphs
                    // before control returns to the unmorphed wearable mesh.
                    for(int i=0;i<liner.blendShapeCount;i++) skin.SetBlendShapeWeight(i,0);
                }
            }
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
            foreach(var p in parts) Object.Destroy(p.shell.GetComponent<MeshFilter>().sharedMesh);
            stock.Release();
            Object.Destroy(rack);
            Object.Destroy(liner);
        }
    }
}
