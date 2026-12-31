using System.Collections.Generic;
using UnityEngine;

namespace Titanium.Harbor
{
    // A zero size tracks the current monitor. Persist dimensions, never an
    // index into the driver's list (refresh rates and ordering can change).
    internal sealed class DisplayOptions
    {
        const string Key = "Harbor.Display.";
        readonly bool live;
        readonly List<Vector2Int> sizes = new();
        Vector2Int desktop;
        int index;
        int settleUntil;
        float checkAfter;
        public bool Fullscreen { get; private set; } = true;
        public bool Sync { get; private set; } = true;
        public Vector2Int Size
        {
            get
            {
                // Leave room for the window frame and taskbar in Auto mode.
                if (index==0 && !Fullscreen)
                {
                    foreach (var size in sizes)
                        if (size.x<=desktop.x-24 && size.y<=desktop.y-88) return size;
                }
                return sizes[index];
            }
        }
        public string Resolution => (index==0 ? "Auto  " : "") + Size.x + " × " + Size.y;

        public DisplayOptions(bool testing)
        {
            live = !testing && !Application.isEditor && !Application.isBatchMode;
            if (!live)
            {
                Populate(new Vector2Int(1920,1080), System.Array.Empty<Resolution>(), Vector2Int.zero);
                return;
            }

            bool commandLine = System.Array.Exists(System.Environment.GetCommandLineArgs(),
                s => s.StartsWith("-screen-",System.StringComparison.OrdinalIgnoreCase));
            Sync = PlayerPrefs.GetInt(Key+"Sync",1)!=0;
            Fullscreen = commandLine ? Screen.fullScreen : PlayerPrefs.GetInt(Key+"Fullscreen",1)!=0;
            var saved = new Vector2Int(PlayerPrefs.GetInt(Key+"Width"),PlayerPrefs.GetInt(Key+"Height"));
            Populate(Monitor(),Screen.resolutions,saved);
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = Sync ? 1 : 0;
            if (!commandLine) ApplySize();
        }

        static Vector2Int Monitor()
        {
            var display = Screen.mainWindowDisplayInfo;
            if (display.width>0 && display.height>0) return new Vector2Int(display.width,display.height);
            var current = Screen.currentResolution;
            return new Vector2Int(current.width,current.height);
        }

        internal void Populate(Vector2Int monitor, Resolution[] supported, Vector2Int saved)
        {
            desktop = monitor;
            sizes.Clear();
            sizes.Add(monitor);
            foreach (var mode in supported) Add(mode.width,mode.height);
            // Some drivers report only one mode. Borderless and windowed
            // rendering can still offer smaller common 16:9 sizes.
            Add(2560,1440); Add(1920,1080); Add(1600,900); Add(1280,720);
            // Prefer resolutions in the current aspect ratio before letterboxed modes.
            sizes.Sort((a,b) => {
                bool fitsA = a.x*monitor.y==a.y*monitor.x, fitsB = b.x*monitor.y==b.y*monitor.x;
                if (fitsA!=fitsB) return fitsA ? -1 : 1;
                return (b.x*b.y).CompareTo(a.x*a.y);
            });
            index = Mathf.Max(0,sizes.IndexOf(saved));

            void Add(int w,int h)
            {
                var value = new Vector2Int(w,h);
                if (w>=1024 && h>=600 && w<=monitor.x && h<=monitor.y && !sizes.Contains(value))
                    sizes.Add(value);
            }
        }

        void ApplySize()
        {
            if (!live) return;
            // Unity applies the change at frame end. Don't mistake the old
            // window state for an Alt+Enter in the meantime.
            settleUntil = Time.frameCount+5;
            Screen.SetResolution(Size.x,Size.y,Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        public void Refresh()
        {
            if (!live || Time.frameCount<settleUntil) return;
            if (Screen.fullScreen!=Fullscreen)
            {
                Fullscreen = Screen.fullScreen;
                Save();
            }
            if (Time.unscaledTime<checkAfter) return;
            checkAfter=Time.unscaledTime+1;
            var monitor = Monitor();
            if (monitor==desktop || monitor.x<1 || monitor.y<1) return;
            Populate(monitor,Screen.resolutions,index==0 ? Vector2Int.zero : Size);
            ApplySize();
        }

        public void ToggleWindow()
        {
            Fullscreen = !Fullscreen;
            ApplySize();
            Save();
        }

        public void Cycle(int direction)
        {
            index = (index+direction+sizes.Count)%sizes.Count;
            ApplySize();
            Save();
        }

        public void ToggleSync()
        {
            Sync = !Sync;
            if (live) QualitySettings.vSyncCount = Sync ? 1 : 0;
            Save();
        }

        void Save()
        {
            if (!live) return;
            PlayerPrefs.SetInt(Key+"Fullscreen",Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(Key+"Sync",Sync ? 1 : 0);
            PlayerPrefs.SetInt(Key+"Width",index==0 ? 0 : Size.x);
            PlayerPrefs.SetInt(Key+"Height",index==0 ? 0 : Size.y);
            PlayerPrefs.Save();
        }
    }
}
