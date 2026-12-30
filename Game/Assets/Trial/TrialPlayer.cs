using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Titanium.Trial.Palette;

namespace Titanium.Trial
{
    public sealed class TrialPlayer : MonoBehaviour
    {
        public Course Run { get; } = new();
        public string BuildId { get; private set; }
        public float Best { get; private set; }
        public string RecordPath { get; private set; }

        TrackGraphic board;
        Text timer, record, hint, result, sub, status, notice;
        readonly Text[] numbers = new Text[Course.Gates.Length];
        Font font;
        InputAction move, point, click, reset, pause, quit;
        Vector2 direction, pointer;
        Vector2? destination;
        bool held, pressed, smoke;
        UpdateNotice updater;
        AudioSource source;
        AudioClip blip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), s => s == "-tmTrial"))
            {
                new GameObject("Harbor walk").AddComponent<Titanium.Harbor.HarborWalk>();
                return;
            }
            if (FindAnyObjectByType<TrialPlayer>() == null)
                new GameObject("Checkpoint trial").AddComponent<TrialPlayer>();
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            smoke = Array.Exists(Environment.GetCommandLineArgs(), s => s == "-tmSmoke");
            RecordPath = Path.Combine(Application.persistentDataPath, "trial-v1.txt");
            if (!smoke) Best = LoadRecord(RecordPath);
            string path = Path.Combine(Application.dataPath, "..", "VERSION.txt");
            string[] version = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
            BuildId = version.Length > 0 ? version[0] : "development";
            MakeDisplay();
            MakeSound();
            if (smoke) gameObject.AddComponent<SmokeCheck>();
            else
            {
                updater = new UpdateNotice(message => notice.text = message);
                updater.Check(version);
            }
        }

        public static float LoadRecord(string path)
        {
            try
            {
                if (File.Exists(path) && int.TryParse(File.ReadAllText(path), out int ms)
                    && ms > 0 && ms <= Course.Limit * 1000) return ms / 1000f;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { Debug.LogWarning("Record could not be read."); }
            return 0;
        }

        public static void SaveRecord(string path, float seconds)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, Mathf.RoundToInt(seconds * 1000).ToString());
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }

        void OnEnable()
        {
            move = InputSystem.actions.FindAction("Player/Move", true);
            point = InputSystem.actions.FindAction("UI/Point", true);
            click = InputSystem.actions.FindAction("UI/Click", true);
            move.performed += Steer;
            move.canceled += Steer;
            point.performed += Aim;
            click.performed += Press;
            click.canceled += Release;
            move.Enable();
            point.Enable();
            click.Enable();
            reset = Key("<Keyboard>/r", Restart);
            pause = Key("<Keyboard>/escape", Toggle);
            quit = Key("<Keyboard>/q", Quit);
        }

        static InputAction Key(string binding, Action<InputAction.CallbackContext> command)
        {
            var action = new InputAction(type: InputActionType.Button, binding: binding);
            action.performed += command;
            action.Enable();
            return action;
        }

        void OnDisable()
        {
            if (move != null) { move.performed -= Steer; move.canceled -= Steer; }
            if (point != null) point.performed -= Aim;
            if (click != null) { click.performed -= Press; click.canceled -= Release; }
            reset?.Dispose();
            pause?.Dispose();
            quit?.Dispose();
        }

        void Steer(InputAction.CallbackContext c) => direction = c.ReadValue<Vector2>();
        void Aim(InputAction.CallbackContext c) => pointer = c.ReadValue<Vector2>();
        void Press(InputAction.CallbackContext c) { held = c.ReadValueAsButton(); pressed |= held; }
        void Release(InputAction.CallbackContext c) => held = false;
        void Restart(InputAction.CallbackContext c) { destination = null; Run.Reset(); }
        void Toggle(InputAction.CallbackContext c) => Run.Pause();
        void Quit(InputAction.CallbackContext c) => Application.Quit();

        void OnApplicationFocus(bool focus)
        {
            if (focus || smoke) return;
            held = pressed = false;
            destination = null;
            direction = Vector2.zero;
            if (Run.State == Phase.Running) Run.Pause();
        }

        void Update()
        {
            if (smoke)
                Advance(direction, Time.unscaledDeltaTime);
            else
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(board.rectTransform, pointer, null, out Vector2 pos);
                bool footer = pos.y < -260;
                if (pressed && pos.y < -312 && pos.x > 190 && pos.x < 585 && notice.text.Length > 0)
                {
                    held = false;
                    updater.Install();
                }
                else if (pressed && footer && pos.y >= -312 && pos.x > 60)
                {
                    if (pos.x > 450) Application.Quit();
                    else if (pos.x > 275) { destination = null; Run.Reset(); }
                    else Run.Pause();
                    held = false;
                }
                else if (pressed && Run.State is Phase.Finished or Phase.Expired or Phase.Paused)
                {
                    if (Run.State == Phase.Paused) Run.Pause();
                    else { destination = null; Run.Reset(); }
                    held = false;
                }
                else if ((pressed || held) && !footer)
                    destination = new Vector2(Mathf.Clamp(pos.x, -542, 542), Mathf.Clamp(pos.y, -184, 174));
                pressed = false;
                Vector2 delta = destination.GetValueOrDefault(Run.Position) - Run.Position;
                if (direction.sqrMagnitude > 0.01f || delta.sqrMagnitude < 49) destination = null;
                Advance(destination.HasValue ? delta.normalized : direction, Time.unscaledDeltaTime);
            }
            Refresh();
        }

        public void Advance(Vector2 input, float dt)
        {
            int before = Run.Passed;
            Run.Step(input, dt);
            if (before == Run.Passed) return;
            if (!smoke) { source.pitch = 0.86f + Run.Passed * 0.16f; source.PlayOneShot(blip); }
            if (Run.State != Phase.Finished || smoke || (Best > 0 && Best <= Run.Elapsed)) return;
            Best = Run.Elapsed;
            try { SaveRecord(RecordPath, Best); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            { Debug.LogWarning("Best time is only available for this session."); }
        }

        void MakeSound()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            float[] samples = new float[6000];
            for (int i = 0; i < samples.Length; ++i)
            {
                float t = i / 44100f;
                samples[i] = 0.18f * Mathf.Sin(2 * Mathf.PI * (840 - 2100 * t) * t)
                    * Mathf.Clamp01(i / 160f) * Mathf.Exp(-35 * t);
            }
            blip = AudioClip.Create("Gate pulse", samples.Length, 1, 44100, false);
            blip.SetData(samples, 0);
        }

        void MakeDisplay()
        {
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = Ink;
                Camera.main.cullingMask = 0;
            }
            var canvas = new GameObject("Flight display", typeof(Canvas), typeof(CanvasScaler));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.GetComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1280, 720);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            board = new GameObject("Track", typeof(RectTransform), typeof(CanvasRenderer), typeof(TrackGraphic))
                .GetComponent<TrackGraphic>();
            board.transform.SetParent(canvas.transform, false);
            board.rectTransform.sizeDelta = scale.referenceResolution;
            board.Course = Run;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Label("TITANIUM MAN", -371, 290, 32, Ice, 245);
            Label("CHECKPOINT TRIAL", -145, 288, 16, Cyan, 182);
            status = Label("", 118, 288, 17, Slate, 200);
            record = Label("", 315, 288, 17, Slate, 185);
            timer = Label("", 485, 289, 36, Ice, 166);
            for (int i = 0; i < numbers.Length; ++i)
                numbers[i] = Label("0" + (i + 1), Course.Gates[i].x, Course.Gates[i].y, 20, Ice, 52);
            result = Label("", 0, 26, 44, Ice, 850);
            sub = Label("", 0, -40, 21, Cyan, 960);
            hint = Label("", -266, -291, 17, Ice, 625, TextAnchor.MiddleLeft);
            Label("ESC  PAUSE", 189, -291, 16, Slate, 150);
            Label("R  RESET", 365, -291, 16, Slate, 140);
            Label("Q  QUIT", 518, -291, 16, Slate, 110);
            Label("BUILD  /  " + BuildId, -215, -330, 13, Slate, 725, TextAnchor.MiddleLeft);
            notice = Label("", 380, -330, 16, Amber, 392, TextAnchor.MiddleRight);
            Refresh();
        }

        Text Label(string value, float x, float y, int size, Color color, float width,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = new GameObject("Readout", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(board.transform, false);
            text.rectTransform.sizeDelta = new Vector2(width, 63);
            text.rectTransform.anchoredPosition = new Vector2(x, y);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.color = color;
            text.text = value;
            return text;
        }

        void Refresh()
        {
            board.SetVerticesDirty();
            status.text = $"GATES    {Run.Passed} / {Course.Gates.Length}";
            record.text = Best > 0 ? $"BEST    {Best:0.00}s" : "BEST    --";
            timer.text = $"{Course.Limit - Run.Elapsed:0.00}s";
            timer.color = Run.Elapsed >= 9 ? Amber : Ice;
            hint.text = Run.State == Phase.Ready
                ? "WASD, arrows or click   /   Reach 01, 02, 03 in 12s"
                : "Click the amber ring or steer through it.";
            for (int i = 0; i < numbers.Length; ++i)
            {
                numbers[i].enabled = Run.State is Phase.Ready or Phase.Running && i >= Run.Passed;
                numbers[i].color = i == Run.Passed ? Amber : Slate;
            }
            (result.text, sub.text) = Run.State switch
            {
                Phase.Finished => ("COURSE COMPLETE", $"{Run.Elapsed:0.00}s    /    Click or press R to retry"),
                Phase.Expired => ("TIME EXPIRED", "Click or press R to retry"),
                Phase.Paused => ("PAUSED", "Click or press Esc to resume"),
                _ => ("", "")
            };
        }
    }
}
