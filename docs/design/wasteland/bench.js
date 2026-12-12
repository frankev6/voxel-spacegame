'use strict';
// Orthographic CPU viewer. Only the three front-facing surfaces of a voxel can
// contribute. Their visible neighbours determine whether a cell needs drawing.
(() => {
  const canvas=$('model'), ctx=canvas.getContext('2d'), list=$('partList');
  const width=canvas.width, height=canvas.height;
  const label=name=>/wheel|shingle/.test(name)?name:name.replace(/ -1$/,' · left').replace(/ 1$/,' · right').replace(/^Driver$/,'Driver seat').replace(/^Passenger$/,'Passenger seat');
  let data, raw, ids, count, gone, chip, lookup, faces, history, mode, yaw, pitch, top;
  const key=i=>(raw[i]<<16)+(raw[i+1]<<8)+raw[i+2];
  const announce=t=>$('feedback').textContent=t;
  const nameOf=p=>label(data.names[p]);
  function selectPart(part){
    list.value=part;
    $('fit').textContent=gone.has(part)?'Fit part':'Remove part';
  }
  function refresh(){
    data.names.forEach((_,i)=>list.options[i].textContent=(gone.has(i)?'+  ':'✓  ')+nameOf(i));
    selectPart(+list.value);
    $('undo').disabled=!history.length;
    $('nextPart').disabled=!gone.size;
    $('bare').disabled=gone.size===data.names.length-1 && !gone.has(0);
    draw();
  }
  function load(keyName){
    data=fleet[keyName];
    raw=Uint8Array.from(atob(data.cells),ch=>ch.charCodeAt(0));
    count=raw.length/5;
    ids=Uint32Array.from({length:count},(_,i)=>key(i*5));
    chip=new Uint8Array(count);
    lookup=new Set();
    gone=new Set();
    history=[];
    yaw=.76;
    pitch=.434;
    top=0;
    for(let i=2;i<raw.length;i+=5)top=Math.max(top,raw[i]-127);
    $('height').max=top;
    $('height').value=top;
    $('rigName').textContent=keyName[0].toUpperCase()+keyName.slice(1);
    list.replaceChildren(...data.names.map((n,i)=>new Option(n,i)));
    selectPart(Math.max(0,data.names.indexOf('Roof rack')));
    announce(data.names.length+' removable assemblies');
    refresh();
  }

  // Reuse one sprite per colour at the current viewing angle.
  function swatch(color,dx,dy,dz){
    const tmp=document.createElement('canvas');
    tmp.width=tmp.height=24;
    const c=tmp.getContext('2d');
    c.translate(12,12);
    const rgb=parseInt(color.replace('+',''),16);
    function face(a,b,d,shade){
      const v=[rgb>>16,(rgb>>8)&255,rgb&255];
      c.fillStyle='rgb('+v.map(n=>Math.min(255,Math.round(n*shade+9))).join(',')+')';
      c.strokeStyle=c.fillStyle;
      c.lineWidth=.5;
      c.beginPath();
      for(const [i,j] of [[-1,-1],[1,-1],[1,1],[-1,1]]){
        c.lineTo((i*a[0]+j*b[0]+d[0])*.5,(i*a[1]+j*b[1]+d[1])*.5);
      }
      c.closePath();c.fill();c.stroke();
    }
    face(dy,dz,dx,.67);
    face(dx,dz,dy,.92);
    face(dx,dy,dz,1.17);
    return tmp;
  }

  function draw(){
    const ca=Math.cos(yaw),sa=Math.sin(yaw),cp=Math.cos(pitch),sp=Math.sin(pitch);
    const sx=sa>=0?1:-1,sy=ca>=0?-1:1;
    // Fit the intact model even when looking straight down. Keep the framing
    // stable when the pointer changes the slice or knocks off a large piece.
    let left=Infinity,right=-Infinity,low=Infinity,high=-Infinity;
    for(let k=0;k<raw.length;k+=5){
      const x=raw[k]-127.5,y=raw[k+1]-127.5,z=raw[k+2]-127.5-19;
      const u=x*ca+y*sa,v=sp*(x*sa-y*ca)-cp*z;
      left=Math.min(left,u);right=Math.max(right,u);
      low=Math.min(low,v);high=Math.max(high,v);
    }
    const scale=Math.min(10.5,(width-62)/(right-left),(height-42)/(high-low));
    const cx=(width-scale*(right+left))/2,cy=(height-scale*(low+high))/2;
    const sprites=data.colors.map(col=>swatch(col,[ca*scale*sx,sa*sp*scale*sx],
      [sa*scale*sy,-ca*sp*scale*sy],[0,-cp*scale]));
    const limit=+$('height').value;
    $('layer').value=limit===top?'Full':(limit/16).toFixed(2)+' m';
    faces=[];
    lookup.clear();
    for(let i=0;i<count;i++){
      const k=5*i;
      if(raw[k+2]-128<limit&&!gone.has(raw[k+3])&&!chip[i])lookup.add(ids[i]);
    }
    for(let i=0;i<count;i++){
      const k=i*5,id=ids[i];
      if(!lookup.has(id))continue;
      if(lookup.has(id+sx*65536)&&lookup.has(id+sy*256)&&lookup.has(id+1))continue;
      const x=raw[k]-127.5, y=raw[k+1]-127.5, z=raw[k+2]-127.5-19;
      const near=x*sa-y*ca;
      faces.push({i,x:cx+scale*(x*ca+y*sa),y:cy+scale*(sp*near-cp*z),depth:near*cp+sp*z});
    }
    faces.sort((a,b)=>a.depth-b.depth);
    ctx.clearRect(0,0,width,height);
    for(const f of faces)ctx.drawImage(sprites[raw[f.i*5+4]],Math.round(f.x)-12,Math.round(f.y)-12);
    $('count').textContent=lookup.size.toLocaleString('en-US')+' voxels';
  }
  function toggle(p){
    const adding=gone.has(p);
    if(adding)gone.delete(p);else gone.add(p);
    history.push({p,adding});
    selectPart(p);
    announce((adding?'Fitted ':'Removed ')+nameOf(p));
    refresh();
  }
  function change(i){
    const k=i*5,part=raw[k+3];
    if(mode==='remove'){toggle(part);return;}
    const points=[],cut=mode==='chip';
    for(let j=0;j<count;j++){
      const a=j*5;
      if(gone.has(raw[a+3]) || chip[j]===+cut || raw[a+2]-128>=+$('height').value)continue;
      const d=(raw[a]-raw[k])**2+(raw[a+1]-raw[k+1])**2+(raw[a+2]-raw[k+2])**2;
      if(d<=(cut?25:121)){chip[j]=+cut;points.push(j);}
    }
    if(points.length)history.push({points,cut});
    announce((cut?'Cut ':'Restored ')+points.length+' cells near '+nameOf(part));
    refresh();
  }
  function hit(e){
    const r=canvas.getBoundingClientRect(),x=(e.clientX-r.left)*width/r.width,y=(e.clientY-r.top)*height/r.height;
    for(let j=faces.length-1;j>=0;j--){
      const f=faces[j];
      if((x-f.x)**2+(y-f.y)**2<48)return f.i;
    }
    return -1;
  }
  let down,queued=false;
  canvas.onpointerdown=e=>{
    down={x:e.clientX,y:e.clientY,yaw,pitch,drag:false};
    canvas.setPointerCapture(e.pointerId);
  };
  canvas.onpointermove=e=>{
    if(!down){
      const i=hit(e);
      $('part').textContent=i<0?'Drag to orbit':nameOf(raw[i*5+3]);
      return;
    }
    const dx=e.clientX-down.x,dy=e.clientY-down.y;
    if(Math.abs(dx)+Math.abs(dy)>5)down.drag=true;
    if(!down.drag)return;
    yaw=down.yaw-dx*.012;
    pitch=Math.max(.08,Math.min(1.1,down.pitch+dy*.009));
    if(!queued){
      queued=true;
      requestAnimationFrame(()=>{draw();queued=false;});
    }
  };
  canvas.onpointerup=e=>{
    if(down&&!down.drag){
      const i=hit(e);
      if(i>=0)change(i);
    }
    down=null;
  };
  canvas.onpointercancel=()=>down=null;
  canvas.onpointerleave=()=>$('part').textContent='Drag to orbit';
  list.onchange=()=>selectPart(+list.value);
  $('height').oninput=draw;
  $('fit').onclick=()=>toggle(+list.value);
  $('rotate').onclick=()=>{yaw+=Math.PI/2;draw();};
  $('bare').onclick=()=>{
    history.push({prior:gone});
    gone=new Set(data.names.map((_,i)=>i).slice(1));
    selectPart(1);
    announce('Chassis only. Pick a part or use Fit next.');
    refresh();
  };
  $('nextPart').onclick=()=>{
    const next=data.names.findIndex((_,i)=>gone.has(i));
    if(next>=0)toggle(next);
  };
  $('undo').onclick=()=>{
    const action=history.pop();
    if(!action)return;
    if(action.prior)gone=action.prior;
    else if(action.points)action.points.forEach(i=>chip[i]=+!action.cut);
    else if(action.adding)gone.add(action.p);
    else gone.delete(action.p);
    refresh();announce('Undid the last change.');
  };
  const select=pills('variants',load);
  $('reset').onclick=()=>select($('rigName').textContent.toLowerCase());
  pills('tool',key=>{
    mode=key;
    $('hint').textContent={
      remove:'Tap a part to take it off. Choose a removed part below to fit it back.',
      chip:'Tap the body to carve out a handful of cells. Drag to see inside.',
      patch:'Tap the edge of a hole to restore nearby cells. Refit whole parts from the rack.'
    }[key];
  });
  document.querySelectorAll('[data-rig]').forEach(button=>button.onclick=()=>{
    select(button.dataset.rig);
    location.hash='workshop';
    $('workshop').scrollIntoView();
  });
})();
