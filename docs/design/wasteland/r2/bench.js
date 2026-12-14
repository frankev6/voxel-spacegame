// The renderer works on reserved construction volumes, including the space
// needed for wheels to turn. Cells retain their owning part even after a cut.
(() => {
  const canvas = $('grid'), ctx = canvas.getContext('2d');
  const base = document.createElement('canvas'), pen = base.getContext('2d');
  const axis = [[1,0,0],[0,1,0],[0,0,1]];
  const add = (a,b,k=1) => a.map((v,i) => v + k*b[i]);
  const by = (a,k) => a.map(v => v*k);
  const key = p => p.join(',');
  const build = () => location==='home' ? 'home' : $('system').value;
  const tintFor = (type,tint='coat') => structural(type) ? (type<6?tint:'truss') : 'part';
  const records = new Map();
  let model, location, tool, rotation=0, turn=0, faces=[], project, scale, cursor;
  const palette = {
    coat:['#c47345','#a75131','#f3975d'],
    mark:['#e1b56b','#b09259','#ffe3a2'],
    trim:['#677884','#46565d','#94a3a5'],
    part:['#3b4a54','#29343f','#52626b'],
    truss:['#6a9ebe','#315c78','#a7d5eb']
  };

  function cells(p,d) {
    const points=[];
    for (let x=0; x<d[0]; x++)
      for (let y=0; y<d[1]; y++)
        for (let z=0; z<d[2]; z++) points.push(add(p,[x,y,z]));
    return points;
  }
  function initial() {
    const parts=new Map();
    const dataset=inventory.designs[build()];
    dataset.forEach(([type,x,y,z,w,d,h,q,tint],id)=>{
      parts.set(id,{type,tint:tintFor(type,tint), voxels:cells([x,y,z],[w,d,h])});
    });
    return parts;
  }
  function loadPlan() {
    const id=build();
    $('system').disabled=location==='home';
    $('system').hidden=$('system').disabled;
    document.querySelector('label[for=system]').textContent=location==='home'?'Switchyard':'Build';
    if (!records.has(id)) records.set(id,{parts:initial(),undo:[],uid:1000});
    model=records.get(id);
    cursor=null;
    $('status').textContent='Select a face on the plan.';
    render();
  }
  function save(parts) {
    model.undo.push(model.parts);
    if (model.undo.length>50) model.undo.shift();
    model.parts=parts;
    render();
  }

  function projectScene(points,w,h) {
    const [sx,sy]=[[1,-1],[1,1],[-1,1],[-1,-1]][turn];
    const view = ([x,y,z]) => [sx*x+sy*y,sy*x-sx*y,z];
    const flat = p => {
      const [depth,side,z] = view(p);
      return [-side*.866,depth*.45-z];
    };
    const bounds=[Infinity,Infinity,-Infinity,-Infinity];
    for (const p of points) {
      const [x,y] = flat(p);
      bounds[0]=Math.min(bounds[0],x);
      bounds[1]=Math.min(bounds[1],y);
      bounds[2]=Math.max(bounds[2],x);
      bounds[3]=Math.max(bounds[3],y);
    }
    scale=Math.min(w/(bounds[2]-bounds[0]+4),h/(bounds[3]-bounds[1]+4));
    const mid=[(bounds[2]+bounds[0])/2,(bounds[3]+bounds[1])/2];
    project = p => add([w/2,h/2],add(flat(p),mid,-1),scale);
    return [sx,sy,1];
  }
  function line(c,a,b,color,width) {
    c.beginPath();
    c.moveTo(...project(a));
    c.lineTo(...project(b));
    c.lineWidth=width;
    c.strokeStyle=color;
    c.stroke();
  }
  function quad(c,p,a,b,color,stroke=color,width=.65) {
    const path=new Path2D();
    path.moveTo(...project(p));
    for (const q of [add(p,a),add(add(p,a),b),add(p,b)]) path.lineTo(...project(q));
    path.closePath();
    c.fillStyle=color;
    c.fill(path);
    c.strokeStyle=stroke;
    c.lineWidth=width;
    c.stroke(path);
    return path;
  }
  function render() {
    const dpr=Math.min(2,window.devicePixelRatio || 1);
    const w=canvas.width=base.width=Math.round(canvas.clientWidth*dpr);
    const h=canvas.height=base.height=Math.round(canvas.clientHeight*dpr);
    if (!w || !h) return;
    const vox=new Map(), points=[];
    for (const [id,part] of model.parts) {
      for (const p of part.voxels) {
        vox.set(key(p),id);
        points.push(p);
      }
    }
    model.cells=vox;
    const bounds=location==='car'? [[-6,-11,0],[5,9,10],[5,-11,0],[-6,9,10]] :
      [[-16,-12,0],[15,11,20],[15,-12,0],[-16,11,20]];
    const extent=[];
    for (const p of bounds) extent.push(p,[p[0],p[1],20*(location==='home')||10],[p[0],p[1],0]);
    const signs=projectScene([...points,...extent].map(p=>add(p,[.5,.5,.5])),w,h);
    for(let i=-40; i<=40; i+=2) {
      line(pen,[i,-40,0],[i,40,0],'#9aadb519',1);
      line(pen,[-40,i,0],[40,i,0],'#9aadb519',1);
    }
    const depth = p => p[0]*signs[0]+p[1]*signs[1]+p[2];
    points.sort((a,b)=>depth(a)-depth(b));
    faces=[];
    for (const p of points) {
      const id=vox.get(key(p));
      const part=model.parts.get(id);
      for (let i=0;i<3;i++) {
        const normal=by(axis[i],signs[i]);
        if (vox.has(key(add(p,normal)))) continue;
        const root=signs[i]>0?add(p,normal):p;
        const a=axis[(i+1)%3], b=axis[(i+2)%3];
        const color=palette[part.tint][i];
        const path=quad(pen,root,a,b,color);
        for (const [u,v] of [[a,b],[b,a]]) {
          for (const s of [-1,1]) {
            const other=add(p,u,s);
            if (vox.get(key(other))===id && !vox.has(key(add(other,normal)))) continue;
            const start=s===1?add(root,u):root;
            line(pen,start,add(start,v),'#10191e',Math.max(1.3,scale*.081));
          }
        }
        faces.push({p,id,normal,root,a,b,path});
      }
    }
    $('cellCount').textContent=model.parts.size+' pieces · '+vox.size.toLocaleString('en')+' cells';
    $('totals').textContent=totals([...model.parts.values()].map(p=>[p.type,p.voxels.length]));
    $('undo').disabled=!model.undo.length;
    ctx.drawImage(base,0,0);
  }

  function hit([x,y]) {
    for (let i=faces.length-1; i>=0;i--) {
      if (ctx.isPointInPath(faces[i].path,x,y)) return faces[i];
    }
  }
  function size() {
    const [w,d,h]=inventory.dims[$('part').selectedIndex];
    return rotation%2 ? [d,w,h] : [w,d,h];
  }
  function proposal(face) {
    const d=size();
    const p=face.p.map((n,i) => n+(face.normal[i]===1 ? 1 :
      face.normal[i]===-1 ? -d[i] : -Math.floor((d[i]-1)/2)));
    const voxels=cells(p,d);
    const free=p[2]>=0 && voxels.every(v=>!model.cells.has(key(v)));
    return {d,p,voxels,free};
  }
  function inBlast(v,p) {
    return v.reduce((sum,x,i)=>sum+(x-p[i])**2,0)<= (location==='car'? 7 : 26);
  }
  function hover(point) {
    cursor=point;
    ctx.clearRect(0,0,canvas.width,canvas.height);
    ctx.drawImage(base,0,0);
    if (!point) return;
    const face=hit(point);
    if (!face) return;
    if (tool===0) {
      const {d,p,free}=proposal(face);
      const color=free?'#92ffe7':'#ff6547';
      for (let i=0;i<3;i++) {
        const j=(i+1)%3,k=(i+2)%3;
        for (const side of [0,1]) quad(ctx,add(p,axis[i],d[i]*side),by(axis[j],d[j]),by(axis[k],d[k]),color+'38',color,1.6);
      }
    } else {
      for (const f of faces) {
        if (tool!==2 ? face.id===f.id : inBlast(f.p,face.p)) {
          ctx.fillStyle=tool===1?'#ffdf8eaa':'#ff572480';
          ctx.fill(f.path);
        }
      }
    }
    ctx.strokeStyle='#ffefca';
    ctx.lineWidth=2;
    ctx.stroke(face.path);
  }
  function edit(point) {
    const face=hit(point);
    if (!face) {
      $('status').textContent=model.parts.size?'Aim at a visible face.':'Use Undo or Rebuild to start again.';
      return;
    }
    const copy=new Map(model.parts);
    let message;
    if (tool===0) {
      const {voxels,free}=proposal(face);
      if (!free) {
        $('status').textContent='Blocked. Try another face or turn the piece.';
        return;
      }
      const type=$('part').selectedIndex;
      copy.set(model.uid++,{voxels,type,tint:tintFor(type)});
      message='Added '+inventory.names[type]+'.';
    } else if (tool===3) {
      const original=copy.get(face.id);
      const t=original.type;
      const type=t<6?t+9:t-9;
      if (!structural(t) || inventory.dims[t].join()!==inventory.dims[type].join()) {
        $('status').textContent='No matching footprint. Lift it or choose a slab, brick, key or plate.';
        return;
      }
      copy.set(face.id,{...original,type,tint:tintFor(type)});
      message=inventory.names[t]+' → '+inventory.names[type]+'.';
    } else if (tool===1) {
      const part=copy.get(face.id);
      copy.delete(face.id);
      message='Lifted '+inventory.names[part.type]+' · '+part.voxels.length+' cells.';
    } else {
      let removed=0;
      for (const [id,part] of model.parts) {
        const voxels=part.voxels.filter(v=>!inBlast(v,face.p));
        if (!voxels.length) copy.delete(id);
        else if (voxels.length!==part.voxels.length) copy.set(id,{...part,voxels});
        removed+=part.voxels.length-voxels.length;
      }
      message='Breach · '+removed+' cells gone.';
    }
    save(copy);
    $('status').textContent=message;
  }
  function point(e) {
    const r=canvas.getBoundingClientRect();
    return [(e.clientX-r.left)*canvas.width/r.width,(e.clientY-r.top)*canvas.height/r.height];
  }
  canvas.addEventListener('pointermove',e=>hover(point(e)));
  canvas.addEventListener('pointerleave',()=>hover(null));
  canvas.addEventListener('click',e=>edit(point(e)));
  canvas.addEventListener('keydown',e=>{
    if (!cursor) cursor=[canvas.width/2,canvas.height/2];
    if (e.key==='Enter'||e.key===' ') {
      e.preventDefault();
      edit(cursor);
      hover(cursor);
    } else {
      const v={ArrowLeft:[-1,0],ArrowRight:[1,0],ArrowDown:[0,1],ArrowUp:[0,-1]}[e.key];
      if (!v) return;
      e.preventDefault();
      const xy=add(cursor,v,scale*.48);
      hover(xy.map((c,i)=>Math.min(i ? canvas.height : canvas.width,Math.max(c,0))));
      ctx.beginPath();
      ctx.arc(...cursor,4,0,Math.PI*2);
      ctx.fillStyle='white';
      ctx.fill();
    }
  });
  function describe() {
    $('orient').textContent='Rotate piece ↻  ·  '+size().join(' × ');
    $('hint').textContent=[
      'Select a face to attach the piece. Mint fits. Red means occupied or below ground.',
      'Select a block to lift it whole. Try the three pieces between the front tyres.',
      'Select a cell to punch through the surrounding parts. Undo restores the missing material.',
      'Select a cast piece or truss to exchange it for an equal-size piece from the other kit.'
    ][tool];
  }
  function options() {
    $('part').replaceChildren(...inventory.names.map((n,i)=>new Option((structural(i)?(i<6?'Foundry':'Trestle')+' · ':'')+n+' · '+inventory.dims[i].join(' × '),i)));
    rotation=0;
  }
  $('undo').onclick=()=>{
    if (!model.undo.length) return;
    model.parts=model.undo.pop();
    $('status').textContent='Last edit undone.';
    render();
  };
  $('restore').onclick=()=>{
    save(initial());
    $('status').textContent='Original plan restored.';
  };
  $('turn').onclick=()=>{
    turn=(turn+1)%4;
    render();
  };
  $('system').onchange=()=>{loadPlan();describe();};
  options();
  const setTool=buttonSet('tool',i=>{tool=i;describe();},1);
  $('orient').onclick=()=>{rotation=(rotation+1)%2;setTool(0);};
  $('part').onchange=()=>{rotation=0;setTool(0);};
  buttonSet('target',i=>{location=i?'home':'car';loadPlan();});
  new ResizeObserver(render).observe(canvas);
})();
