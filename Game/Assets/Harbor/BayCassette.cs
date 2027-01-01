using UnityEngine;
using static UnityEngine.Mathf;
using static Titanium.Harbor.BayTools;

namespace Titanium.Harbor
{
    // A low-profile drive behind every shaped shell. Reuse the same materials
    // and primitive meshes. Only expose the hardware during the active stroke.
    sealed class BayCassette
    {
        internal sealed class Stock
        {
            public readonly Material frame=Finish("182734",.58f), steel=Finish("A8BAC7",.74f),
                brass=Finish("DB8934",.47f), lamp=Finish("7DDEFD",.16f);

            public Stock()
            {
                lamp.EnableKeyword("_EMISSION");
                lamp.SetColor("_EmissionColor",new Color(.18f,1.8f,2.8f));
            }

            // Draw only the current stroke. Reuse the tooling on the
            // following stroke, including a fresh mounting orientation.
            readonly System.Collections.Generic.Stack<Drive> free=new();
            public Drive Take(Transform parent)
            {
                if(free.Count==0) return new Drive(parent,this);
                var unit=free.Pop();
                unit.body.SetParent(parent,false);
                unit.body.gameObject.SetActive(true);
                return unit;
            }

            public void Return(Drive unit)
            {
                unit.body.gameObject.SetActive(false);
                unit.piston.gameObject.SetActive(false);
                unit.hinge.gameObject.SetActive(false);
                free.Push(unit);
            }

            public void Release()
            {
                Object.Destroy(frame);
                Object.Destroy(steel);
                Object.Destroy(brass);
                Object.Destroy(lamp);
            }
        }

        Drive drive;
        readonly Stock stock;
        readonly Transform carrier, shell;
        readonly Vector3 home;
        readonly Quaternion basis;
        readonly float size, travel, spin;
        readonly float clampOffset;
        readonly Vector3 normal;
        public bool Closed {get; private set;}

        public BayCassette(Transform carrier, Transform shell, Stock mat, Vector3 point, Vector3 outward, float span, int id)
        {
            // The cuffs and helmet cheeks have no cavity for a recessed
            // drive. Their carriers bear on the outside through the strut.
            clampOffset=id/16==6 ? .22f : id/16==5 && id%8 is 4 or 5 ? .46f : 0;
            this.carrier=carrier;
            this.shell=shell;
            stock=mat;
            normal=outward;
            home=point;
            size=Clamp(span*.234f,.027f,.052f);
            travel=.027f+(id%4)*.004f;
            spin=(id%2==0?1:-1)*(76+id*7%53);
            basis=Quaternion.LookRotation(normal,Abs(normal.y)>.82f?Vector3.forward:Vector3.up)
                *Quaternion.AngleAxis(30*(id%6),Vector3.forward);
        }

        internal sealed class Drive
        {
            public readonly Transform body, cam, left, right, piston, hinge;
            public Drive(Transform carrier,Stock mat)
            {
                hinge=Piece(carrier.parent,"Lid strut",mat.steel,Vector3.zero,Vector3.one);
                Piece(hinge,"Collar",mat.brass,new(0,-.22f,0),new(1.35f,.37f,1.35f));
                body=new GameObject("Recessed drive").transform;
                body.SetParent(carrier,false);
                piston=Piece(carrier.parent,"Pushrod",mat.steel,Vector3.zero,Vector3.one);
                piston.gameObject.SetActive(false);
                Piece(piston,"Sleeve",mat.frame,new(0,-.21f,0),new(1.6f,.58f,1.6f));
                Piece(piston,"Ferrule",mat.brass,new(0,.09f,0),new(1.73f,.047f,1.73f));
                Piece(body,"Bed",mat.frame,Vector3.zero,new(.94f,.53f,.11f));
                for(int s=-1;s<=1;s+=2)
                    Piece(body,"Guide",mat.steel,new(0,s*.19f,.074f),new(1,.052f,.052f));
                left=Catch(-1);
                right=Catch(1);
                cam=Piece(body,"Cam",mat.brass,new(0,0,.11f),new(.425f,.046f,.425f),true);
                Piece(cam,"Spindle",mat.frame,new(0,1,0),new(.69f,.46f,.69f),true);
                Piece(cam,"Key",mat.lamp,new(0,1.54f,0),new(.51f,.17f,.12f));

                Transform Catch(int s)
                {
                    var jaw=Piece(body,"Slide",mat.steel,Vector3.zero,new(.17f,.48f,.18f));
                    Piece(jaw,"Pawl",mat.brass,new(-s*.41f,0,.47f),new(.49f,.48f,.41f));
                    return jaw;
                }
            }
        }

        public void Advance(float t,Vector3 tool)
        {
            if(Closed) return;
            if(t>=.82f)
            {
                Closed=true;
                if(drive!=null) stock.Return(drive);
                drive=null;
                return;
            }
            drive??=stock.Take(carrier);
            Transform body=drive.body, left=drive.left, right=drive.right, cam=drive.cam;
            float close=Ease(.38f,.69f,t);
            float sink=Ease(.64f,.82f,t);
            float seat=clampOffset>0 ? clampOffset+.18f*sink : -.17f-.06f*sink;
            body.localPosition=home+normal*(travel*(1-close)+size*seat);
            body.localRotation=basis;
            body.localScale=Vector3.one*size;
            left.localPosition=new(Lerp(-.64f,-.34f,Ease(.26f,.55f,t)),0,.1f);
            right.localPosition=new(Lerp(.64f,.34f,Ease(.32f,.62f,t)),0,.1f);
            cam.localRotation=Quaternion.Euler(0,0,spin*Ease(.42f,.69f,t))*Quaternion.Euler(90,0,0);
            cam.localPosition=new(0,0,.22f-.12f*sink);
            // Telescope between the actual tool and each moving carrier.
            // Withdraw the pushrod before the cosmetic lid shuts.
            Link(drive.piston,tool,body.position,.009f,Ease(0,.095f,t)*(1-Ease(.6f,.8f,t)));
            Link(drive.hinge,body.position,shell.TransformPoint(home),.012f,1-sink);
        }

        static void Link(Transform rod,Vector3 from,Vector3 to,float width,float extension)
        {
            var delta=(to-from)*extension;
            float length=delta.magnitude;
            bool extended=length>.008f;
            if(rod.gameObject.activeSelf!=extended) rod.gameObject.SetActive(extended);
            if(!extended) return;
            rod.SetPositionAndRotation(from+.5f*delta,Quaternion.FromToRotation(Vector3.up,delta));
            rod.localScale=new(width,length,width);
        }

        static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    }
}
