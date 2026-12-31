// Millimetres on the original surface keep every fastener and cable in
// place as the panel moves. Filter the small details at gameplay distance.
half lineMask(float distance, float radius, float pixel) {
    return 1 - smoothstep(radius - pixel, radius + pixel, abs(distance));
}

half3 lining(float2 coord, float pixel, half3 reflection, half exposure) {
    half3 graphite = half3(.028,.036,.052);
    half3 steel = half3(.39,.46,.56);
    half3 brass = half3(.82,.52,.12);
    // Recessed vent, perforated backing and a machined retaining strip.
    float2 cell = frac(coord / float2(34,46) + .5) * float2(34,46) - float2(17,23);
    float2 q = abs(cell);
    float edge = min(16 - q.x, 22 - q.y) - .36 * max(0, q.x+q.y-28);
    half vent = lineMask(frac((cell.y-.22*cell.x)/5)*5-2.5, 1.38, pixel);
    half bore = lineMask(length(frac(coord/4)*4-2), .92, pixel);
    half3 inner = lerp(graphite, steel*.48, vent) * (1-.83*bore);
    half3 plate = lerp(steel*.34, inner, smoothstep(3,4,edge));
    plate += steel * lineMask(edge-2, .58, pixel);
    plate *= smoothstep(-.4, .85, edge);
    float pin = length(q - float2(11,17));
    plate = lerp(plate, steel*.9, lineMask(pin-1.52,.62,pixel));
    plate *= 1 - .65*lineMask(pin,.8,pixel);
    // Two gold conduits held together by cross braces between panels.
    float track = abs(cell.x - 5.5*clamp(cell.y/9,-1,1));
    plate = lerp(plate, graphite*.4, lineMask(track,4.2,pixel));
    plate = lerp(plate, brass, lineMask(track-1.84,.85,pixel));
    plate = lerp(plate, steel*.57, lineMask(cell.y,1.4,pixel)*lineMask(track,5,pixel));
    plate = lerp(plate, half3(.076,.092,.115), smoothstep(.85,2.3,pixel));
    return plate * (.38 + reflection*.70 + exposure*.57);
}

// Both sides of the same lens, in millimetres in the original rig.
float lensEdge(float3 p, out float y) {
    float u = abs(p.x-2.7)-52;
    y = p.y - (1748.8 + .192*u + .003*u*u);
    return max(abs(y)-3.9, max(-u-24-y*.65,u-22-y*.56));
}

// Hardware follows the rigid, milled plate in suit space. Both perspectives
// use the same height bands, lights, gaskets and metal response.
half3 plateLining(float3 mm, float pixel, float3 n, float3 v, half3 sky, half key)
{
    float x=abs(mm.x-2.7);
    float h=mm.y-1748.8;
    float y;
    float e=lensEdge(mm,y);
    float p=max(.055,pixel);
    float3 r=reflect(-v,n);
    float light=exp(-max(e,0)*.12);
    float facing=saturate(dot(n,v));
    float edge=pow(1-facing,3);
    float reflected=exp(-abs(r.y+.15)*9)+.45*exp(-abs(r.x+.35)*17);
    float highlight=pow(saturate(dot(r,normalize(float3(-.42,.61,.72)))),28);
    float2 uv=float2(x,h);
    float3 a=frac(float3(uv.xyx)*float3(5.113,6.731,7.27));
    a+=dot(a,a.zyx+31.73);
    float grit=frac((a.x+a.y)*a.z);
    float brush=sin(h*18+.43*sin(x*3)+.32*mm.z);
    float finish=1+(.26*(grit-.5)+.055*brush)*(1-smoothstep(.1,.36,p));
    half3 bounced=min(sky,1.4)*.18+half3(.11,.14,.17)*(.48+key);
    half3 steel=(bounced+half3(.38,.45,.51)*(.56*reflected+.68*highlight+.38*edge))*finish;
    half3 black=steel*half3(.093,.106,.121);
    half3 brass=half3(.53,.258,.071)*(.58+.69*reflected+.37*key)*finish;
    float bridge=x-.154*abs(h);
    float span=abs(x-47);

    // Honeycomb pressure liner beneath staggered heat shields.
    float2 cell=uv;
    cell.x+=.86*floor(cell.y/1.48);
    cell=(frac(cell/float2(1.72,1.48))-.5)*float2(1.72,1.48);
    float hole=max(abs(cell.x),dot(abs(cell),float2(.5,.866)));
    half3 c=black*(.38+.62*smoothstep(.49-p,.67+p,hole));
    c+=steel*.065*lineMask(hole-.62,.072,p)*saturate(cell.y+.47);
    float seat=1-smoothstep(23,27,e);
    float side=smoothstep(8,14,x);
    float flange=seat*side;
    c=lerp(c,steel*.27,flange);
    float seam=e-24.6;
    c*=1-.91*lineMask(seam,.54,p);
    c+=steel*.82*lineMask(seam+.77,.17,p);

    // Machined light trap and optical carrier. Space the grooves in mm
    // so angled faces keep a fixed pitch as the visor pivots.
    c=lerp(c,black*.49,1-smoothstep(11.5,12.7,e));
    c=lerp(c,steel*.61,1-smoothstep(5.7,6.4,e));
    c*=1-.84*lineMask(e-3.7,.43,p);
    c*=1-.78*lineMask(e-1.58,.23,p);
    c+=steel*(lineMask(e-.52,.19,p)+.59*lineMask(e-4.38,.13,p)+.84*lineMask(e-5.64,.18,p));
    c+=steel*.32*lineMask(e-7.12,.14,p);
    c+=steel*.34*lineMask(e-11.29,.15,p);

    // Two insulated conductors with curved highlights and dark retaining saddles.
    float wire=abs(e-9.4)-.88;
    float wireMask=lineMask(wire,.60,p);
    float retainer=abs(frac((x+.14*y)/13.6+.5)-.5)*13.6;
    float saddle=lineMask(retainer,1.19,p)*lineMask(e-9.4,2.22,p);
    c=lerp(c,brass*(.45+exp(-abs(wire+.19)*4)),wireMask);
    c=lerp(c,steel*(.43+.59*lineMask(retainer-.93,.16,p)),saddle);
    c*=1-.76*lineMask(retainer,.45,p)*saddle;

    // A recessed bank of fins with chamfered leading edges, alternating
    // pitch above and below the lenses, and two unbroken support rails.
    float vent=lineMask(e-18.4,3.96,p)*smoothstep(18,24,x)*(1-smoothstep(60,66,x));
    float ribs=frac((x+(h>0?.28:-.45)*y)/2.25)*2.25;
    half3 fin=black*.23+steel*(.36*lineMask(ribs-1.2,.49,p)+.56*lineMask(ribs-1.52,.12,p));
    c=lerp(c,fin,vent);
    c+=steel*.43*lineMask(abs(e-18.4)-4.32,.15,p)*side;
    float fold=abs(abs(h)-36);
    c=lerp(c,steel*.28,lineMask(fold,2.43,p)*(1-seat));
    c+=steel*.59*lineMask(fold-2.1,.14,p)*(1-seat);

    // Centre spine and inset service channel.
    c=lerp(c,steel*.4,1-smoothstep(6.5,8,bridge));
    c*=1-.84*lineMask(bridge-7.24,.48,p);
    c+=steel*.73*lineMask(bridge-6.49,.21,p);
    c*=1-.78*lineMask(x,3.36,p);
    float bars=frac((h+1)/3.6)*3.6;
    c+=steel*lineMask(x,2.47,p)*(.27*lineMask(bars-1,.66,p)+.62*lineMask(bars-1.46,.19,p));
    c+=brass*.59*lineMask(x-4.9,.18,p);

    // Counterbored rings, washer, socket head, and recessed hex.
    float2 screw=float2(span-18.7,abs(y)-16.55);
    float2 inner=float2(x-6.9,abs(h)-30.6);
    if(dot(inner,inner)<dot(screw,screw)) screw=inner;
    float radius=length(screw);
    float hex=max(abs(screw.x),dot(abs(screw),float2(.5,.866)));
    c*=1-.94*lineMask(radius,3.23,p);
    c+=steel*(.53+.37*saturate(screw.y))*lineMask(radius-3.12,.17,p);
    c+=steel*.39*lineMask(radius-2.24,.32,p);
    c+=steel*(.42+.46*saturate(-screw.y))*lineMask(radius,1.74,p)*(1-lineMask(hex,.81,p));
    c+=steel*.57*lineMask(hex-.93,.11,p);
    float ao=.13+.17*key+.46*light+.052*reflected;
    c*=ao*(.56+.44*facing);
    c+=half3(.39,.62,.78)*(.38*lineMask(e-.31,.15,p)+.026*light);
    return c;
}
