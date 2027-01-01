using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Titanium.Harbor
{
    static class CallCheck
    {
        public static IEnumerator Run(HarborWalk p,Keyboard keys,Gamepad pad,Action<bool,string> expect)
        {
            expect(LookCursor.Capture(true,false,false) && !LookCursor.Capture(false,false,false)
                && !LookCursor.Capture(true,true,false) && !LookCursor.Capture(true,false,true),"mouse focus and menus");
            expect(LookCursor.Contains(-1920,40,0,1080,-962,550,-961,551)
                && !LookCursor.Contains(-1920,40,0,1080,-1920,0,1920,1080),"second monitor clip bounds");
            void KeyEvent(params Key[] value)=>InputSystem.QueueStateEvent(keys,new KeyboardState(value));
            var air=p.Delivery;
            p.Respawn();
            yield return null; yield return null;
            KeyEvent(Key.Q);
            yield return null; yield return null;
            expect(p.Choosing && p.Paused && p.CanWalk,"Q offers both fittings");
            KeyEvent(Key.Digit1);
            yield return null; yield return null;
            expect(!p.Paused && p.Gantry.Active && !air.Active,"walk option");
            KeyEvent(Key.T);
            yield return null; yield return null;
            KeyEvent();
            p.Respawn();
            p.Body.enabled=false;
            p.transform.position=CoastalCity.Pads[1]+Vector3.up*.06f;
            p.Body.enabled=true;
            for(int i=0;i<16;i++) p.Simulate(Vector2.zero,false,false,1/60f);
            p.ToggleView();
            var start=p.transform.position;
            var original=p.Rig.Skin.sharedMesh;
            KeyEvent(Key.Q);
            yield return null; yield return null;
            expect(p.Choosing && !p.CanWalk && p.Method==1,"rooftop offers delivery");
            KeyEvent(Key.Digit2);
            yield return null; yield return null;
            KeyEvent();
            expect(air.Active && !p.Gantry.Active && !p.Paused,"Q then 2");
            for(int i=0;i<145;i++) air.Step(1/30f);
            float before=air.Progress;
            p.Pause(true);
            air.Step(.5f);
            expect(air.Seated>0 && air.Progress==before,"partial delivery pause");
            p.Pause(false);
            p.ChangeOutfit();
            expect(!p.Fitting && p.Rig.Skin.sharedMesh==original && !p.Rig.Skin.forceRenderingOff
                && p.FirstPerson && !p.Rig.Outfit.Equipped,"cancel and restore");
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            expect(air.Active && !p.Choosing,"controller confirm");
            int steps=0,peak=0;
            bool travelling=false;
            for(int i=0;i<910 && air.Active;i++)
            {
                air.Step(1/60f);
                if(air.Seated>peak) {peak=air.Seated;steps++;}
                if(i==114)
                {
                    var rack=p.Rig.Skin.transform.Find("MK3 plates");
                    foreach(Transform child in rack)
                        if(child.name.StartsWith("Carrier ") && child.gameObject.activeInHierarchy &&
                            child.localPosition.magnitude>1) travelling=true;
                }
            }
            Debug.Log($"MK3 delivery {peak} plates in {steps} distinct lock frames");
            expect(peak==72 && steps>40 && travelling && !air.Active && p.Rig.Outfit.Equipped &&
                !p.Rig.Skin.forceRenderingOff && p.FirstPerson && Vector3.Distance(p.transform.position,start)<.08f,
                "all flying plates seated in place");
            p.ToggleFlight();
            expect(p.Flying,"flight after delivery");
            p.Respawn();
            p.ChangeOutfit();
            p.ToggleView();
            for(int i=0;i<12;i++) p.Simulate(Vector2.zero,false,false,1/60f);
            air.Begin();
            air.Step(.02f,true);
            expect(!air.Active && p.Rig.Outfit.Equipped,"skip delivery");
            p.ChangeOutfit();
            p.Respawn();
            yield return null;
        }
    }
}
