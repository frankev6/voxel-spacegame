// 25 cm occupied cells. Store one owner per cell, one record per intact part.
const cell=.25;
const voxelKey=(x,y,z)=>x+128*y+16384*z;
function cells(p, visit) {
    for(let i=0;i<p[4];i++) for(let j=0;j<p[5];j++) for(let k=0;k<p[6];k++)
        if(visit(p[1]+i,p[2]+j,p[3]+k)) return true;
    return false;
}
function centre(p) { return [(p[1]+p[4]*.5)*cell,-(p[2]+p[5]*.5)*cell,(p[3]+p[6]*.5)*cell]; }
const structural=i=>i<6||i>=9;
const blockMass=p=>structural(p[0])?p[4]*p[5]*p[6]*(p[0]>=9?1.02:2.72):[59,32,37][p[0]-6];
const strength=i=>i>=9?26:68;
class Assembly {
    constructor(plan) {
        this.parts=new Set();
        this.byCell=new Map();
        this.mass=0;
        this.version=0;
        for(const part of plan) this.mount([...part]);
        this.initialMass=this.mass;
    }
    mount(p) {
        p.hp=strength(p[0]);
        cells(p,(x,y,z)=>{this.byCell.set(voxelKey(x,y,z),p);});
        this.parts.add(p);
        this.mass+=blockMass(p);
        this.version++;
    }
    remove(p) {
        if(!this.parts.delete(p)) return;
        cells(p,(x,y,z)=>{this.byCell.delete(voxelKey(x,y,z));});
        this.mass-=blockMass(p);
        this.version++;
    }
    replace(p,index) {
        if(!this.parts.has(p)||!structural(p[0])||!structural(index)) return false;
        const [w,d,h]=art.sizes[index];
        if(p[4]!==((p[7]&1)?d:w)||p[5]!==((p[7]&1)?w:d)||p[6]!==h) return false;
        this.remove(p);
        p[0]=index;
        this.mount(p);
        return true;
    }
    fits(p) {
        if (p[3]<0 || p[3]+p[6]>32 || abs(p[1])>39 || abs(p[2])>39) return false;
        let adjacent=false;
        if(cells(p,(x,y,z)=>{
            const t=voxelKey(x,y,z);
            if(this.byCell.has(t)) return true;
            if(!adjacent) adjacent=[1,-1,128,-128,16384,-16384].some(n=>this.byCell.has(t+n));
        })) return false;
        return adjacent;
    }
    pick(origin,dir,reach) {
        let hit=null;
        for(const p of this.parts) {
            let near=0,far=reach,axis=0,sign=0;
            for(let i=0;i<3;i++) {
                const a=p[i+1]*cell,b=a+p[i+4]*cell;
                const d=dir[i]||1e-10;
                const l=((d>0?a:b)-origin[i])/d;
                const r=((d>0?b:a)-origin[i])/d;
                if(l>near){near=l;axis=i;sign=d>0?-1:1;}
                far=min(r,far);
            }
            if(near<far&&near<reach) {
                reach=near;
                hit={p,axis,sign,range:near,point:add(origin,dir,near-1e-5)};
            }
        }
        return hit;
    }
}
