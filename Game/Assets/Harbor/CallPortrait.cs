using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;

namespace Titanium.Harbor
{
    // Only the face, eyes, teeth and the caller's own projection render on
    // this camera. Nothing leaves the machine except the usual pilot frames.
    sealed class CallPortrait
    {
        const int Layer=30;
        readonly GameObject booth=new("Helmet link");
        readonly WalkerRig actor;
        readonly Camera lens;
        readonly CharacterEyes eyes;
        readonly Material display;
        readonly RenderTexture target;
        readonly Transform head;
        readonly Mesh screen;
        readonly SuitPanel panel=new();
        readonly VisorDisplay optics=new();
        readonly SuitHealth indicators=new();
        readonly Transform projection;
        readonly MeshRenderer projector;
        PilotFrame feed;
        float time, glanceAt=2.3f;
        internal Texture Image=>target;

        internal CallPortrait(byte profile)
        {
            if(profile!=MarkIIIDisplay.Id)throw new System.ArgumentOutOfRangeException(nameof(profile));
            actor=new WalkerRig(booth.transform,true);
            actor.Mouth.Pose(Vector3.zero);
            actor.Mouth.LinkLighting();
            head=actor.Visor.Head;
            eyes=booth.GetComponentInChildren<CharacterEyes>();
            eyes.Portrait=true;
            var body=actor.Skin.sharedMaterial;
            var map=body.mainTexture;
            body.shader=Resources.Load<Shader>("Harbor/LinkSkin");
            body.mainTexture=map;
            actor.Skin.updateWhenOffscreen=true;

            // Parent the reverse projection to the head socket. Reuse the
            // actual helmet optics shader instead of a static border.
            var glass=new GameObject("Inside of visor");
            projection=glass.transform;
            glass.transform.SetParent(head,false);
            glass.transform.localPosition=new Vector3(.002f,.067f,.151f);
            screen=new Mesh{
                vertices=new[]{new Vector3(.144f,-.109f,0),new Vector3(-.144f,-.109f,0),
                    new Vector3(.144f,.109f,0),new Vector3(-.144f,.109f,0)},
                uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one},
                triangles=new[]{0,2,1,1,2,3}
            };
            glass.AddComponent<MeshFilter>().sharedMesh=screen;
            display=new Material(Resources.Load<Shader>(MarkIIIDisplay.Projector)){renderQueue=3040};
            display.SetFloat("_ReverseLink",1);
            display.SetVector("_Panel",new Vector4(860,570,1,2));
            display.SetVector("_Dials",new Vector4(120,435,740,435));
            display.SetVector("_Rails",new Vector4(88,519,0,1));
            projector=glass.AddComponent<MeshRenderer>();
            projector.sharedMaterial=display;
            foreach(var r in booth.GetComponentsInChildren<Renderer>(true))
            {
                r.gameObject.layer=Layer;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.lightProbeUsage=LightProbeUsage.Off;
            }
            booth.transform.position=Vector3.up*4000;
            target=new RenderTexture(464,352,24,RenderTextureFormat.ARGB32){name="Pilot relay"};
            var view=new GameObject("Link optics");
            view.transform.SetParent(booth.transform,false);
            view.transform.localPosition=new(.002f,1.734f,.57f);
            view.transform.localRotation=Quaternion.Euler(0,180,0);
            lens=view.AddComponent<Camera>();
            lens.targetTexture=target;
            lens.cullingMask=1<<Layer;
            lens.useOcclusionCulling=false;
            lens.allowHDR=false;
            lens.orthographic=true;
            lens.orthographicSize=.131f;
            lens.aspect=464f/352;
            lens.nearClipPlane=.05f;
            lens.farClipPlane=1;
            lens.backgroundColor=Color.black;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.depth=-9;
        }

        internal void Frame(in PilotFrame pilot,Vector3 speech,bool demonstrate)
        {
            lens.enabled=true;
            float dt=Min(.1f,Time.unscaledDeltaTime);
            time+=dt;
            float since=time-glanceAt;
            float glance=SmoothStep(0,1,InverseLerp(-.19f,.05f,since))*
                (1-SmoothStep(0,1,InverseLerp(.32f,.62f,since)));
            if(since>.65f)glanceAt=time+4.8f+2.7f*PerlinNoise(time*.84f,7);
            float yaw=Clamp(pilot.LookYaw*.18f,-9,9)+3*Sin(time*.87f)+1.7f*Cos(time*1.24f);
            float pitch=Clamp(pilot.LookPitch*.15f,-6,6)+1.6f*Sin(time*1.37f)+speech.x*1.8f;
            float bank=Clamp(-pilot.Bank*.21f,-8,8)+1.8f*Sin(time*.81f);
            head.localRotation=Quaternion.Slerp(head.localRotation,Quaternion.Euler(pitch,yaw,bank),1-Exp(-8*dt));
            eyes.PortraitOffset=Vector2.Lerp(new Vector2(5.8f+2*Sin(time*.5f),1.4f),
                new Vector2(-yaw,pitch),glance);
            if(demonstrate)
            {
                float beat=Max(0,Sin(2.25f*time))*(.53f+.33f*Cos(16*time)+.13f*Sin(31*time));
                speech=new Vector3(beat*.79f,beat*.3f,beat*.15f);
            }
            actor.Mouth.Pose(speech);
            feed=pilot;
            projector.enabled=pilot.Live;
            display.SetVector("_Data",new Vector4(pilot.KmH,pilot.Position.y-HarborWalk.Spawn.y,
                pilot.Heading+pilot.LookYaw,pilot.Battery/255f));
        }

        internal void DrawReadouts(Rect inset)
        {
            if(!feed.Live)return;
            // The orthographic image and the projected dials share the same
            // three head-space reference points, including tilt and mirror.
            Vector3 Project(float x,float y)
            {
                var v=lens.WorldToViewportPoint(projection.TransformPoint(x,y,0));
                return new Vector3(inset.x+v.x*inset.width,inset.y+(1-v.y)*inset.height,0);
            }
            var origin=Project(-.144f,.109f);
            Vector3 u=(Project(.144f,.109f)-origin)/860;
            Vector3 v=(Project(-.144f,-.109f)-origin)/570;
            var transform=Matrix4x4.identity;
            transform.SetColumn(0,new Vector4(u.x,u.y,0,0));
            transform.SetColumn(1,new Vector4(v.x,v.y,0,0));
            transform.SetColumn(3,new Vector4(origin.x,origin.y,0,1));
            var previous=GUI.matrix;
            GUI.matrix=previous*transform;
            optics.Reverse(feed,panel,indicators);
            GUI.matrix=previous;
        }

        internal void Hide()=>lens.enabled=false;
        internal void Dispose()
        {
            lens.enabled=false;
            lens.targetTexture=null;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(display);
            Object.Destroy(screen);
            panel.Release();
            optics.Release();
            Object.Destroy(actor.Skin.sharedMesh);
            Object.Destroy(actor.Skin.sharedMaterial);
            Object.Destroy(actor.Outfit.Plates);
            Object.Destroy(actor.Outfit.Finish);
            Object.Destroy(booth);
        }
    }
}
