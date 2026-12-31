using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Hold the origin at emission. A flyer can move independently of the sweep.
    // The map batches already include the sea, buildings and two outer ridges.
    internal sealed class TerrainPulse
    {
        const float Period=16, First=.54f, Trail=.76f;
        internal const float Range=340;
        static readonly int Sweep=Shader.PropertyToID("_Sweep");
        static readonly int RangeId=Shader.PropertyToID("_Range");
        MeshFilter[] surfaces;
        Material scan;
        Vector3 origin;
        float age=-First;
        bool started;
        internal bool Active { get; private set; }
        internal float Radius => age*(54+72*age);

        internal void Advance(bool online,float dt)
        {
            if(!online)
            {
                Active=started=false;
                age=-First;
                return;
            }
            age+=dt;
            if(age>=Period) { age%=Period; started=false; }
            Active=age>=0 && age<1.84f+Trail;
        }

        internal void Draw(HarborWalk player)
        {
            if(!Active) return;
            if(!started) { origin=player.transform.position+Vector3.up*1.65f; started=true; }
            if(!scan)
            {
                var shader=Resources.Load<Shader>("Harbor/TerrainPulse");
                if(!shader || !shader.isSupported) return;
                scan=new Material(shader);
                surfaces=player.Quay.GetComponentsInChildren<MeshFilter>();
                scan.SetFloat(RangeId,Range);
            }
            scan.SetVector(Sweep,new Vector4(origin.x,origin.y,origin.z,age));
            var pass=new RenderParams(scan) {
                camera=player.View,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off
            };
            foreach(var surface in surfaces)
            {
                if(!surface || !surface.gameObject.activeInHierarchy) continue;
                var mesh=surface.sharedMesh;
                if(!mesh) continue;
                Graphics.RenderMesh(pass,mesh,0,surface.transform.localToWorldMatrix);
            }
        }

        internal void Release() { if(scan) Object.Destroy(scan); }
    }
}
