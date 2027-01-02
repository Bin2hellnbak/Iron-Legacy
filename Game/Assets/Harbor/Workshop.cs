using UnityEngine;
using UnityEngine.InputSystem;

namespace Titanium.Harbor
{
    // One construction per world for now. w is the funded stage:
    // 0 empty, 1 surveyed, 2 steel delivered, 3 powered.
    internal sealed partial class Workshop
    {
        const string SaveKey="world.gantry.v1";
        readonly HarborWalk p;
        readonly Transform station,ghost;
        readonly AssemblyProjection projection;
        Vector4 state,local;
        bool placing,valid;
        internal bool Placing => placing;
        float reach=10,angle,rotationSpeed,localAngle;
        internal float Angle { get; private set; }
        int category;
        Vector3 aim;
        internal bool Browsing {get;private set;}
        internal int Stage => (int)state.w;
        internal Vector4 State => state;
        internal bool Powered => Stage==3;
        internal bool Near => Stage>0 && Vector3.Distance(p.transform.position,(Vector3)state)<5;
        internal bool OwnsSuit {get;private set;}

        internal Workshop(HarborWalk owner)
        {
            p=owner;
            var kit=new Yard();
            ServiceBay.Build(kit);
            kit.Flush();
            station=kit.Root;
            station.name="Constructed gantry";
            projection=new AssemblyProjection(station,p.Gantry.Machinery.ParkedTools);
            ghost=projection.Root;
            if(!p.Testing)
            {
                localAngle=PlayerPrefs.GetFloat(SaveKey+".angle",0);
                OwnsSuit=PlayerPrefs.GetInt("world.mk3.v1",0)==1;
                if(PlayerPrefs.HasKey(SaveKey))
                {
                    var saved=JsonUtility.FromJson<Vector4>(PlayerPrefs.GetString(SaveKey));
                    if(saved.w>=1 && saved.w<=3 && saved.sqrMagnitude<1e7f) local=saved;
                }
            }
            RestoreStock();
            Apply(local,false,localAngle);
        }

        internal void EarnSuit()
        {
            if(OwnsSuit) return;
            OwnsSuit=true;
            if(!p.Testing) { PlayerPrefs.SetInt("world.mk3.v1",1); PlayerPrefs.Save(); }
        }

        internal void Restore()
        {
            RestoreStock();
            Apply(local,false,localAngle);
        }

        internal void Apply(Vector4 value,bool persist,float yaw)
        {
            state=value;
            placing=false;
            var point=(Vector3)value;
            Angle=angle=yaw;
            ServiceBay.Turn=Quaternion.Euler(0,yaw,0);
            station.SetPositionAndRotation(point,ServiceBay.Turn);
            ServiceBay.Pad=point+Vector3.up*.15f;
            ServiceBay.Built=Powered;
            station.gameObject.SetActive(Powered);
            p.Gantry.Machinery.Locate(Powered);
            Ghost(point,Stage>0 && !Powered,true);
            Physics.SyncTransforms();
            if(!persist) return;
            local=value;
            localAngle=Angle;
            if(p.Testing) return;
            PlayerPrefs.SetFloat(SaveKey+".angle",Angle);
            PlayerPrefs.SetString(SaveKey,JsonUtility.ToJson(value));
            PlayerPrefs.Save();
        }

        void Ghost(Vector3 at,bool show,bool allowed)
        {
            ghost.SetPositionAndRotation(at,Quaternion.Euler(0,angle,0));
            ghost.gameObject.SetActive(show);
            projection.Tint(allowed);
        }

        internal static bool Clear(Vector3 at,float yaw=0)
        {
            if(!(Mathf.Abs(yaw)<=360)) return false;
            var orientation=Quaternion.Euler(0,yaw,0);
            if(!(at.sqrMagnitude<1e7f) || at.y<-.15f ||
                Vector3.Distance(at,HighPass.Start)<7 || Vector3.Distance(at,HarborWalk.Spawn)<7) return false;
            if(Physics.CheckBox(at+orientation*new Vector3(0,2.72f,.4f),new Vector3(4.62f,2.6f,4.73f),
                orientation,1,QueryTriggerInteraction.Ignore)) return false;
            for(int z=-2;z<=2;z++)
            for(int x=-2;x<=2;x++)
            {
                var top=at+orientation*new Vector3(x*2.25f,.5f,.4f+z*2.3f);
                if(!Physics.Raycast(top,Vector3.down,out var hit,.65f,1,QueryTriggerInteraction.Ignore) ||
                    hit.normal.y<.975f || Mathf.Abs(hit.point.y-at.y)>.115f) return false;
            }
            return true;
        }

        // The host validates the requested stage, range and footprint again.
        internal bool Accept(int expected,Vector3 at,Vector3 actor,float yaw=0)
        {
            if(!(actor.sqrMagnitude<1e7f)) return false;
            if(expected<0) return Transfer(expected,at,actor);
            if(Stage!=expected || Powered || (Stage>0 && Count(Stage)==0)) return false;
            if(Stage==0)
            {
                if(Vector3.Distance(actor,at)>19 || Vector3.Distance(actor,at)<6.5f || !Clear(at,yaw)) return false;
            }
            else
            {
                at=state;
                if(Vector3.Distance(actor,at)>5.6f) return false;
            }
            Apply(new Vector4(at.x,at.y,at.z,Stage+1),true,Stage==0 ? yaw : Angle);
            return true;
        }

        void Request(Vector3 point)
        {
            if(p.Crew.Active) p.Crew.Construct(Stage,point,angle);
            else Accept(Stage,point,p.transform.position,angle);
        }

        void SelectPlan()
        {
            if(Stage!=0) return;
            Browsing=false;
            placing=true;
            angle=p.Yaw;
            rotationSpeed=0;
            p.Pause(false);
            aim=p.transform.position+Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*reach;
        }

        internal void Cancel()
        {
            if(placing) ghost.gameObject.SetActive(false);
            placing=Browsing=inventoryOpen=false;
            drag=selected=-1;
        }

        internal bool Input(Keyboard keys,Gamepad pad,Mouse mouse,float dt)
        {
            bool bag=GameKeys.Tap(keys,Key.I)==true;
            if(inventoryOpen)
            {
                if(bag || keys?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true)
                { Cancel(); p.Pause(false); }
                return true;
            }
            if(bag && !placing && !p.Paused && !p.Choosing && !p.Fitting && !p.Falls.Locked)
            {
                inventoryOpen=Browsing=true;
                p.Pause(true);
                return true;
            }
            if(!p.Paused && !p.Fitting && !p.Falls.Locked && !placing && !p.Choosing && NearestDrop()!=0 &&
                (GameKeys.Tap(keys,Key.E)==true || pad?.buttonWest.wasPressedThisFrame==true))
            {
                SendTransfer(-2-NearestDrop(),Vector3.zero);
                return true;
            }
            if(p.Choosing || p.Fitting || p.Rig.Outfit.Equipped || p.Falls.Locked)
            {
                Cancel();
                return false;
            }
            bool toggle=GameKeys.Tap(keys,Key.B)==true || pad?.dpad.down.wasPressedThisFrame==true;
            bool back=keys?.escapeKey.wasPressedThisFrame==true || pad?.buttonEast.wasPressedThisFrame==true;
            bool confirm=keys?.enterKey.wasPressedThisFrame==true || pad?.buttonSouth.wasPressedThisFrame==true;
            if(Browsing)
            {
                if(toggle || back) { Cancel(); p.Pause(false); }
                else if(confirm) SelectPlan();
                else if(keys?.leftArrowKey.wasPressedThisFrame==true || keys?.rightArrowKey.wasPressedThisFrame==true ||
                    pad?.dpad.left.wasPressedThisFrame==true || pad?.dpad.right.wasPressedThisFrame==true) category=1-category;
                return true;
            }
            if(p.Paused) { Cancel(); return false; }
            if(toggle && !placing && (p.Body.isGrounded || Footing.Contact(p.transform.position,out _,out _)))
            {
                Browsing=true;
                BeginThumbnail();
                p.Pause(true);
                return true;
            }
            if(placing)
            {
                if(toggle || back) { Cancel();return true; }
                var delta=mouse?.delta.ReadValue() ?? Vector2.zero;
                p.Look(delta*.096f+(pad?.rightStick.ReadValue() ?? Vector2.zero)*(dt*125));
                var move=pad?.leftStick.ReadValue()??Vector2.zero;
                if(keys!=null)
                {
                    move.x+=(GameKeys.Held(keys,Key.D)?1:0)-(GameKeys.Held(keys,Key.A)?1:0);
                    move.y+=(GameKeys.Held(keys,Key.W)?1:0)-(GameKeys.Held(keys,Key.S)?1:0);
                }
                p.Simulate(Vector2.ClampMagnitude(move,1),false,false,dt);
                if(p.Falls.Locked) { Cancel();return true; }
                float spin=(GameKeys.Held(keys,Key.E)==true || pad?.rightShoulder.isPressed==true?1:0)-
                    (GameKeys.Held(keys,Key.Q)==true || pad?.leftShoulder.isPressed==true?1:0);
                rotationSpeed=Mathf.MoveTowards(rotationSpeed,spin*85,dt*505);
                angle=Mathf.Repeat(angle+rotationSpeed*dt,360);
                bool pinned=mouse?.rightButton.isPressed==true || pad?.leftStickButton.isPressed==true;
                float change=(mouse?.scroll.ReadValue().y??0)*.009f+
                    ((pad?.rightTrigger.ReadValue()??0)-(pad?.leftTrigger.ReadValue()??0))*dt*8;
                reach=Mathf.Clamp(reach+change,7,17);
                var pos=p.transform.position;
                var target=pos+Quaternion.Euler(0,p.Yaw,0)*Vector3.forward*reach;
                if(!pinned) aim=Vector3.Lerp(aim,target,1-Mathf.Exp(-dt*16));
                valid=Physics.Raycast(aim+Vector3.up*4,Vector3.down,out var hit,9,1,QueryTriggerInteraction.Ignore);
                if(valid) aim.y=hit.point.y;
                float range=Vector3.Distance(pos,aim);
                valid &= range>=6.5f && range<=19 && Clear(aim,angle);
                Ghost(aim,true,valid);
                if(valid && (confirm || mouse?.leftButton.wasPressedThisFrame==true)) Request(aim);
                return true;
            }
            if(Stage>0 && !Powered && Near &&
                (GameKeys.Tap(keys,Key.E)==true || pad?.buttonWest.wasPressedThisFrame==true))
            {
                Request(state);
                return true;
            }
            return false;
        }
    }
}
