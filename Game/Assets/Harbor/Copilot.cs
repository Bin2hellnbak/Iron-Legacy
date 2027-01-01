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
        float until, quiet;
        bool fish, listening, ready, installed, loading, asking, muted;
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
                Show("Speech helper unavailable. Use J to type.");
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
            if(!active && !finish) serial++;
            if(active==listening) return;
            ready=false;
            listening=active;
            if(active) Send("listen "+(++serial));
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
            bool held=kb?.bKey.isPressed==true;
            if(mode==1 && held && (pending!=null || speaker.isPlaying)) Hush();
            bool want=allowed && (mode==2 || mode==1 && held);
            if(want!=listening) Capture(want,allowed && mode==1 && !held);
            while(messages.TryDequeue(out var msg))
            {
                string prefix="heard "+serial+" ";
                if(msg=="ready "+serial) ready=listening;
                else if(msg.StartsWith(prefix) && allowed && mode!=0 && AwakeForInput)
                {
                    string words=msg.Substring(prefix.Length);
                    if(mode==1 || Clean(words).StartsWith("jarvis ")) Submit(words);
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
                if(kb?.jKey.wasPressedThisFrame!=true || p.Paused || p.Fitting || p.Falls.Locked) return false;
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
            string words=Regex.Replace(Clean(text),@"^jarvis\b *|^please | please$","").Trim();
            if(words.Length==0) return;
            if(Guide.Command(words)) return;
            switch(words)
            {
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
            request.timeout=60;
            yield return request.SendWebRequest();
            var clip=request.result==UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(request) : null;
            request.Dispose();
            pending=null;
            if(!clip) { Show(text+"   [Voice unavailable]"); yield break; }
            Capture(false);
            speaker.clip=clip;
            speaker.Play();
            until=Time.unscaledTime+Mathf.Max(clip.length+1,5);
            while(speaker.isPlaying) yield return null;
            quiet=Time.unscaledTime+.35f;
            speaker.clip=null;
            Destroy(clip);
            speech=null;
        }
    }
}
