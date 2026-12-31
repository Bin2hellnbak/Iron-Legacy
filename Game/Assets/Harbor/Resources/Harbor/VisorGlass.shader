Shader "Titanium/VisorGlass"
{
    Properties
    {
        _MainTex ("Blit",2D) = "white" {}
        _Panel ("Width, height, scale, seconds",Vector) = (1280,720,1,0)
        _Rails ("Bearing, mode, travel, opacity",Vector) = (55,669,0,1)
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
            float4 _Panel, _Rails, _Dials, _Data;
            float4 vert(float4 vertex:POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            float stroke(float d,float halfWidth) {return 1-smoothstep(halfWidth-.55,halfWidth+.55,abs(d));}
            // Distances in a 1280 x 720 design space. Mirror the same machined
            // channels on the two cheeks, with a raised inner lip around each slot.
            float cutBox(float2 p,float2 b,float cut)
            {
                float2 d=abs(p)-b;
                return max(max(d.x,d.y), (d.x+d.y+cut)*.707107);
            }
            float ridge(float d,float w) {return saturate(1-abs(d)/w);}
            float hexWire(float2 p)
            {
                float2 size=float2(1,1.73205);
                float2 a=(frac(p/size+.5)-.5)*size;
                float2 b=(frac(p/size)-.5)*size;
                float2 q=abs(dot(a,a)<dot(b,b)?a:b);
                return smoothstep(.446,.491,max(dot(q,float2(.5,.866025)),q.x));
            }
            float seam(float d)
            {
                return .26*stroke(d-2,1.25)-.31*stroke(d,1.6)+.18*stroke(d+2.5,.7);
            }
            float3 metal(float2 m,float2 e,float slot)
            {
                float bevel=max(abs(e.y+e.x*.125)-83,abs(e.x)-210);
                float brow=m.y+175-.23*max(m.x-180,0);
                float jaw=m.y-84-.29*max(0,355-m.x);
                float nose=m.x-42-.36*max(0,m.y-26);
                float cheek=m.x-461+.24*m.y;
                float lo=cutBox(float2(m.x-247,jaw-79),float2(137,52),24);
                float groove=cutBox(float2(m.x-213,brow+39),float2(122,13),11);
                float rim=pow(saturate(1-abs(slot-11)/16),2);
                float brush=.5+.5*sin(m.y*2.3+sin(m.x*.16)*.46);
                float steel=.126+.055*cos(m.x*.017)+.048*sin(brow*.033)+.008*brush;
                steel+=.39*rim+.053*ridge(jaw,19)+.098*ridge(nose,28);
                steel+=.44*seam(brow)+.31*seam(brow+9)+.38*seam(jaw)+.45*seam(jaw-9);
                steel+=.31*seam(cheek)+.27*seam(cheek-10)+.29*seam(nose)*smoothstep(-5,60,m.y);
                steel+=.51*seam(slot-13)+.47*seam(slot-22)+.21*seam(slot-29);
                steel+=.23*seam(lo)+.33*seam(groove);
                steel+=.07*ridge(bevel,26);
                steel*=1-.65*step(lo,0)*smoothstep(.24,.35,abs(frac((m.x-.42*m.y)*.066)-.5));
                steel*=1-.71*step(groove,0)*smoothstep(.16,.29,abs(frac(m.x*.095)-.5));
                float fastener=min(length(float2(e.x-190,e.y+20)),length(float2(m.x-63,brow+37)));
                // Separate retaining blocks and fine, recessed wiring tracks.
                float bus=abs(cheek-45)-19;
                steel+=.31*seam(bus)-.065*step(bus,0);
                float clipPlate=cutBox(float2(cheek-45,frac((m.y+51)/155)*155-77),float2(27,14),8);
                steel+=.24*seam(clipPlate)+.038*step(clipPlate,0);
                float screw=min(fastener,length(float2(m.x-390,jaw-19)));
                fastener=screw;
                steel+=.45*seam(fastener-8)-.14*step(fastener,4);
                float3 c=max(.018,steel)*float3(.52,.72,.91);
                c+=float3(.39,.118,.019)*ridge(abs(brow-10)-1,1.9)*step(83,m.x);
                c+=float3(.35,.155,.041)*ridge(jaw-17,1.2)*step(215,m.x);
                c+=float3(.19,.097,.025)*stroke(abs(cheek-45)-7,1.7)*step(1,clipPlate);
                c+=float3(.08,.21,.32)*ridge(clipPlate+9,2);
                c*=.28+.72*smoothstep(.5,8,slot);
                return c;
            }
            float dial(float2 d,float ratio,float flip)
            {
                float r=length(d);
                if(r>86)return 0;
                float k=atan2(d.y,-d.x*flip+.0001)/6.283185+.5;
                float major=stroke((frac(k*12+.5)-.5)*32,1.4);
                float fine=stroke((frac(k*60+.5)-.5)*6,.45);
                float ticks=fine*step(52-6*major,r)*step(r,58);
                float hand=smoothstep(.128,.135,k)*(1-smoothstep(.874,.88,k));
                float progress=step(k,.14+.73*ratio);
                float arc=hand*(.53*stroke(r-63,1)+.82*stroke(r-67,1.6)*progress+.61*ticks);
                arc+=hand*stroke(r-73,.65)*step(.44,frac(k*6))*.59;
                arc+=stroke(r-41,.64)*.43*step(abs(d.y),27);
                arc+=stroke(r-64,2.5)*step(abs(k-(.14+.73*ratio)),.007);
                return arc;
            }

            float4 frag(float4 position:SV_POSITION) : SV_Target
            {
                float2 dim=_Panel.xy, pos=position.xy/_Panel.z, p=pos-dim*.5;
                float t=_Panel.w;
                float3 blue=float3(.033,.47,1);
                float3 ice=float3(.35,.91,1);
                float2 corner=dim*.5-abs(p);
                float edge=min(corner.x,corner.y);
                float2 dist=abs(p)/(dim*.5);
                float vignette=smoothstep(.54,1.45,length(dist));

                // Opaque interior, then two projected wavefronts. No scene copy
                // is required. Cleared pixels show the real camera underneath.
                float4 projection=0;
                if(t<.62)
                {
                    float travel=_Rails.z;
                    float lift=smoothstep(.17,.94,travel);
                    float2 m=float2(abs(p.x),p.y+lift*dim.y*1.31);
                    m*=1+.12*smoothstep(.055,.27,travel);
                    float2 e=m-float2(219,-33);
                    float slot=cutBox(float2(e.x,e.y+.126*e.x),float2(157,34),26);
                    float chin=dim.y*.55+.24*max(0,m.x-115);
                    float plate=smoothstep(-1,1,chin-m.y);
                    float3 surface=metal(m,e,slot);
                    float ignition=smoothstep(.05,.151,t);
                    float3 emit=blue*exp(-abs(slot)/29)*ignition;
                    float d=length(float2(max(0,abs(e.x)-108),e.y+.11*e.x));
                    float wave=saturate((t-.114)/.43)*(length(dim)*.55-112);
                    float delta=d-wave;
                    float clearView=smoothstep(-75,48,-delta)*smoothstep(.116,.235,t);
                    float fringe=ridge(delta,81)*smoothstep(.116,.176,t);
                    float spark=stroke(delta,1.6)*smoothstep(.116,.17,t);
                    float cover=smoothstep(-1,1,slot);
                    float wires=hexWire(m/21);
                    float3 face=surface*cover + emit + ignition*blue*(1-cover);
                    float alpha=plate*max(cover,ignition);
                    float blend=saturate(1-clearView+fringe*.42);
                    if(travel>0 || t<.117)
                       return float4(face+ice*stroke(slot,1.5)*ignition,alpha*_Rails.w);
                    float sweep=saturate(1-smoothstep(.35,.62,t));
                    float3 glow=ice*spark+blue*(fringe*.65+wires*fringe*.56);
                    float haze=sweep*(.16+.34*wires)*clearView;
                    if(t<.62)
                    {
                        float a=saturate(alpha*blend+haze+fringe);
                        float3 c=lerp(blue*.47,face,blend)+glow;
                        projection=float4(c,a*sweep);
                        if(t<.25) return float4(c,a*_Rails.w);
                    }
                }

                // Projected glass. Preserve a clear view along the centreline.
                float2 dl=pos-_Dials.xy, dr=pos-_Dials.zw;
                float top=pos.y-_Rails.x, low=pos.y-_Rails.y;
                float a=abs(p.x);
                float radius=length(p);
                float l=smoothstep(.43,.60,t),r=smoothstep(.49,.66,t);
                float head=smoothstep(.38,.53,t),mode=smoothstep(.56,.72,t);
                float boot=smoothstep(.26,.43,t)*(1-smoothstep(.79,1.12,t));
                float live=smoothstep(1.09,1.46,t);
                float ink=dial(dl,_Data.x/69,1)*l+dial(dr,saturate(_Data.y/75),-1)*r;
                float back=max((1-smoothstep(54,72,length(dl)))*l,(1-smoothstep(54,72,length(dr)))*r);
                float compass=cutBox(float2(p.x,top),float2(47,18),9);
                float badge=cutBox(float2(p.x,low),float2(85,16),12);
                back=max(back,max((1-smoothstep(0,14,compass))*head,(1-smoothstep(0,15,badge))*mode));
                ink+=stroke(compass,.7)*head*.84+stroke(badge,.66)*mode*.84;
                float span=lerp(120,235,live);
                float tape=step(55,a)*saturate((span-a)/46)*head;
                float off=p.x+_Data.z*4;
                float tick=abs(frac(off/20+.5)-.5)*20;
                float big=abs(frac(off/60+.5)-.5)*60;
                float len=lerp(6,14,step(big,1.5));
                ink+=tape*(stroke(tick,.85)*step(abs(top+len*.5),len*.5)+stroke(top-4,.55)*.65);
                back=max(back,tape*(1-smoothstep(4,25,abs(top))));
                ink+=mode*stroke(low,.8)*step(94,a)*saturate((170-a)/63);
                float edgeBar=corner.x-max(18,84-corner.y*.82);
                float rail=stroke(edgeBar,.84)*step(26,corner.y)*(.47+.45*step(corner.y,85));
                rail+=stroke(corner.y-26,.66)*step(63,corner.x)*saturate((220-corner.x)/152);
                rail+=stroke(corner.x-25,1)*step(abs(p.y),75)*step(.55,frac(pos.y/9));
                rail+=stroke(corner.x-40,.75)*step(abs(p.y),41);
                float marks=stroke(corner.y-32,1.2)*step(82,corner.x)*step(corner.x,143)*step(.36,frac(corner.x/8));
                ink+=live*(rail+.67*marks);
                // Rise and lock the compass pointer as the tape unfolds.
                ink+=head*stroke(top-26+abs(p.x)*.69,1.45)*step(a,8);
                float charge=smoothstep(.27,.84,t);
                float dots=step(a,61)*step(.3,frac(p.x/10))*stroke(low+25,1.6);
                ink+=dots*mode*step(p.x,charge*130-65)*(1-live);
                float crosshair=max(stroke(abs(p.x)-14,3.5)*stroke(p.y,.75),stroke(abs(p.y)-14,3.5)*stroke(p.x,.75));
                ink+=live*(.7*crosshair+.92*stroke(radius,1.75));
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
                float rim=live*vignette;
                float mesh=0;
                if(rim>.18)mesh=hexWire(p/20)*smoothstep(.18,.86,rim);
                float alpha=max(back*.73,rim*.46)+mesh*.066;
                float lens=exp(-abs(radius-77)*.12)*boot;
                float3 color=float3(.012,.081,.151)+blue*(mesh*.11+.42*lens);
                float band=max(stroke(min(length(dl),length(dr))-63,5)*.15*max(l,r),.11*stroke(compass,4)*head);
                ink+=band;
                float flash=ridge(t-1.31,.14);
                ink*=1+.35*flash;
                float aOut=max(alpha,saturate(ink));
                float3 added=lerp(color,ice,saturate(ink));
                float remain=projection.a*(1-aOut);
                float3 result=(projection.rgb*remain+added*aOut)/max(.0001,aOut+remain);
                return float4(result,(aOut+remain)*_Rails.w);
            }
            ENDHLSL
        }
    }
}
