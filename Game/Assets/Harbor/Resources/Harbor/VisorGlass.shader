Shader "Iron Legacy/VisorGlass"
{
    Properties
    {
        _MainTex ("Blit",2D) = "white" {}
        _ReverseLink ("Helmet link", Float) = 0
        _Panel ("Width, height, scale, seconds",Vector) = (1280,720,1,0)
        _Rails ("Bearing, mode, shutdown, opacity",Vector) = (55,669,0,1)
        _Dials ("Speed and altitude centres",Vector) = (128,599,1152,599)
        _Data ("Speed, height, bearing, flight",Vector) = (0,0,0,0)
    }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Panel, _Rails, _Dials, _Data, _Optics;
            float _ReverseLink;
            struct GlassVaryings { float4 position:SV_POSITION; float2 uv:TEXCOORD0; };
            GlassVaryings vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                GlassVaryings o;
                o.position=UnityObjectToClipPos(vertex);
                o.uv=uv;
                return o;
            }
            float stroke(float d,float halfWidth) {return 1-smoothstep(halfWidth-.55,halfWidth+.55+_ReverseLink*.77,abs(d));}
            float ridge(float d,float w) {return saturate(1-abs(d)/w);}
            float noise(float2 q)
            {
                float3 a=frac(q.xyx*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            // A continuous tape slides behind a fixed index on each side.
            float instrument(float2 d,float value,float side)
            {
                float x=d.x*side, y=d.y;
                float band=saturate((82-abs(y))*.04);
                float scale=y-value*3.2;
                float small=stroke(8*(frac(scale/8+.5)-.5),.48);
                float large=stroke(32*(frac(scale/32+.5)-.5),.67);
                float ticks=small*step(58,x)*step(x,64+8*large);
                float index=stroke(abs(y)+(x-51)*.68,.8)*step(39,x)*step(x,51);
                float divider=stroke(y-17,.48)*step(abs(x),31);
                return (.90*ticks+.70*stroke(x-56,.55)+index+.65*divider)*band;
            }

            float4 frag(GlassVaryings v) : SV_Target
            {
                float2 dim=_Panel.xy;
                float2 pos=_ReverseLink>0 ? float2(1-v.uv.x,1-v.uv.y)*dim : v.position.xy/_Panel.z;
                float2 p=pos-dim*.5;
                float t=_Panel.w;
                // An interrupted signal tears in bands then breaks into pixels.
                // Only the electronics shift. Camera and armour stay fixed.
                float powerOff=_Rails.z;
                float dropout=1, fail=0, streak=0;
                if(powerOff>0)
                {
                    float frame=floor(powerOff*17);
                    float strip=noise(float2(floor(pos.y/13),frame));
                    float grain=noise(floor(pos/float2(3,2))+frame);
                    float tear=step(.58,strip)*powerOff;
                    float shift=(strip-.68)*tear*195+(grain-.5)*powerOff*12;
                    pos.x+=shift;
                    p.x+=shift;
                    dropout=step(powerOff*.83,grain)*step(powerOff*.72,strip);
                    fail=tear*step(.60,grain)*(.4+.6*grain);
                    float stripe=noise(float2(floor(pos.y/2),frame));
                    float chunks=noise(float2(floor(pos.x/58)+frame,floor(pos.y/8)));
                    streak=step(.86,stripe)*step(.50,chunks)*(.36+.64*grain)*saturate(powerOff*4);
                }
                float3 blue=float3(.032,.39,.78);
                float3 ice=float3(.61,.86,.95);
                float3 amber=float3(1,.63,.23);
                float2 corner=dim*.5-abs(p);
                float edge=min(corner.x,corner.y);
                float2 dist=abs(p)/(dim*.5);
                float vignette=smoothstep(.54,1.45,length(dist));

                // The mesh renders the entire physical view. The glass only
                // contributes the two expanding light fields and instruments.
                float4 projection=0;
                if(t<.62)
                {
                    float2 q=float2(abs(p.x),p.y)-_Optics.xy;
                    float d=length(q);
                    float ignition=smoothstep(.05,.151,t)*(1-smoothstep(.151,.285,t));
                    float bloom=exp(-length(q/float2(142,32)))*ignition;
                    float wave=saturate((t-.114)/.43)*length(dim)*.60;
                    float delta=d-wave;
                    float clearView=smoothstep(-75,48,-delta)*smoothstep(.116,.235,t);
                    float fringe=ridge(delta,81)*smoothstep(.116,.176,t);
                    float spark=stroke(delta,1.6)*smoothstep(.116,.17,t);
                    float wires=stroke(6*frac(q.y/6)-3,.36)*.25;
                    float sweep=1-smoothstep(.35,.62,t);
                    float3 glow=ice*(spark+bloom)+blue*(fringe*.76+wires*fringe*.62);
                    float haze=(.16+.34*wires)*clearView;
                    float cover=saturate(haze+fringe+bloom*2);
                    projection=float4(blue*.47+glow,cover*sweep);
                    if(t<.25) return float4(projection.rgb,projection.a*_Rails.w*dropout);
                }

                // Projected glass. Preserve a clear view along the centreline.
                float2 dl=pos-_Dials.xy, dr=pos-_Dials.zw;
                float top=pos.y-_Rails.x;
                float a=abs(p.x);
                float radius=length(p);
                float l=smoothstep(.43,.60,t),r=smoothstep(.49,.66,t);
                float head=smoothstep(.38,.53,t);
                float boot=smoothstep(.26,.43,t)*(1-smoothstep(.79,1.12,t));
                float live=smoothstep(1.09,1.46,t);
                float ink=instrument(dl,_Data.x,-1)*l+instrument(dr,_Data.y,1)*r;
                float back=max(l*exp(-dot(dl/float2(87,61),dl/float2(87,61))),
                               r*exp(-dot(dr/float2(87,61),dr/float2(87,61))));
                float warm=0;
                float span=lerp(135,259,live);
                float tape=step(56,a)*saturate((span-a)/67)*head;
                float off=p.x+_Data.z*4;
                float tick=abs(frac(off/20+.5)-.5)*20;
                float big=abs(frac(off/60+.5)-.5)*60;
                float len=lerp(5,12,step(big,1.15));
                ink+=tape*(stroke(tick,.55)*step(abs(top+len*.5),len*.5)+stroke(top+1,.42)*.46);
                back=max(back,(.63-.42*smoothstep(12,15,abs(top)))*(1-smoothstep(18,32,abs(top)))*saturate((span-a)/65)*head);
                warm+=head*stroke(top-18+abs(p.x)*.62,.95)*step(a,7);
                float charge=smoothstep(.27,.84,t);
                // A fine projected reference, leaving the centre unobstructed.
                float reticle=stroke(radius-16,.45)*step(11,abs(p.x))*step(abs(p.y),6);
                reticle+=stroke(p.y,.48)*stroke(a-22,3)+stroke(p.x,.48)*stroke(p.y-17,2.5);
                ink+=live*(reticle*.73+.67*stroke(radius,.84));
                float reveal=smoothstep(.98,1.46,t);
                float2 plate=pos-float2(103-28*(1-reveal),dim.y*.5-20);
                float2 q=plate/float2(57,108);
                back=max(back,exp(-dot(q,q))*.82*reveal);
                ink+=reveal*stroke(abs(plate.x)-42,.45)*step(abs(plate.y),54)*step(.80,frac(plate.y/18))*.60;
                // Optics have curved edges, a faint internal reflection and
                // sparse registration marks around the perimeter.
                float2 uv=abs(p)/(dim*.5);
                float curve=corner.x-14-66*pow(uv.y,4);
                float rail=stroke(curve,.47)*(.22+.39*smoothstep(.54,.91,uv.y))*(1-smoothstep(.87,.96,uv.y));
                float cornerBand=smoothstep(.64,.9,uv.x)*smoothstep(.73,.92,uv.y);
                rail+=stroke(corner.y-14-20*pow(uv.x,4),.44)*cornerBand*.66*(1-smoothstep(.84,.94,uv.x));
                rail+=stroke(curve-7,.48)*step(abs(p.y),42)*step(.71,frac(p.y/12))*.53;
                ink+=live*rail;
                float shine=exp(-abs(curve-3)*.17)*(.28+.62*uv.y);
                float fresnel=pow(saturate(max(uv.x,uv.y)),9);
                if(boot>0)
                {
                    float angle=atan2(p.y,p.x+.001)/6.283185;
                    float ring=radius-77;
                    float cut=step(.15,frac(angle*3+t*1.42));
                    float hash=abs(frac(angle*54+.5)-.5)*8;
                    float spin=frac(angle-t*1.4);
                    ink+=boot*(stroke(ring,1.4)*cut+.63*stroke(ring-11,.7)+
                        stroke(ring-6,2)*stroke(hash,.62)+stroke(ring+6,1.4)*step(.78,spin));
                    float lock=step(abs(p.y-37),2.0)*step(a,33)*step(.2,frac((p.x+35)/7));
                    ink+=boot*(lock*step(p.x,charge*70-35)+.44*stroke(ring+14,1.8)*step(.54,frac(angle*9-t)));
                    float emblem=stroke(p.y+35+a*.40,1.65)*step(a,16)+stroke(p.x,1.52)*step(abs(p.y+31),5);
                    ink+=boot*saturate(emblem);
                    back=max(back,(1-smoothstep(76,105,radius))*boot);
                }
                if(_ReverseLink>0)
                {
                    // Only the projected instruments are visible from behind.
                    // Reflections and the boundary of the glass face the pilot.
                    float instruments=max(0,ink-live*rail);
                    return float4(lerp(float3(.06,.68,1),amber,saturate(warm)),
                        saturate(instruments*2.6+warm)*.9);
                }
                float rim=live*vignette;
                float alpha=max(back*.74,rim*.51+fresnel*.13*live);
                float lens=exp(-abs(radius-77)*.12)*boot;
                float3 color=float3(.008,.031,.054)+blue*(.36*lens+.15*shine*live);
                float halo=live*(shine*.10+cornerBand*.045);
                float aOut=saturate(max(alpha,max(ink,warm))+halo);
                float3 added=lerp(color,ice,saturate(ink+halo));
                added=lerp(added,amber,saturate(warm));
                float remain=projection.a*(1-aOut);
                float3 result=(projection.rgb*remain+added*aOut)/max(.0001,aOut+remain);
                float signal=saturate(ink*3+rim*.46+back*.4+projection.a);
                float fleck=fail*signal+streak*(.29+signal);
                return float4(result+ice*fleck+blue*streak*.8,saturate((aOut+remain)*dropout+fleck)*_Rails.w);
            }
            ENDHLSL
        }
    }
}
