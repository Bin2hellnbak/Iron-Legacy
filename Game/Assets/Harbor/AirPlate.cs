using UnityEngine;
using static UnityEngine.Mathf;

namespace Titanium.Harbor
{
    // Each plate flies in its own local corridor. The late stroke is normal
    // to the surface so the leading edge cannot swing through the pilot.
    sealed class AirPlate
    {
        readonly Vector3 origin, bend, approach, socket;
        readonly Quaternion rotation;
        readonly float delay;
        readonly Transform pulse;

        public AirPlate(int id,Transform pivot,Vector3 normal,Vector3 clamp,Vector3 anchor,Material glow)
        {
            int group=id/16, side=(id&8)==0?-1:1, detail=id%8;
            bool visor=group==7, glove=group==5 && detail==6;
            float lane=(id*37%17)/16f;
            float face=Sign(normal.z);
            delay=visor?.27f:.052f*detail+(side>0?.09f:0);
            socket=anchor;
            Vector3 lateral=new(side,0,0);
            Vector3 up=Vector3.up, front=Vector3.forward*face;
            origin=lateral*(3.8f+lane*2.9f)+up*(2.1f+(id*13%11)*.28f)+front*(1.9f+lane);
            bend=lateral*(1.25f+lane)+up*(.38f+lane)+front*(1.2f+lane*.55f);
            approach=clamp*((group is 3 or 4)?.42f:.24f)+normal*.12f;
            if(group==5)
            {
                bend+=up*.52f;
                if(glove) { bend=lateral*2.1f+up*.17f; approach=lateral*.49f; }
            }
            if(group==6) approach+=up*.14f;
            if(visor)
            {
                origin=new(-2.4f,3.5f,4.3f);
                bend=new(-.32f,.62f,1.14f);
                approach=new(0,.12f,.39f);
            }
            rotation=Quaternion.Euler(-58+lane*75,side*(65+lane*90),side*(32+lane*87));
            pulse=BayTools.Piece(pivot,"Guidance light",glow,anchor,Vector3.one*.018f);
        }

        public float Press(float age)=>InverseLerp(.19f,.43f,age-delay);

        public float Travel(float age,Transform pivot,Vector3 target)
        {
            float t=age-delay;
            float cruise=InverseLerp(-.91f,.19f,t);
            float dock=SmoothStep(0,1,Press(age));
            float k=1-cruise;
            Vector3 offset=k*k*k*origin+3*k*k*cruise*bend+cruise*cruise*(3-2*cruise)*approach;
            float spring=Sin(PI*InverseLerp(.43f,.49f,t));
            pivot.localPosition=target+offset*(1-dock+.012f*spring);
            pivot.localRotation=Quaternion.Slerp(rotation,Quaternion.identity,SmoothStep(0,1,InverseLerp(-.91f,.27f,t)));
            pulse.localPosition=socket+Vector3.up*.012f;
            float length=.014f+.22f*k;
            pulse.localRotation=Quaternion.Inverse(pivot.localRotation)*Quaternion.LookRotation(offset);
            pulse.localScale=new(.012f,.012f,length);
            pulse.localPosition+=pulse.localRotation*Vector3.forward*(length*.5f);
            if(t>=.21f) pulse.gameObject.SetActive(false);
            return InverseLerp(-.26f,.49f,t);
        }

        public bool Visible(float age) => age>=delay-.91f;
    }
}
