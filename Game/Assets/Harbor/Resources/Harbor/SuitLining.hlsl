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
