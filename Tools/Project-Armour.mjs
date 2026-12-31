// Run with node Tools/Project-Armour.mjs after changing the rigged suit.
// Bake a small orthographic instrument view of the original front surfaces.
// RG bytes carry suit zone + 1 (zero outside), then reflected intensity.
import fs from 'node:fs';
const dir = new URL('../Game/Assets/Harbor/Resources/Harbor/', import.meta.url);
const source = fs.readFileSync(new URL('Armour.bytes', dir));
const count=source.readInt32LE(), first=8+40*count;
const end=first+4*source.readInt32LE(4);
const width=120, height=264;
const depth=new Float32Array(width*height).fill(-2);
const image=Buffer.alloc(depth.length*2);
const v=[];
for(let i=0;i<count;i++) {
    const value=j=>source.readFloatLE(8+i*32+4*j);
    const joint=source[8+32*count+8*i];
    const x=value(0), y=value(1), z=value(2);
    const nx=value(3), ny=value(4), nz=value(5);
    let part;
    if(joint===21) part=1;
    else if(joint===3 || joint===4) part=0;
    else if(joint<3) part=y>1.24 ? 2 : 3;
    else {
        const side=joint>=13 ? 1 : 0;
        const zone=[4,y>1.44 ? 4:6,8,10,12,14,16,16][joint-5-side*8];
        part=zone+side;
    }
    const key=Math.max(0,-.61*nx+.68*ny+.4*nz);
    const light=.19+.62*key+.38*(1-Math.abs(nz))**2+.14*Math.max(0,nz);
    v.push({x:x*134+width/2,y:y*134+3,z,part,light});
}
for(let i=first;i<end;i+=12) {
    const a=v[source.readInt32LE(i)], b=v[source.readInt32LE(i+4)], c=v[source.readInt32LE(i+8)];
    const cross=(x,y,p,q)=>(p.x-x)*(q.y-y)-(p.y-y)*(q.x-x);
    const area=cross(a.x,a.y,b,c);
    if(Math.abs(area)<1e-6)continue;
    const bottom=Math.max(0,Math.floor(Math.min(a.y,b.y,c.y)));
    const left=Math.max(0,Math.floor(Math.min(a.x,b.x,c.x)));
    for(let y=bottom;y<Math.min(height,Math.max(a.y,b.y,c.y));y++)
    for(let x=left;x<Math.min(width,Math.max(a.x,b.x,c.x));x++){
        const u=cross(x+.5,y+.5,b,c)/area, t=cross(x+.5,y+.5,c,a)/area, s=1-u-t;
        if(Math.min(u,t,s)<0)continue;
        const k=y*width+x, z=u*a.z+t*b.z+s*c.z;
        if(z<depth[k])continue;
        depth[k]=z;
        image[2*k]=1+(u>t&&u>s?a:t>s?b:c).part;
        image[2*k+1]=Math.min(255,Math.round(255*(u*a.light+t*b.light+s*c.light)));
    }
}
if(new Set(image.filter((_,i)=>i%2===0)).size!==19) throw Error('Missing suit zone');
for(let i=width;i<depth.length-width;i++){
    if(!image[2*i])continue;
    if([i-width,i+width,i-1,i+1].some(j=>image[j*2]!==image[i*2]||Math.abs(depth[i]-depth[j])>.024))
        image[2*i+1]=242;
}
fs.writeFileSync(new URL('ArmourReadout.bytes',dir),image);
