namespace Titanium.Harbor
{
    internal static class VisorCheck
    {
        internal static bool Terrain()
        {
            if(HarborWalk.Exposure(81,0)!=0 || HarborWalk.Exposure(15,1)!=0 ||
                HarborWalk.Exposure(81,1)<.99f || HarborWalk.Exposure(70,1)<=HarborWalk.Exposure(45,1) ||
                HarborWalk.Exposure(60,.35f)>=HarborWalk.Exposure(60,1))return false;
            var pulse=new TerrainPulse();
            pulse.Begin();
            pulse.Advance(true,.5f);
            if(pulse.Active) return false;
            pulse.Advance(true,.5f);
            if(!pulse.Active || pulse.Radius<=10 || pulse.Radius>=60) return false;
            pulse.Advance(true,1.42f);
            if(!pulse.Active || pulse.Radius<300) return false;
            pulse.Advance(true,1.5f);
            if(pulse.Active) return false;
            for(int i=0;i<200;i++)
            {
                pulse.Advance(true,.25f);
                if(pulse.Active) return false;
            }
            pulse.Advance(false,0);
            if(pulse.Active) return false;
            var map=UnityEngine.Resources.Load<UnityEngine.TextAsset>("Harbor/ArmourReadout").bytes;
            if(map.Length!=SuitPanel.W*SuitPanel.H*2) return false;
            int zones=0;
            for(int i=0;i<map.Length;i+=2)
            {
                if(map[i]>18) return false;
                zones|=1<<map[i];
            }
            return zones==0x7FFFF;
        }

        internal static bool Battery()
        {
            var d=new VisorDisplay();
            void Tick(float dt,bool flying=false,bool equipped=true,bool paused=false) =>
                d.Advance(equipped,true,false,paused,false,0,dt,flying);

            Tick(3600,paused:true);
            if(d.Charge!=1) return false;
            Tick(43200);
            if(d.Charge!=.5f) return false;
            Tick(21599,true);
            if(d.Charge<=0 || !d.Powered) return false;
            // Switch off in normal frame steps at depletion.
            for(int i=0;i<62;i++) Tick(1f/60,true);
            if(d.Charge!=0 || d.Powered || d.Shutdown<=0) return false;
            Tick(1);
            if(!d.Visible || d.Clock!=0) return false;
            Tick(3600,equipped:false);
            if(d.Charge!=.5f) return false;
            Tick(7200,equipped:false);
            Tick(0);
            return d.Charge==1 && d.Powered && d.Clock==0;
        }

        internal static bool Lining(UnityEngine.Mesh suit)
        {
            var indices=suit.GetTriangles(0);
            var uv=suit.uv;
            var weights=suit.boneWeights;
            var v=suit.vertices;
            var rest=new System.Collections.Generic.List<UnityEngine.Vector4>();
            suit.GetUVs(1,rest);
            int count=0;
            foreach(int i in indices)
            {
                bool lining=weights[i].boneIndex0==HelmetInterior.Joint && uv[i].x<-.5f;
                if((rest[i].w>.5f)!=lining || (UnityEngine.Vector3)rest[i]!=v[i]) return false;
                if(!lining) continue;
                if(weights[i].weight0!=1) return false;
                count++;
            }
            return count>18000;
        }

        internal static bool Cycle(int hz)
        {
            var display = new VisorDisplay();
            float dt = 1f/hz;
            void Tick(bool first=true, bool worn=true, bool paused=false, bool opening=false,
                float travel=0, bool menu=false) =>
                display.Advance(worn,first,menu,paused,opening,travel,dt);

            Tick(first:false);
            if (display.Visible || !display.Powered) return false;
            Tick();
            if(!display.Visible || display.Clock!=VisorDisplay.Duration)return false;
            Tick(opening:true,travel:1);
            if (display.Visible) return false;
            Tick(travel:.4f);
            if (!display.Visible || display.Clock!=0) return false;
            Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;

            // A fresh fitting still boots once if its first seal is in view.
            Tick(worn:false);
            Tick(opening:true,travel:1);
            Tick(travel:.2f);
            Tick();
            if (!display.Powered || display.Clock!=0) return false;
            for(int i=0;i<hz/3;i++) Tick();
            float midway=display.Clock;
            Tick(paused:true);
            if (display.Visible || midway!=display.Clock) return false;
            Tick(first:false);
            if (display.Visible) return false;
            Tick();
            if (!display.Visible || display.Clock<=midway) return false;
            Tick(opening:true,travel:.31f);
            if (!display.Visible || display.Powered || display.Shutdown!=0) return false;
            Tick(travel:.25f);
            Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;
            for(int i=0;i<hz*2;i++) Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;
            Tick(first:false);
            Tick();
            if (!display.Visible || display.Clock!=VisorDisplay.Duration) return false;
            display.Toggle();
            Tick();
            if (!display.Visible || display.Powered || display.Shutdown<=0) return false;
            for(int i=0;i<hz/4;i++) Tick();
            if (!display.Visible || display.Clock!=0 || display.Shutdown!=0) return false;
            display.Toggle();
            Tick();
            if(!display.Powered || display.Clock!=VisorDisplay.Duration) return false;
            for(int i=0;i<hz;i++) Tick();
            Tick(opening:true,travel:.03f);
            if (display.Powered || display.Shutdown<=0) return false;
            Tick(opening:true,travel:1);
            if (display.Visible || display.Clock!=0) return false;
            Tick(worn:false);
            if (display.Visible || display.Clock!=0) return false;
            Tick();
            if(!display.Powered || display.Clock!=0) return false;
            int sweeps=0;
            bool previous=false;
            for(int i=0;i<36*hz;i++)
            {
                Tick();
                if(display.Surveying && !previous)sweeps++;
                previous=display.Surveying;
            }
            if(sweeps!=1) return false;
            Tick(opening:true,travel:1);
            Tick(first:false);
            for(int i=0;i<4*hz;i++)
            {
                Tick();
                if(display.Surveying)return false;
            }
            Tick(menu:true);
            return !display.Visible && display.Clock==0;
        }
    }
}
