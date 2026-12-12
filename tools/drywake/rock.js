// A rock run is a rectangular prism of half-metre cells [min inclusive,max exclusive].
// Empty cells are implicit. The same runs feed cutting, collision, camera and drawing.
// Keep untouched, distant towers compact. Expand a tower into its exact runs on approach.
const rockCell=.5;
const inBox=(a,b)=>a[0]<b[3]&&a[3]>b[0]&&a[1]<b[4]&&a[4]>b[1]&&a[2]<b[5]&&a[5]>b[2];
function rockRuns(b) {
    if(b.runs)return b.runs;
    const runs=b.runs=[];
    const rand=randomStream(floor(b.phase*9907));
    const l=round((b.z+b.vault)/rockCell),h=round((b.z+b.h)/rockCell);
    if(b.roof) {
        // The vault has a winding centreline, wider bedrock at the feet and
        // a deep exposed seam along its span. Each tongue is a solid run.
        const half=round(b.rx*1.74),span=round(b.ry*1.78),ox=round(b.x*2),oy=round(b.y*2);
        for(let x=-half;x<half;){
            const end=min(half,x+2+floor(rand()*6));
            const d=abs((x+end)*.5)/half;
            const width=round(span*(1.-.29*d*d));
            for(let y=-width;y<width;){
                const next=min(width,y+2+floor(rand()*5));
                const lateral=(x+end)*.25+1.44*sin(y*.16+b.phase)+1.7*cos(b.phase);
                const bend=clamp(abs(lateral)/(b.rx-19),0,1);
                const rise=sqrt(max(0,1.-bend*bend));
                const ribs=1.37*sin(x*.24+b.phase)+.51*cos(y*.3+x*.12)+.79*sin(y*.11);
                const depth=round(4+2*(b.vault-2)*(1.-rise)+ribs+rand()*4);
                const low=max(round(b.z*2),l-depth);
                const band=(floor((l-low)*.63)+floor(rand()*2))%6;
                runs.push([ox+x,oy+y,low,ox+end,oy+next,l,band]);
                if(rand()>.33)runs.push([ox+x,oy+y,low-1,ox+end-1,oy+next-1,low,(band+1)%6]);
                y=next;
            }
            x=end;
        }
    }
    for(let z=l;z<h;){
        const progress=(z-l)/(h-l);
        const top=min(h,z+2+floor(rand()*6));
        const ox=round((b.x+.032*b.rx*sin(progress*12+b.phase))/rockCell);
        const oy=round((b.y+.023*b.ry*sin(progress*19+b.phase))/rockCell);
        const width=round(b.rx*(1.006-progress*.128+.106*rand()+.056*sin(23*progress))/rockCell);
        const depth=round(b.ry*(.94+.068*rand())/rockCell);
        const band=floor(rand()*6);
        // Rough elliptical beds with interlocking ledges and broken shear faces.
        // Runs don't overlap within a bed. Where two formations overlap, a cut
        // subtracts from both and counts the shared cell only once.
        for(let row=-depth;row<depth;){
            const next=min(depth,row+3+floor(rand()*6));
            const d=abs((row+next)*.5/depth);
            const w=max(3,round(width*Math.pow(1-d**2.59,1/2.59)));
            const left=ox-w-floor(rand()*4),right=ox+w+floor(rand()*4);
            const y0=oy+row,y1=oy+next;
            runs.push([left,y0,z,right,y1,top,band]);
            // Delaminated flakes on the weathered ends face the valley.
            if(row===-depth||next===depth) {
                const south=row===-depth;
                for(let x=left;x<right;){
                    const end=min(right,x+2+floor(rand()*7));
                    const extension=1+floor(rand()*4);
                    const bottom=min(top-1,z+floor(rand()*3));
                    runs.push([x,south?y0-extension:y1,bottom,end,south?y0:y1+extension,top,
                        rand()>.5?band:floor(rand()*5)]);
                    x=end;
                }
            }
            if(top-z>2)for(const edge of [-1,1]){
                const r=edge===-1?left:right;
                const reach=1+floor(rand()*4),a=r+edge*reach;
                const shoulder=max(z+1,top-floor(rand()*3));
                runs.push([min(a,r),y0,z,max(a,r),y1,shoulder,(band+1)%6]);
                if(rand()>.36&&shoulder>z+1)runs.push([min(a,a+edge),y0,z,max(a,a+edge),y1-1,shoulder-1,band]);
            }
            row=next;
        }
        z=top;
    }
    return runs;
}
function nearRocks(point,radius,visit) {
    const [x,y,z]=point;
    for(const b of formations) {
        if(abs(x-b.x)>radius+1.21*b.rx+5||abs(y-b.y)>radius+1.1*b.ry+2||
            z+radius<b.z-1||z-radius>b.z+b.h+.5)continue;
        if(visit(b))return true;
    }
    return false;
}
function occupied(box) {
    const p=[0,1,2].map(i=>(box[i]+box[i+3])*.5*rockCell);
    const r=max(box[3]-box[0],box[4]-box[1],box[5]-box[2])*rockCell;
    return nearRocks(p,r,b=>rockRuns(b).some(run=>inBox(box,run)));
}
function traceStone(start,dir,limit=81) {
    const origin=start.map(n=>n/rockCell);
    const inv=dir.map(n=>rockCell/(n||1e-10));
    function slab(x0,y0,z0,x1,y1,z1){
        const x=(x0-origin[0])*inv[0],xx=(x1-origin[0])*inv[0];
        const y=(y0-origin[1])*inv[1],yy=(y1-origin[1])*inv[1];
        const z=(z0-origin[2])*inv[2],zz=(z1-origin[2])*inv[2];
        const enter=max(0,min(x,xx),min(y,yy),min(z,zz));
        return enter<=min(max(x,xx),max(y,yy),max(z,zz))?enter:Infinity;
    }
    let distance=limit;
    nearRocks(start,limit,b=>{
        const w=b.rx*1.21+5,d=b.ry*1.1+2;
        if(slab((b.x-w)*2,(b.y-d)*2,b.z*2-1,(b.x+w)*2,(b.y+d)*2,(b.z+b.h)*2+1)>distance)return;
        for(const r of rockRuns(b))distance=min(distance,slab(r[0],r[1],r[2],r[3],r[4],r[5]));
    });
    return distance;
}
// Split only runs touched by the cutter. The six remaining slabs are disjoint.
// Their newly exposed end faces show the intact cells beneath the old skin.
function excavate(point) {
    const [x,y,z]=point.map(n=>floor(n/rockCell));
    const tool=[x-4,y-4,z-4,x+5,y+5,z+5];
    const removed=new Set();
    nearRocks(point,4,b=>{
        const runs=rockRuns(b);
        const size=runs.length;
        for(let i=size-1;i>=0;i--){
            const r=runs[i];
            if(!inBox(r,tool))continue;
            b.cut=true;
            runs[i]=runs[runs.length-1];runs.pop();
            for(let k=0;k<3;k++){
                if(r[k]<tool[k]){
                    const left=r.slice();left[k+3]=tool[k];left[7]=true;
                    runs.push(left);r[k]=tool[k];
                }
                if(r[k+3]>tool[k+3]){
                    const right=r.slice();right[k]=tool[k+3];right[7]=true;
                    runs.push(right);r[k+3]=tool[k+3];
                }
            }
            for(let i=r[0];i<r[3];i++)for(let j=r[1];j<r[4];j++)for(let k=r[2];k<r[5];k++)
                removed.add(i+8192*j+67108864*k);
        }
    });
    return removed.size;
}
function rockContact(a,r,h,hit) {
    let depth=0,dx=0,dy=0,support=-Infinity;
    nearRocks(pos(a),max(h,r),b=>{
        for(const cell of rockRuns(b)) {
            const top=cell[5]*rockCell,bottom=cell[2]*rockCell;
            if(bottom>=a.z+h||top<a.z-.04)continue;
            const x0=cell[0]*rockCell-r,x1=cell[3]*rockCell+r;
            const y0=cell[1]*rockCell-r,y1=cell[4]*rockCell+r;
            if(a.x<=x0||a.x>=x1||a.y<=y0||a.y>=y1)continue;
            const side=min(a.x-x0,x1-a.x,a.y-y0,y1-a.y);
            if(top-a.z<=max(.18,-a.vz*dt+.04)&&a.vz<=0){
                support=max(support,top);
            } else if(a.z+h-bottom<max(.1,a.vz*dt+.05)&&a.vz>0){
                a.z=bottom-h;a.vz=0;
            } else if(side>depth) {
                depth=side;
                dx=side===a.x-x0?-1:side===x1-a.x?1:0;
                dy=dx?0:side===a.y-y0?-1:1;
            }
        }
    });
    if(depth>0)hit(dx,dy,depth);
    if(support>a.z){a.z=support;a.vz=0;}
    return support;
}
// Loose sand above bedrock is a height field. Cuts lower 2 m samples in 50 cm
// increments, and invalidate only overlapping surface tiles plus one normal ring.
const scuffs=[];
function digSand(point){
    let n=0;
    const x=round((point[0]+extent)/step),y=round((point[1]+extent)/step);
    for(let i=max(x-2,0);i<=min(count-1,x+2);i++)for(let j=max(y-2,0);j<=min(count-1,y+2);j++){
        const d=hypot(i-x,j-y);
        const drop=round(3.5*max(0,1-d/2.1))*.5;
        const t=j*count+i;
        if(drop>0&&heights[t]>bed(step*i-extent,step*j-extent)-12){heights[t]-=drop;n++;}
    }
    if(n)scuffs.push({x,y});
    return n;
}
function carve(start,dir) {
    const range=81;
    const t=traceStone(start,dir,range);
    for(let d=.85;d<t;d+=.38) {
        const p=add(start,dir,d);
        if(p[2]<=ground(...p))return {p,sand:true,count:digSand(p)};
    }
    if(t===range)return null;
    const p=add(start,dir,t+.46);
    return {p,sand:false,count:excavate(p)};
}
