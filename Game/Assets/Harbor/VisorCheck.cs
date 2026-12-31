namespace Titanium.Harbor
{
    internal static class VisorCheck
    {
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
            var mesh=HelmetInterior.Extract(suit);
            try
            {
                var indices=suit.GetTriangles(0);
                var uv=suit.uv;
                var weights=suit.boneWeights;
                var v=suit.vertices;
                var rest=new System.Collections.Generic.List<UnityEngine.Vector3>();
                mesh.GetUVs(1,rest);
                var inner=mesh.triangles;
                int count=0;
                foreach(int i in indices)
                    if(weights[i].boneIndex0==21 && uv[i].x<-.5f)
                    {
                        if(count>=inner.Length || rest[inner[count]]!=v[i]) return false;
                        count++;
                    }
                return count==inner.Length && count>18000;
            }
            finally { UnityEngine.Object.Destroy(mesh); }
        }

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
            if (!display.Visible || display.Powered || display.Shutdown!=0) return false;
            Tick(travel:.25f);
            Tick();
            if (!display.Visible || display.Clock!=0) return false;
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
            if(!display.Powered || display.Clock!=0) return false;
            for(int i=0;i<hz;i++) Tick();
            Tick(opening:true,travel:.03f);
            if (display.Powered || display.Shutdown<=0) return false;
            Tick(opening:true,travel:1);
            if (display.Visible || display.Clock!=0) return false;
            Tick(worn:false);
            if (display.Visible || display.Clock!=0) return false;
            Tick();
            Tick(menu:true);
            return !display.Visible && display.Clock==0;
        }
    }
}
