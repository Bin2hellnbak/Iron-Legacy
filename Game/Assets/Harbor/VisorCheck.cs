namespace Titanium.Harbor
{
    internal static class VisorCheck
    {
        internal static bool Cycle(int hz)
        {
            var display = new VisorDisplay();
            float dt = 1f/hz;
            void Tick(bool first=true, bool worn=true, bool paused=false, bool opening=false,
                float travel=0, bool menu=false) =>
                display.Advance(worn,first,menu,paused,opening,travel,dt);

            Tick(first:false);
            if (display.Visible) return false;
            Tick(opening:true,travel:1);
            if (display.Visible) return false;
            Tick(travel:.4f);
            if (!display.Visible || display.Clock!=0) return false;
            Tick();
            if (!display.Visible || display.Clock!=0) return false;
            for(int i=0;i<hz/3;i++) Tick();
            float midway=display.Clock;
            Tick(paused:true);
            if (display.Visible || midway!=display.Clock) return false;
            Tick(first:false);
            if (display.Visible) return false;
            Tick();
            if (!display.Visible || display.Clock<=midway) return false;
            Tick(opening:true,travel:.31f);
            if (display.Visible) return false;
            Tick(travel:.25f);
            Tick();
            if (!display.Visible || display.Clock!=0) return false;
            for(int i=0;i<hz*2;i++) Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;
            Tick(first:false);
            Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;
            Tick(worn:false);
            if (display.Visible || display.Clock!=0) return false;
            Tick();
            Tick(menu:true);
            return !display.Visible && display.Clock==0;
        }
    }
}
