using System;
using System.Collections;
using System.Collections.Concurrent;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;
using Process = System.Diagnostics.Process;

namespace Titanium.Harbor
{
    internal sealed partial class Copilot : MonoBehaviour
    {
        HarborWalk p;
        public FlightGuide Guide { get; private set; }
        public bool Typing { get; private set; }
        public string Reply { get; private set; }
        string draft="", progress="", key;
        int mode, serial;
        float until, quiet, wakeUntil;
        bool Armed => mode==2 && wakeUntil>Time.unscaledTime;
        bool Prompt => listening && (mode==1 || Armed);
        internal bool PrivateCommand => Armed || Typing || (speaker && speaker.isPlaying) || (mode==1 && GameKeys.Held(Keyboard.current,Key.K)==true);

        // Only wake grammar runs in standby. One short window accepts a
        // follow-up command, then dictation is disabled in the helper again.
        void HeardWords(string words)
        {
            string clean=Clean(words);
            if(mode==2)
            {
                if(clean=="jarvis")
                {
                    Capture(false);
                    wakeUntil=Time.unscaledTime+6;
                    until=0;
                    Capture(true);
                    return;
                }
                if(!Armed && !clean.StartsWith("jarvis ")) return;
                Capture(false);
            }
            heard=true;
            Submit(words);
        }
        internal bool TestWakeWindow()
        {
            if(!p.Testing) return false;
            mode=2;
            HeardWords("status");
            bool standby=!Prompt && !heard;
            HeardWords("Jarvis");
            bool manual=Armed && Prompt;
            HeardWords("voice check");
            bool consumed=!Prompt && !Armed && Reply==Greeting;
            HeardWords("Jarvis");
            wakeUntil=Time.unscaledTime-.1f;
            HeardWords("land");
            bool expired=!Prompt && !heard;
            Capture(false);
            mode=0;
            return standby && manual && consumed && expired;
        }

        bool fish, listening, ready, installed, loading, asking, muted;
        int level, peak;
        bool heard, preview;
        string voiceStatus="";
        const string Greeting="Systems online. I can hear you.";
        const string Preview="Voice check complete. Systems online.";
        Process host;
        readonly ConcurrentQueue<string> messages=new();
        AudioSource speaker;
        UnityWebRequest pending;
        Coroutine speech;
        public bool AwakeForInput => !p.Paused && !p.Fitting && !p.Title.Visible && !p.Settings.Visible &&
            !p.Falls.Locked && Application.isFocused;

        public void Init(HarborWalk player)
        {
            p=player;
            Guide=new FlightGuide(p,Say);
            if(p.Testing) return;
            key=Environment.GetEnvironmentVariable("FISH_API_KEY");
            mode=Mathf.Clamp(PlayerPrefs.GetInt("pilot.mic",0),0,2);
            fish=PlayerPrefs.GetInt("pilot.fish",0)==1 && !string.IsNullOrWhiteSpace(key);
            speaker=gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake=false;
            var dir=Path.Combine(Application.persistentDataPath,"Assistant","qwen15-b13893");
            installed=File.Exists(Path.Combine(dir,"assistant.gguf")) && File.Exists(Path.Combine(dir,"engine.zip"));
        }

        bool Send(string line)
        {
            if(p.Testing) return false;
            try
            {
                if(host==null || host.HasExited)
                {
                    host?.Dispose();
                    var info=new System.Diagnostics.ProcessStartInfo(Path.GetFullPath(Path.Combine(Application.dataPath,"..","IronVoice.exe")))
                    {
                        UseShellExecute=false, CreateNoWindow=true, RedirectStandardInput=true,
                        WindowStyle=System.Diagnostics.ProcessWindowStyle.Hidden, RedirectStandardOutput=true,
                        StandardOutputEncoding=Encoding.UTF8
                    };
                    info.EnvironmentVariables.Remove("FISH_API_KEY");
                    host=new Process {StartInfo=info};
                    host.OutputDataReceived+=(_,e)=>{if(e.Data!=null) messages.Enqueue(e.Data);};
                    host.Start();
                    host.BeginOutputReadLine();
                }
                host.StandardInput.WriteLine(line.Replace('\n',' ').Replace('\r',' '));
                host.StandardInput.Flush();
                return true;
            }
            catch
            {
                CloseHost();
                muted=true;
                Show("Speech helper unavailable. Use "+GameKeys.Name(Key.J)+" to type.");
                return false;
            }
        }

        void CloseHost()
        {
            try { host?.StandardInput.Close(); } catch {}
            host?.Dispose();
            host=null;
            listening=ready=loading=asking=false;
        }

        void OnDisable() { if(p) Suspend(); }
        void OnDestroy() { Hush(); CloseHost(); }

        void Capture(bool active,bool finish=false)
        {
            if(!active) wakeUntil=0;
            if(!active && !finish) serial++;
            if(active==listening) return;
            ready=false;
            listening=active;
            if(active)
            {
                heard=false;
                level=peak=0;
                Send((mode==2 && !Armed ? "wake " : "listen ")+(++serial));
            }
            else Send(finish ? "finish" : "mute");
        }

        public void Suspend()
        {
            Guide.Cancel();
            Capture(false);
            Hush();
        }

        void Update()
        {
            if(p.Testing || !p.enabled) return;
            if(host!=null && host.HasExited)
            {
                CloseHost(); muted=true;
                Show("Speech helper closed. Re-select the microphone in Settings.");
            }
            var kb=Keyboard.current;
            bool allowed=AwakeForInput && !muted && !speaker.isPlaying && Time.unscaledTime>=quiet;
            bool held=GameKeys.Held(kb,Key.K)==true;
            // Only a new press interrupts a previous reply. Recognition can
            // finish before key-up, while the server is still preparing audio.
            if(preview && (!p.Settings.Visible || !Application.isFocused)) Hush();
            if(mode==1 && GameKeys.Tap(kb,Key.K)==true && AwakeForInput && !preview) Hush();
            if(wakeUntil>0 && !Armed) Capture(false);
            bool want=allowed && (mode==2 || mode==1 && held);
            if(want!=listening) Capture(want,allowed && mode==1 && !held);
            while(messages.TryDequeue(out var msg))
            {
                string prefix="heard "+serial+" ";
                if(msg=="ready "+serial) ready=listening;
                else if(msg.StartsWith("level "+serial+" ") && listening)
                {
                    int.TryParse(msg.Substring(msg.LastIndexOf(' ')+1),out level);
                    peak=Mathf.Max(peak,level);
                }
                else if(msg=="ended "+serial && mode==1 && !heard && AwakeForInput)
                    Show(peak==0 ? "No mic signal. Check your headset mute and Windows input device." :
                        "I heard sound but missed the words. Hold "+GameKeys.Name(Key.K)+" until Listening, then say voice check.");
                else if(msg.StartsWith(prefix) && allowed && mode!=0 && AwakeForInput)
                {
                    HeardWords(msg.Substring(prefix.Length));
                }
                else if(msg.StartsWith("error "))
                {
                    muted=true; Capture(false);
                    Show(msg.Substring(6));
                }
                else if(msg.StartsWith("progress ")) progress=msg.Substring(9);
                else if(msg=="installed") { installed=true; loading=false; progress="Verified on this PC"; }
                else if(msg.StartsWith("answer "))
                {
                    asking=false;
                    if(AwakeForInput) Say(msg.Substring(7));
                    else Show(msg.Substring(7));
                }
                else if(msg.StartsWith("failed ") || msg.StartsWith("busy "))
                {
                    asking=loading=false;
                    progress=msg.Substring(msg.IndexOf(' ')+1);
                    Show(progress);
                }
            }
        }

        public bool InputBox(Keyboard kb)
        {
            if(!Typing)
            {
                if(GameKeys.Tap(kb,Key.J)!=true || p.Paused || p.Fitting || p.Falls.Locked) return false;
                Typing=true; draft=""; p.Pause(true);
            }
            else if(kb?.escapeKey.wasPressedThisFrame==true || kb?.enterKey.wasPressedThisFrame==true ||
                kb?.numpadEnterKey.wasPressedThisFrame==true)
            {
                Typing=false;
                p.Pause(false);
                if(!kb.escapeKey.wasPressedThisFrame) Submit(draft);
            }
            return true;
        }

        static string Clean(string text) => Regex.Replace(text.ToLowerInvariant(),@"[^a-z0-9]+"," ").Trim();

        public void Submit(string text)
        {
            if(Clean(text)=="jarvis") { Say(Greeting); return; }
            string words=Regex.Replace(Clean(text),@"^jarvis\b *|^please | please$","").Trim();
            if(words.Length==0) return;
            if(Guide.Command(words)) return;
            switch(words)
            {
                case "hello": case "hello jarvis": case "voice check": case "can you hear me":
                    Say(Greeting); return;
                case "suit up": case "call suit":
                    p.Delivery.Begin();
                    Say(p.Delivery.Active?"Suit inbound.":p.Rig.Outfit.Equipped?"Suit already fitted.":"Stand on solid ground."); return;
                case "open visor": case "close visor":
                    if(!p.Rig.Outfit.Equipped) { Say("Suit required."); return; }
                    if(p.Rig.Visor.Open!=words.StartsWith("open")) p.ChangeVisor();
                    Say("Visor command received."); return;
                case "status": case "where am i": case "how high am i": case "how fast am i":
                    var pos=p.transform.position;
                    Say($"Altitude {pos.y:0} metres. Speed {p.MeasuredSpeed:0} metres per second. North {pos.z:0}, east {pos.x:0}."); return;
                case "help": case "commands":
                    Say("Try suit up, mark here, fly to the nearest pad, fly to my waypoint, land, stop, status or open visor."); return;
            }
            if(!installed || loading) { Show("Say help for commands. Download local AI in Settings for general questions."); return; }
            if(asking) { Show("Still thinking about the previous question."); return; }
            text=Regex.Replace(text,@"^jarvis\b[ ,]*","",RegexOptions.IgnoreCase);
            asking=Send("ask "+text.Substring(0,Math.Min(300,text.Length)));
            if(asking) Show("Thinking on this PC...");
        }

        void Show(string text) { Reply=text; until=Time.unscaledTime+Mathf.Clamp(text.Length*.078f,5,30); }

        void Say(string text)
        {
            Show(text);
            if(!fish || p.Testing) return;
            Hush();
            speech=StartCoroutine(Speak(text));
        }

        [Serializable] sealed class Request
        {
            public string text;
            public string reference_id="612b878b113047d9a770c069c8b4fdfe";
            public string format="mp3";
        }

        void Hush()
        {
            if(preview) voiceStatus="";
            preview=false;
            if(speech!=null) StopCoroutine(speech);
            speech=null;
            pending?.Abort();
            pending?.Dispose();
            pending=null;
            if(speaker && speaker.clip)
            {
                speaker.Stop();
                Destroy(speaker.clip);
                speaker.clip=null;
                quiet=Time.unscaledTime+.35f;
            }
        }

        void TestVoice()
        {
            if(!fish || p.Testing) return;
            Hush();
            preview=true;
            voiceStatus="Preparing the selected voice...";
            speech=StartCoroutine(Speak(Preview));
        }

        IEnumerator Speak(string text)
        {
            var request=UnityWebRequestMultimedia.GetAudioClip("https://api.fish.audio/v1/tts",AudioType.MPEG);
            pending=request;
            request.method="POST";
            request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Request{text=text})));
            request.SetRequestHeader("Content-Type","application/json");
            request.SetRequestHeader("model","s3-pro-free");
            request.SetRequestHeader("Authorization","Bearer "+key.Trim());
            request.redirectLimit=0;
            request.timeout=120;
            yield return request.SendWebRequest();
            // Never let playback feed into the user's current push-to-talk turn.
            while(mode==1 && listening) yield return null;
            long code=request.responseCode;
            AudioClip clip=null;
            if(request.result==UnityWebRequest.Result.Success)
            {
                try { clip=DownloadHandlerAudioClip.GetContent(request); }
                catch(Exception) { clip=null; }
            }
            request.Dispose();
            pending=null;
            if(!clip)
            {
                voiceStatus=code==401 || code==403 ? "Voice access denied. Check FISH_API_KEY and restart." :
                    code==429 ? "Voice service busy. Try again shortly." : "Voice unavailable. Check the connection and try again.";
                if(!preview) Show(text+"   ["+voiceStatus+"]");
                preview=false;
                speech=null;
                yield break;
            }
            voiceStatus=preview ? "Playing voice check..." : "";
            Capture(false);
            speaker.clip=clip;
            speaker.Play();
            if(!preview) Show(text);
            if(!preview) until=Mathf.Max(until,Time.unscaledTime+clip.length+1);
            while(speaker.isPlaying) yield return null;
            quiet=Time.unscaledTime+.35f;
            speaker.clip=null;
            Destroy(clip);
            if(preview) voiceStatus="Voice check finished.";
            preview=false;
            speech=null;
        }
    }
}
