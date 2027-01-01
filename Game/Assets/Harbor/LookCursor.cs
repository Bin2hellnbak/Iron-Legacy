using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Titanium.Harbor
{
    // Unity supplies relative motion. Also check the Windows clip after
    // resolution changes, when Unity can still report Locked but lose it.
    sealed class LookCursor
    {
        internal static bool Capture(bool focus,bool paused,bool menu) => focus && !paused && !menu;
        public void Sync(bool capture)
        {
            if(Application.isBatchMode) return;
            var state=capture?CursorLockMode.Locked:CursorLockMode.None;
            if(Cursor.lockState!=state) Cursor.lockState=state;
            if(Cursor.visible==capture) Cursor.visible=!capture;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!capture) { Release(); return; }
            IntPtr window=GetActiveWindow();
            if(window==IntPtr.Zero || window!=GetForegroundWindow()) { Release(); return; }
            if(!GetClientRect(window,out var area) || area.right<2 || area.bottom<2) { Release(); return; }
            Point origin=default;
            if(!ClientToScreen(window,ref origin) || !GetClipCursor(out var current)) return;
            area.left=origin.x;
            area.top=origin.y;
            area.right+=origin.x;
            area.bottom+=origin.y;
            // Retain Unity's tighter centre lock when it is already working.
            if(Contains(area.left,area.top,area.right,area.bottom,current.left,current.top,current.right,current.bottom)) return;
            if(ClipCursor(ref area)) { owned=true; last=area; }
#endif
        }

        internal static bool Contains(int x,int y,int right,int bottom,int a,int b,int c,int d) =>
            a>=x && b>=y && c<=right && d<=bottom && c>a && d>b;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)] struct Bounds { public int left,top,right,bottom; }
        [StructLayout(LayoutKind.Sequential)] struct Point { public int x,y; }
        bool owned;
        Bounds last;
        void Release()
        {
            if(!owned) return;
            owned=false;
            if(GetClipCursor(out var clip) && clip.Equals(last)) ClearClip(IntPtr.Zero);
        }

        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Bounds area);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Point origin);
        [DllImport("user32.dll")] static extern bool GetClipCursor(out Bounds area);
        [DllImport("user32.dll")] static extern bool ClipCursor(ref Bounds area);
        [DllImport("user32.dll",EntryPoint="ClipCursor")] static extern bool ClearClip(IntPtr none);
#endif
    }
}
