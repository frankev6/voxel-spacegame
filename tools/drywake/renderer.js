const oxide=[.666,.247,.129], umber=[.31,.296,.262], gold=[.904,.726,.412];
const chalk=[1,.91,.685], lamp=[.65,.95,1], dark=[.109,.138,.146], steelBlue=[.302,.346,.363];
const swatches={coat:oxide,trim:umber,mark:gold};
const stone=[[.66,.309,.184],[.79,.412,.232],[.654,.364,.217],[.535,.245,.148],[.745,.454,.274],[.885,.594,.339]];
const identity=axes();
const scaled=(basis,x=1,y=x,z=x)=>basis.map((v,i)=>v.map(a=>a*[x,y,z][i]));
const orient=(base,local)=>local.map(v=>localToWorld([0,0,0],base,...v));
const forwardArt=base=>[base[0],base[1].map(x=>-x),base[2]];
const paintPart=(p)=>p.hp<strength(p[0])*.75?umber:swatches[p[8]]||oxide;

class Landscape {
    constructor(g,raw,canvas) {
        this.g=g;
        this.canvas=canvas;
        this.meshes=new Map();
        this.batches=new Map();
        this.rocks=[];
        this.ground=[];
        this.motes=[];
        this.tracks=[];
        this.random=randomStream(72);
        this.light=norm([-.74,.44,.655]);
        this.depth=this.program(solidVS,depthFS);
        this.solid=this.program(solidVS,solidFS);
        this.sky=this.program(skyVS,skyFS);
        this.smoke=this.program(moteVS,moteFS);
        this.sizes=this.shadowMap(2048);
        this.texture();
        this.instances=g.createBuffer();
        for(const [key,[pos,n,indices]] of Object.entries(art.meshes)) {
            this.mesh(key,new Uint8Array(raw,pos,n*16),new Uint32Array(raw,pos+n*16,indices),true);
        }
        this.moteVAO=g.createVertexArray();
        this.moteBuffer=g.createBuffer();
        g.bindVertexArray(this.moteVAO);
        g.bindBuffer(g.ARRAY_BUFFER,this.moteBuffer);
        for(let i=0;i<2;i++) {
            g.enableVertexAttribArray(i);
            g.vertexAttribPointer(i,4,g.FLOAT,false,32,i*16);
        }
        g.bindVertexArray(null);
        this.land();
        this.stacks();
        this.fittings();
    }
    program(vertex,fragment) {
        const g=this.g,p=g.createProgram();
        for(const [kind,src] of [[g.VERTEX_SHADER,vertex],[g.FRAGMENT_SHADER,fragment]]) {
            const shader=g.createShader(kind);
            g.shaderSource(shader,src);g.compileShader(shader);
            if(!g.getShaderParameter(shader,g.COMPILE_STATUS))throw Error(g.getShaderInfoLog(shader));
            g.attachShader(p,shader);g.deleteShader(shader);
        }
        g.linkProgram(p);
        if(!g.getProgramParameter(p,g.LINK_STATUS))throw Error(g.getProgramInfoLog(p));
        const u={p};
        for(const name of ['casting','eye','right','up','ahead','lens','units','lightVP','sun','time','grain','shadow','car'])
            u[name]=g.getUniformLocation(p,name);
        return u;
    }
    texture(){
        const g=this.g;
        g.activeTexture(g.TEXTURE0);
        g.bindTexture(g.TEXTURE_2D,g.createTexture());
        const pixels=Uint8Array.from({length:256*256},()=>floor(this.random()*256));
        g.texImage2D(g.TEXTURE_2D,0,g.R8,256,256,0,g.RED,g.UNSIGNED_BYTE,pixels);
        g.generateMipmap(g.TEXTURE_2D);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MIN_FILTER,g.LINEAR_MIPMAP_LINEAR);
    }
    shadowMap(n) {
        const g=this.g;
        this.sunTarget=g.createFramebuffer();
        g.bindFramebuffer(g.FRAMEBUFFER,this.sunTarget);
        g.activeTexture(g.TEXTURE1);
        g.bindTexture(g.TEXTURE_2D,g.createTexture());
        g.texImage2D(g.TEXTURE_2D,0,g.DEPTH_COMPONENT24,n,n,0,g.DEPTH_COMPONENT,g.UNSIGNED_INT,null);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_COMPARE_MODE,g.COMPARE_REF_TO_TEXTURE);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MIN_FILTER,g.LINEAR);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_MAG_FILTER,g.LINEAR);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_WRAP_S,g.CLAMP_TO_EDGE);
        g.texParameteri(g.TEXTURE_2D,g.TEXTURE_WRAP_T,g.CLAMP_TO_EDGE);
        g.framebufferTexture2D(g.FRAMEBUFFER,g.DEPTH_ATTACHMENT,g.TEXTURE_2D,g.getParameter(g.TEXTURE_BINDING_2D),0);
        g.drawBuffers([g.NONE]);g.readBuffer(g.NONE);
        if(g.checkFramebufferStatus(g.FRAMEBUFFER)!==g.FRAMEBUFFER_COMPLETE)throw Error('Shadow map unavailable');
        g.bindFramebuffer(g.FRAMEBUFFER,null);
        return n;
    }
    mesh(name,verts,indices,packed=false) {
        const g=this.g,vao=g.createVertexArray();
        g.bindVertexArray(vao);
        const vertexBuffer=g.createBuffer();
        for(const [target,buffer] of [[g.ARRAY_BUFFER,verts],[g.ELEMENT_ARRAY_BUFFER,indices]]){
            g.bindBuffer(target,target===g.ARRAY_BUFFER?vertexBuffer:g.createBuffer());g.bufferData(target,buffer,g.STATIC_DRAW);
        }
        const attr=(i,n,type,unit,stride,start)=>{
            g.enableVertexAttribArray(i);g.vertexAttribPointer(i,n,type,unit,stride,start);
        };
        if(packed){
            attr(0,3,g.SHORT,false,16,0);
            attr(1,3,g.BYTE,true,16,6);
            attr(2,3,g.UNSIGNED_BYTE,true,16,9);
            attr(3,1,g.UNSIGNED_BYTE,false,16,12);
        }else{
            attr(0,3,g.FLOAT,false,24,0);
            attr(1,3,g.FLOAT,false,24,12);
        }
        g.bindBuffer(g.ARRAY_BUFFER,this.instances);
        for(let i=0;i<5;i++){attr(4+i,4,g.FLOAT,false,80,i*16);g.vertexAttribDivisor(4+i,1);}
        this.meshes.set(name,{vao,vertexBuffer,packed,count:indices.length,indices:indices instanceof Uint16Array?g.UNSIGNED_SHORT:g.UNSIGNED_INT});
        this.batches.set(name,[]);
        g.bindVertexArray(null);
    }
    land() {
        const side=64, n=side+1;
        const ind=new Uint16Array(side*side*6);
        for(let j=0;j<side;j++)for(let i=0;i<side;i++){
            const o=j*n+i;
            ind.set([o,o+1,o+n,o+n,o+1,o+n+1],(j*side+i)*6);
        }
        for(let v=0;v<count-1;v+=side)for(let u=0;u<count-1;u+=side){
            const verts=this.tile(u,v);
            const key='hill'+this.ground.length;
            this.ground.push({key,u,v,x:(u+side/2)*step-extent,y:(v+side/2)*step-extent});
            this.mesh(key,verts,ind);
        }
        const verts=[],index=[];
        for(let i=0;i<3;i++)for(const side of [-1,1]){
            const normal=[0,0,0];normal[i]=side;
            const base=verts.length/6;
            for(const [x,y] of [[-1,-1],[1,-1],[1,1],[-1,1]]) {
                const p=normal.map(t=>t*.5);
                p[(i+1)%3]=x*.5;p[(i+2)%3]=y*.5;
                verts.push(...p,...normal);
            }
            index.push(base,base+1,base+2,base+2,base+3,base);
        }
        this.mesh('box',new Float32Array(verts),new Uint16Array(index));
    }
    tile(u,v) {
        const n=65;
        const verts=new Float32Array(n*n*6);
        let k=0;
        for(let j=0;j<n;j++)for(let i=0;i<n;i++){
            const x=(u+i)*step-extent, y=(v+j)*step-extent;
            const dx=ground(x-step,y)-ground(x+step,y),dy=ground(x,y-step)-ground(x,y+step);
            verts[k++]=x;verts[k++]=y;verts[k++]=ground(x,y);
            verts[k++]=dx;verts[k++]=dy;verts[k++]=step*2;
        }
        return verts;
    }
    refreshSand() {
        const g=this.g;
        for(const hill of this.ground){
            if(!scuffs.some(({x,y})=>x>=hill.u-3&&x<=hill.u+67&&y>=hill.v-3&&y<=hill.v+67))continue;
            const mesh=this.meshes.get(hill.key);
            g.bindBuffer(g.ARRAY_BUFFER,mesh.vertexBuffer);
            g.bufferSubData(g.ARRAY_BUFFER,0,this.tile(hill.u,hill.v));
        }
        scuffs.length=0;
    }
    stacks() {
        const rand=this.random;
        for(const b of formations) {
            const blocks=[];
            const n=max(5,round(b.h/3.9));
            for(let i=0;i<n;i++) {
                const t=i/n, z=b.z+(i+.5)*b.h/n;
                const shift=1.98+sin(t*13+b.phase)*.075-.36*t;
                const width=b.rx*shift,depth=b.ry*shift;
                const x=b.x+.055*b.rx*sin(i*.63+b.phase);
                const y=b.y+.068*b.ry*sin(i*.31);
                const mat=stone[i%6===0?5:floor(rand()*5)];
                const size=b.h/n+.13;
                blocks.push([[x,y,z],[width,depth*.78,size],mat],[[x,y,z],[width*.79,depth,size],mat]);
                for(let j=0;j<4;j++) {
                    const a=rand()*PI*2;
                    const l=b.rx*(.15+rand()*.39);
                    blocks.push([[x+cos(a)*width*.42,y+sin(a)*depth*.42,z-size*.15],
                        [l,b.ry*.3,size*(.17+.66*rand())],rand()<.5?mat:stone[1]]);
                }
            }
            this.rocks.push({b,blocks});
        }
        for(let i=0;i<6100;i++) {
            const x=(rand()-.5)*(i<2000?32:940),y=(rand()-.5)*(i<2000?570:900);
            if(abs(x)<2.4||distance(home,{x,y})<6)continue;
            const size=.04+.44*rand()**4;
            this.gravel.push([[x,y,ground(x,y)], [size*1.3,size,size*.95],stone[floor(rand()*6)]]);
        }
    }
    gravel=[];
    hardware=[];
    fittings() {
        const box=(p,d,c=dark,m=0)=>this.hardware.push([p,d,c,m]);
        for(const s of [-1,1]){
            for(const y of [-174,-150,-91,-77,-64,-50,-39,88,108,123,226,251]) {
                const x=s*(y>=-91&&y<=-39?6.7:9),z=ground(x,y);
                box([x,y,z+.48],[.24,.24,1.8]);
                box([x,y,z+1.3],[.26,.26,.27],oxide);
                box([x,y,z+1.52],[.217,.217,.115],chalk,1);
            }
            for(let y=130;y<=218;y+=11) {
                const x=12*s;
                box([x,y,9],[1.1,1.5,29]);
                box([x,y,5.3],[1.25,1.68,1.12],gold);
                box([x,y,6.16],[1.15,1.54,.29],lamp,1);
                box([x,y,16],[1.45,1.86,1.36],steelBlue);
                box([x*.58,y,17.29],[4.5,1.61,.25],lamp,1);
            }
            const x=home.x+s*2.27,y=home.y+2.07;
            box([x,y,1.46],[.17,.17,2.89],dark);
            for(let i=0;i<7;i++)box([x,y,.46+i*.23],[.18,.18,.096],gold);
            box([x,y+.04,2.68],[.52,.18,.074],chalk,1);
        }
        for(let y=130;y<=218;y+=11) box([0,y,17.95],[25.2,1.7,1.27],steelBlue);
        box([0,home.y+2,2.88],[3.5,.25,.29],dark);
        box([0,home.y+2.14,2.87],[3,.13,.083],chalk,1);
    }
    item(name,p,basis,c=oxide,kind=-1) {
        const list=this.batches.get(String(name));
        list.push(...basis[0],0,...basis[1],0,...basis[2],0,...p,1,...c,kind);
    }
    box(p,size,color,kind=6) { this.item('box',p,scaled(identity,...size),color,kind); }
    collectWorld(camera,game){
        const [x,y]=camera.eye;
        const visible=(xx,yy,b,r)=> {
            const dx=xx-x,dy=yy-y;
            if(abs(dx)>r+b||abs(dy)>r+b) return false;
            const depth=dx*camera.ahead[0]+dy*camera.ahead[1];
            const lateral=abs(dx*camera.right[0]+dy*camera.right[1]);
            return depth>-b-80&&lateral<(max(depth,0)*1.5+2*b+105);
        };
        for(const hill of this.ground) if(visible(hill.x,hill.y,96,655))
            this.item(hill.key,[0,0,0],identity,chalk,5);
        for(const {b,blocks} of this.rocks) {
            if(!visible(b.x,b.y,b.rx+b.ry,660)) continue;
            const d=hypot(x-b.x,y-b.y);
            if(b.cut||d<124+max(b.rx,b.ry)) {
                const batch=this.batches.get('box');
                for(const r of rockRuns(b)) {
                    const w=(r[3]-r[0])*.5,h=(r[4]-r[1])*.5,t=(r[5]-r[2])*.5;
                    if(w===0||h===0||t===0)continue;
                    const mat=stone[r[6]];
                    batch.push(w,0,0,0,0,h,0,0,0,0,t,0,
                        (r[0]+r[3])*.25,(r[1]+r[4])*.25,(r[2]+r[5])*.25,1,
                        mat[0],mat[1],mat[2],r[7]?7:6);
                }
                continue;
            }
            const far=d>195;
            for(let i=0;i<blocks.length;i++) {
                if(far && i%6>1) continue;
                this.box(...blocks[i]);
            }
        }
        for(const stone of this.gravel) if(visible(...stone[0].slice(0,2),1,80)) this.box(...stone);
        for(const fixture of this.hardware) if(visible(...fixture[0].slice(0,2),5,297))this.box(...fixture);
        if(visible(home.x,home.y,5,315))this.assembly(home,game.garage,true);
        const truck=game.truck;
        if(visible(truck.x,truck.y,14,390)) {
            const local=frame(truck);
            this.item('deck',pos(truck),forwardArt(local));
            for(const side of [-1,1])for(const slot of [8.324,3.719,-3.713,-8.324]){
                const axle=orient(local,axes(0,-game.time*6.51));
                this.item('tyre',worldPoint(truck,side*3.089,slot,2.014),scaled(forwardArt(axle),side*2.687,2.687,2.687));
            }
            for(let i=game.pads+(game.carry?1:0);i<3;i++)
                this.item('pad',worldPoint(truck,0,-[2.483,5.677,8.868][i],7.32),forwardArt(local));
        }
    }
    assembly(base,assembly,garage=false) {
        const basis=frame(base);
        for(const part of assembly.parts){
            const [i,,,,,,,q]=part;
            const [x,y,z]=centre(part);
            const swatch=paintPart(part);
            if(i===6){
                const wheel=(x>0?2:0)+(y>0?0:1);
                const rot=orient(basis,axes(y>0?base.steer*.4:0,-base.spin));
                const spring=base.wheels[wheel];
                this.item('6',worldPoint(base,x,y,z+spring),scaled(forwardArt(rot),Math.sign(x),1,1));
                // The fender moves with its axle. Drop control arms retain suspension travel.
                continue;
            }
            let lift=0;
            if(!garage&&abs(x)>1&&part[3]===6) lift=base.wheels[(x>0?2:0)+(y>0?0:1)]*.88;
            const rot=q?orient(basis,axes(q*PI*.5)):basis;
            this.item((garage?'far':'')+i,worldPoint(base,x,y,z+lift),forwardArt(rot),swatch);
        }
    }
    subjects(game,camera,selection) {
        const c=game.car,p=game.pilot;
        if(!camera.cockpit) {
            this.assembly(c,game.rig);
            this.item('cage',pos(c),forwardArt(frame(c)));
            if(!p) this.item('driver',worldPoint(c,.374,.234,.375),forwardArt(frame(c)));
            if(game.pads)this.item('pad',worldPoint(c,0,-1.47,1.45),scaled(forwardArt(frame(c)),.74));
            for(const s of [-1,1]) {
                const tail=worldPoint(c,.836*s,-2.46,1.37);
                this.item('box',tail,scaled(frame(c),.326,.076,.074),[1,.136,.035],1);
            }
        }
        if(p&&!camera.first){
            const gait=sin(p.walk);
            const v=frame({yaw:p.yaw,roll:.037*gait,pitch:p.flying?-.26:0});
            this.item(p.flying?'flight':'diver',[p.x,p.y,p.z+abs(gait)*.045],forwardArt(v));
        }
        for(const b of game.burst)
            this.item(b.part[0],pos(b),axes(b.age*3.1,b.age*4.8,b.age*2.1),oxide);
        if(selection?.add) {
            const p=selection.add;
            this.item(p[0],worldPoint(selection.base,...centre(p)),
                forwardArt(orient(frame(selection.base),axes(p[7]*PI/2))),
                selection.valid?[.12,.9,.765]:[.97,.12,.045]);
        }
    }
    particles(game) {
        const c=game.car,r=this.random;
        const dust=abs(c.speed)>4&&c.contact>0;
        for(const side of [-1,1]) {
            if(dust){
                const [x,y,z]=worldPoint(c,side*1.25,-1.8,.23);
                const n=1+floor(min(6,abs(c.speed)*.047+c.slip*.18));
                for(let i=0;i<n;i++) this.motes.push({x:x+r()*.72-.36,y,z,vx:side*(r()*3+.3)+.12*c.vx,
                    vy:c.vy*.06+r()*3-1.5,vz:r()*1.81+.34,age:0,size:r()*1.1+.94,life:r()*.58+.57});
                if(!this.tracks.length||game.time%(.034)<dt) this.tracks.push({x,y,yaw:c.yaw});
            }
            if(c.burning){
                const [x,y,z]=worldPoint(c,side*.75,-2.61,1);
                this.motes.push({x,y,z,vx:c.vx-12*sin(c.yaw),vy:c.vy-12*cos(c.yaw),vz:c.vz,
                    age:0,size:.68,life:.174,jet:true});
            }
        }
        if(this.tracks.length>360) this.tracks.splice(0,this.tracks.length-360);
        for(let i=this.motes.length-1;i>=0;i--) {
            const b=this.motes[i];b.age+=dt;
            b.x+=b.vx*dt;b.y+=b.vy*dt;b.z+=b.vz*dt;
            if(b.age>b.life) this.motes.splice(i,1);
        }
    }
    drawMotes(){
        if(!this.motes.length)return;
        const data=new Float32Array(this.motes.length*8);
        this.motes.forEach((m,i)=>{
            const t=m.age/m.life;
            data.set([m.x,m.y,m.z,m.size*this.canvas.height*(m.jet?1-t:.42+t),
                ...(m.jet?[.59,.946,1,.93*(1-t)]:[.838,.597,.371,(1-t)*.19])],i*8);
        });
        const g=this.g;
        this.use(this.smoke);
        g.bindVertexArray(this.moteVAO);
        g.bindBuffer(g.ARRAY_BUFFER,this.moteBuffer);
        g.bufferData(g.ARRAY_BUFFER,data,g.DYNAMIC_DRAW);
        g.enable(g.BLEND);g.blendFunc(g.SRC_ALPHA,g.ONE_MINUS_SRC_ALPHA);g.depthMask(false);
        g.drawArrays(g.POINTS,0,this.motes.length);
        g.depthMask(true);g.disable(g.BLEND);
    }
    use(u){
        const g=this.g,c=this.camera;
        g.useProgram(u.p);
        g.uniform3fv(u.eye,c.eye);g.uniform3fv(u.right,c.right);g.uniform3fv(u.up,c.up);
        g.uniform3fv(u.ahead,c.ahead);g.uniform2fv(u.lens,c.lens);
        g.uniform3fv(u.sun,this.light);g.uniform3fv(u.car,this.carPosition);g.uniform1f(u.time,this.time);
        g.uniformMatrix4fv(u.lightVP,false,this.lightSpace);
        g.uniform1i(u.grain,0);g.uniform1i(u.shadow,1);
        g.uniform1i(u.casting,u===this.depth?1:0);
    }
    draw(u){
        this.use(u);
        const g=this.g;
        g.bindBuffer(g.ARRAY_BUFFER,this.instances);
        for(const [key,list] of this.batches) {
            if(!list.length)continue;
            const mesh=this.meshes.get(key);
            g.bindVertexArray(mesh.vao);
            g.uniform1f(u.units,mesh.packed?.001:1);
            g.bufferData(g.ARRAY_BUFFER,new Float32Array(list),g.DYNAMIC_DRAW);
            g.drawElementsInstanced(g.TRIANGLES,mesh.count,mesh.indices,0,list.length/20);
        }
    }
    render(game,camera,selection){
        const g=this.g, sun=this.light;
        this.camera=camera;this.carPosition=pos(game.car);this.time=game.time;
        const x=norm(cross([0,0,1],sun)),y=cross(sun,x);
        const vectors=scaled([x,y,sun],1/68,1/68,-1/190);
        const mid=add(camera.eye,camera.ahead,19);
        this.lightSpace=Array.from({length:16},(_,i)=>{
            const row=i%4,col=floor(i/4);
            if(row===3)return col===3?1:0;
            const v=vectors[row];
            return col===3?-round(dot(v,mid)*1024)/1024:v[col];
        });
        for(const batch of this.batches.values()) batch.length=0;
        if(scuffs.length)this.refreshSand();
        this.collectWorld(camera,game);
        for(const chip of game.rubble) {
            this.item('box',chip.p,scaled(axes(chip.age*6,chip.age*11),.19,.206,.127),stone[1],6);
        }
        if(game.cut?.count&&game.cooldown>.125) {
            const start=game.pilot?add(add(camera.eye,camera.right,.36),camera.up,-.25):
                worldPoint(game.car,.82,2.19,1.41);
            const direction=norm(sub(game.cut.p,start));
            const right=norm(cross(direction,[0,0,1])),up=cross(right,direction);
            const length=hypot(...sub(game.cut.p,start));
            this.item('box',add(start,direction,length*.5),
                scaled([right,direction,up],.036,length,.036),chalk,1);
        }
        this.subjects(game,camera,selection);
        for(const track of this.tracks) {
            const {x,y,yaw}=track;
            const dx=ground(x+.7,y)-ground(x-.7,y),dy=ground(x,y+.7)-ground(x,y-.7);
            const basis=axes(yaw,atan2(dy*cos(yaw)+dx*sin(yaw),1.4),atan2(dy*sin(yaw)-dx*cos(yaw),1.4));
            this.item('box',[x,y,ground(x,y)+.025],scaled(basis,.41,.28,.025),[.55,.323,.191],6);
        }
        g.enable(g.DEPTH_TEST);
        g.bindFramebuffer(g.FRAMEBUFFER,this.sunTarget);
        g.viewport(0,0,this.sizes,this.sizes);
        g.clear(g.DEPTH_BUFFER_BIT);
        this.draw(this.depth);
        g.bindFramebuffer(g.FRAMEBUFFER,null);
        g.viewport(0,0,this.canvas.width,this.canvas.height);
        g.clear(g.DEPTH_BUFFER_BIT);
        g.disable(g.DEPTH_TEST);
        this.use(this.sky);
        g.bindVertexArray(null);
        g.drawArrays(g.TRIANGLES,0,3);
        g.enable(g.DEPTH_TEST);
        this.draw(this.solid);
        this.drawMotes();
        g.bindVertexArray(null);
    }
}
