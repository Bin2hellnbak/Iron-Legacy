using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Titanium.Harbor
{
    // Runs only for the package verifier. Uses virtual devices and never touches player saves.
    public sealed class HarborCheck : MonoBehaviour
    {
        bool failed;
        void OnEnable() => Application.logMessageReceived += Watch;
        void OnDisable() => Application.logMessageReceived -= Watch;
        void Watch(string message,string stack,LogType type)
        {
            if(type is LogType.Exception or LogType.Assert or LogType.Error) failed=true;
        }

        void Expect(bool ok,string action)
        {
            if(!ok) {failed=true; Debug.LogError("Harbor check failed at "+action);}
        }

        IEnumerator Start()
        {
            var p=GetComponent<HarborWalk>();
            var keys=InputSystem.AddDevice<Keyboard>();
            var pad=InputSystem.AddDevice<Gamepad>();
            yield return null;
            Expect(p.BuildId!="development" && p.View && p.Body,"startup");
            var skin=p.GetComponentInChildren<SkinnedMeshRenderer>();
            Expect(skin && skin.bones.Length==21 && skin.sharedMesh.vertexCount>10000,"skin");
            Expect(Footing.Below(HarborWalk.Spawn)==Surface.Concrete,"concrete footsteps");
            Expect(Footing.Below(new Vector3(10,1.6f,-2))==Surface.Steel,"steel footsteps");
            Expect(Footing.Below(new Vector3(15,3.2f,12))==Surface.Wood,"wood footsteps");
            for(int surface=0;surface<3;surface++)
            for(int variant=0;variant<6;variant++)
                Expect(HarborAudio.Take((Surface)surface,variant)!=null,"footstep sample");
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));
            for(int i=0;i<12;i++) yield return null;
            Expect(p.transform.position.z>HarborWalk.Spawn.z,"keyboard movement");
            InputSystem.QueueStateEvent(keys,new KeyboardState());
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.North));
            yield return null;
            yield return null;
            Expect(p.FirstPerson,"camera switch");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Start));
            yield return null;
            yield return null;
            Expect(p.Paused,"pause");
            Vector3 frozen=p.transform.position;
            InputSystem.QueueStateEvent(pad,new GamepadState { leftStick=Vector2.right });
            yield return null;
            yield return null;
            Expect(p.transform.position==frozen,"paused movement");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.Start));
            yield return null;
            yield return null;
            Expect(!p.Paused,"resume");
            InputSystem.QueueStateEvent(pad,new GamepadState { leftStick=Vector2.right, rightStick=Vector2.right, rightTrigger=1 });
            for(int i=0;i<15;i++) yield return null;
            Expect(p.transform.position.x>frozen.x && p.Yaw>0,"gamepad movement and orbit");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            Expect(p.transform.position.y>frozen.y,"jump");
            InputSystem.QueueStateEvent(pad,new GamepadState());
            InputSystem.QueueStateEvent(keys,new KeyboardState(Key.V));
            yield return null;
            yield return null;
            Expect(!p.FirstPerson,"third person");
            InputSystem.RemoveDevice(keys);
            InputSystem.RemoveDevice(pad);
            p.Respawn();
            for(int i=0;i<60;i++) p.Simulate(Vector2.zero,false,false,1/60f);
            Expect(p.Body.isGrounded && Mathf.Abs(p.transform.position.y)<.09f,"solid ground");
            int contacts=0;
            for(int i=0;i<120;i++)
            {
                p.Simulate(Vector2.up,true,false,1/60f);
                if (p.Rig.Contact>=0) contacts++;
            }
            Expect(contacts>=5 && contacts<=8,"running contacts");
            Expect(p.transform.position.z>-10,"sprint");
            p.Body.enabled=false;
            p.transform.position=new Vector3(10,.1f,-9);
            p.Body.enabled=true;
            for(int i=0;i<200;i++) p.Simulate(Vector2.up,true,false,1/60f);
            Expect(Mathf.Abs(p.transform.position.y-3.2f)<.09f,"ramp");
            for(int i=0;i<180;i++) p.Simulate(Vector2.right,true,false,1/60f);
            Expect(p.transform.position.x<20 && p.transform.position.x>18,"deck rail collision");
            for(int i=0;i<30;i++)
            {
                p.Simulate(Vector2.right,true,false,1/60f);
                Expect(p.Rig.Contact<0,"no steps into a wall");
            }
            p.Respawn();
            yield return null;
            if(!failed) Debug.Log("TM_SMOKE_PASS "+p.BuildId);
            Application.Quit(failed ? 1 : 0);
        }
    }
}
