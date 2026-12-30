using System;
using System.IO;
using Titanium.Trial;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Titanium.Harbor
{
    public sealed class HarborWalk : MonoBehaviour
    {
        public static readonly Vector3 Spawn = new(0, .06f, -19);
        public bool FirstPerson { get; private set; }
        public bool Paused { get; private set; }
        public float Yaw { get; private set; }
        public string BuildId { get; private set; }
        public CharacterController Body { get; private set; }
        public Camera View { get; private set; }
        public WalkerRig Rig { get; private set; }
        public bool UsingPad { get; private set; }
        public string Notice { get; private set; }
        public bool Testing { get; private set; }

        Vector3 velocity;
        float pitch, vertical, grace, buffered, distance, bob, stride;
        bool sprinting, focused = true;
        HarborMenu menu;
        HarborAudio sound;
        const float Gravity = 18;

        void Awake()
        {
            Testing = Array.Exists(Environment.GetCommandLineArgs(), s => s == "-tmSmoke");
            string file = Path.Combine(Application.dataPath, "..", "VERSION.txt");
            var version = File.Exists(file) ? File.ReadAllLines(file) : Array.Empty<string>();
            BuildId = version.Length > 0 ? version[0] : "development";
            Application.targetFrameRate = Testing ? 120 : 100;
            View = Camera.main;
            View.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            View.nearClipPlane = .035f;
            View.farClipPlane = 1450;
            HarborMap.Create();
            gameObject.layer = 2;
            Body = gameObject.AddComponent<CharacterController>();
            Body.height = 1.91f;
            Body.radius = .32f;
            Body.center = Vector3.up * .965f;
            Body.skinWidth = .025f;
            Body.stepOffset = .28f;
            Body.slopeLimit = 48;
            Body.minMoveDistance = 0;
            Rig = new WalkerRig(transform);
            menu = gameObject.AddComponent<HarborMenu>();
            Respawn();
            if (Testing) gameObject.AddComponent<HarborCheck>();
            else
            {
                sound = gameObject.AddComponent<HarborAudio>();
                StartCoroutine(UpdateNotice.Check(version, message => Notice = message));
            }
        }

        public void Respawn()
        {
            Body.enabled = false;
            transform.position = Spawn;
            Body.enabled = true;
            velocity = Vector3.zero;
            vertical = grace = buffered = stride = bob = 0;
            sprinting = false;
            Yaw = 0;
            pitch = 9;
            distance = 3.65f;
            Rig.Reset();
            Pause(false);
            PlaceView(.016f);
        }

        void OnApplicationFocus(bool value)
        {
            focused = value;
            if (!value && Body && !Testing) Pause(true);
        }

        void OnDisable()
        {
            if (Testing) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Pause(bool value)
        {
            Paused = value;
            if (value) { buffered = 0; sprinting = false; menu.Selection = 0; }
            if (Testing) return;
            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
        }

        public void ToggleView()
        {
            FirstPerson = !FirstPerson;
            Rig.Show(!FirstPerson);
            distance = 3.65f;
            PlaceView(.016f);
        }

        void Update()
        {
            if (!Testing && !focused) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            float dt = Mathf.Clamp(Time.deltaTime, .0001f, .05f);
            Vector2 left = pad?.leftStick.ReadValue() ?? Vector2.zero;
            Vector2 right = pad?.rightStick.ReadValue() ?? Vector2.zero;
            Vector2 delta = mouse?.delta.ReadValue() ?? Vector2.zero;
            if (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame ||
                left.sqrMagnitude > .01f || right.sqrMagnitude > .01f)) UsingPad = true;
            if (kb?.anyKey.isPressed == true || delta.sqrMagnitude > 1) UsingPad = false;
            if (pad == null) { sprinting = false; UsingPad = false; }
            if (kb?.escapeKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
            {
                Pause(!Paused);
                return;
            }
            if (Paused) { menu.Navigate(kb, pad); return; }
            if (kb?.vKey.wasPressedThisFrame == true || pad?.buttonNorth.wasPressedThisFrame == true) ToggleView();
            if (kb?.rKey.wasPressedThisFrame == true || pad?.selectButton.wasPressedThisFrame == true)
            { Respawn(); return; }
            if (kb?.f1Key.wasPressedThisFrame == true || pad?.dpad.up.wasPressedThisFrame == true) menu.Hints();
            Vector2 keys = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) keys.y++;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) keys.y--;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) keys.x--;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) keys.x++;
            }
            // Input System stick controls have a radial dead zone. Mouse deltas are per frame.
            if (left.magnitude < .08f) { left = Vector2.zero; sprinting = false; }
            if (pad?.leftStickButton.wasPressedThisFrame == true && left != Vector2.zero) sprinting = !sprinting;
            Vector2 look = delta * .096f + right * right.magnitude * (165 * dt);
            Yaw = Mathf.Repeat(Yaw + look.x, 360);
            pitch = Mathf.Clamp(pitch - look.y, -74, 78);
            bool fast = kb?.shiftKey.isPressed == true || sprinting || pad?.rightTrigger.isPressed == true;
            bool jump = kb?.spaceKey.wasPressedThisFrame == true || pad?.buttonSouth.wasPressedThisFrame == true;
            Simulate(Vector2.ClampMagnitude(keys + left, 1), fast, jump, dt);
        }

        public void Simulate(Vector2 input, bool fast, bool jump, float dt)
        {
            bool landed = Body.isGrounded;
            grace = landed ? .105f : grace - dt;
            buffered = jump ? .13f : buffered - dt;
            Vector3 target = Quaternion.Euler(0, Yaw, 0) * new Vector3(input.x, 0, input.y) * (fast ? 5.65f : 2.25f);
            velocity = Vector3.MoveTowards(velocity, target, dt * (landed ? (input == Vector2.zero ? 28 : 19) : 7));
            if (landed && vertical < 0) vertical = -3;
            if (buffered > 0 && grace > 0)
            {
                vertical = 6.3f;
                buffered = grace = 0;
            }
            vertical = Mathf.Max(-34, vertical - Gravity * dt);
            Vector3 before = transform.position;
            var hit = Body.Move((velocity + Vector3.up * vertical) * dt);
            if ((hit & CollisionFlags.Above) != 0) vertical = Mathf.Min(0, vertical);
            if (transform.position.y < -3.7f) { Respawn(); return; }
            Vector3 motion = transform.position - before;
            motion.y = 0;
            float speed = motion.magnitude / dt;
            if (Body.isGrounded && !landed && vertical < -5) sound?.Step(1);
            if (Body.isGrounded) stride += motion.magnitude / Mathf.Lerp(.87f, 1.55f, Mathf.InverseLerp(2, 5.65f, speed));
            if (stride >= 1) { stride -= 1; sound?.Step(speed / 6); }
            bob = Mathf.Lerp(bob, Mathf.Sin(stride * 2 * Mathf.PI) * .018f * Mathf.Clamp01(speed / 2), dt * 14);
            Rig.Animate(motion / dt, Body.isGrounded, vertical, dt);
        }

        void LateUpdate()
        {
            if (!Paused) PlaceView(Time.deltaTime);
        }

        void PlaceView(float dt)
        {
            Quaternion rot = Quaternion.Euler(pitch, Yaw, 0);
            View.fieldOfView = FirstPerson ? 73 : 59;
            Vector3 focus = transform.position + Vector3.up * (FirstPerson ? 1.74f + bob : 1.36f);
            if (!FirstPerson)
            {
                Vector3 boom = rot * new Vector3(.42f, 0, -3.65f);
                float desired = boom.magnitude;
                if (Physics.SphereCast(focus, .19f, boom.normalized, out var contact, desired, 1, QueryTriggerInteraction.Ignore))
                    desired = Mathf.Max(.025f, contact.distance - .055f);
                distance = Mathf.Min(desired, distance + 6 * dt);
                focus += boom.normalized * distance;
                Rig.Show(distance > .52f);
            }
            View.transform.SetPositionAndRotation(focus, rot);
        }
    }
}
