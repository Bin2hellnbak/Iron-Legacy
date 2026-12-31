using UnityEngine;
using UnityEngine.Rendering;

namespace Titanium.Harbor
{
    // Render the suit's own plate from the pilot's eye. All vertices on the
    // moving lining have 100% weight on bone 21, so its skinning transform
    // is exactly the current joint matrix times the original bind pose.
    internal sealed class HelmetInterior
    {
        internal const int Joint=21;
        static readonly Vector3 Eye=new(.0027f,1.7465f,.036f);
        static readonly int EyeView=Shader.PropertyToID("_EyeView");
        static readonly int Lens=Shader.PropertyToID("_Optics");
        MaterialPropertyBlock view;
        Matrix4x4 bind;
        Vector3 offset;
        internal Vector4 Optics { get; private set; }

        internal void Pose(HarborWalk player,bool active,float time,float opacity)
        {
            if(!active || opacity<=0 || time>=.62f) return;
            var suit=player.Rig.Outfit;
            var visor=player.Rig.Visor;
            var camera=player.View;
            if(view==null)
            {
                view=new MaterialPropertyBlock();
                bind=suit.Plates.bindposes[Joint];
                offset=visor.Pivot+bind.MultiplyPoint3x4(Eye);
            }

            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            float f=Screen.height/(2*scale*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
            float k=f/(.110f-Eye.z);
            Optics=new Vector4(.052f*k,(Eye.y-1.7488f)*k,Screen.width/scale,Screen.height/scale);
            view.SetVector(Lens,Optics);
            view.SetVector(EyeView,new Vector4(time,opacity,scale,1));
            var pass=new RenderParams(suit.Finish) {
                camera=camera,matProps=view,shadowCastingMode=ShadowCastingMode.Off,
                receiveShadows=false,worldBounds=new Bounds(camera.transform.position,Vector3.one)
            };
            Matrix4x4 skin=visor.Panel.localToWorldMatrix*bind;
            Matrix4x4 eye=camera.transform.localToWorldMatrix*Matrix4x4.Translate(-offset)*visor.Head.worldToLocalMatrix;
            Graphics.RenderMesh(pass,suit.Plates,0,eye*skin);
        }
    }
}
