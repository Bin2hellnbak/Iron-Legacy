using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Hold the origin at emission. A flyer can move independently of the sweep.
    // Use the visible geometry, including forward-only rock, sea and ridge shaders.
    // They can be absent from the deferred camera depth texture.
    internal sealed class TerrainPulse
    {
        const float First=.54f, End=1.84f+.76f;
        internal const float Range=340;
        static readonly int Sweep=Shader.PropertyToID("_Sweep");
        static readonly int RangeId=Shader.PropertyToID("_Range");
        readonly System.Collections.Generic.List<MeshFilter> surfaces=new();
        readonly Plane[] planes=new Plane[6];
        Material scan;
        Vector3 origin;
        float age=End;
        bool started;
        internal bool Active { get; private set; }
        internal float Radius => age*(54+72*age);

        internal void Begin()
        {
            age=-First;
            started=Active=false;
        }

        internal void Advance(bool online,float dt)
        {
            if(!online || age>=End)
            {
                if(started)surfaces.Clear();
                started=Active=false;
                age=End;
                return;
            }
            age+=dt;
            Active=age>=0 && age<End;
        }

        internal void Draw(HarborWalk player,bool visible=true)
        {
            if(!Active) return;
            if(!started)
            {
                origin=player.transform.position+Vector3.up*1.65f;
                started=true;
                surfaces.Clear();
            }
            if(!visible)return;
            if(surfaces.Count==0) player.Quay.GetComponentsInChildren(true,surfaces);
            if(!scan)
            {
                var shader=Resources.Load<Shader>("Harbor/TerrainPulse");
                if(!shader || !shader.isSupported) return;
                scan=new Material(shader);
                scan.SetFloat(RangeId,Range);
            }
            scan.SetVector(Sweep,new Vector4(origin.x,origin.y,origin.z,age));
            var pass=new RenderParams(scan) {
                camera=player.View,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,lightProbeUsage=LightProbeUsage.Off
            };
            GeometryUtility.CalculateFrustumPlanes(player.View,planes);
            float limit=Mathf.Min(Range,Radius+3);
            foreach(var surface in surfaces)
            {
                if(!surface || !surface.gameObject.activeInHierarchy) continue;
                var mesh=surface.sharedMesh;
                if(!mesh || !surface.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled)continue;
                var bounds=renderer.bounds;
                if(bounds.SqrDistance(origin)>limit*limit || !GeometryUtility.TestPlanesAABB(planes,bounds))continue;
                for(int i=0;i<mesh.subMeshCount;i++)
                    Graphics.RenderMesh(pass,mesh,i,surface.transform.localToWorldMatrix);
            }
        }

        internal void Release() { if(scan) Object.Destroy(scan); }
    }
}
