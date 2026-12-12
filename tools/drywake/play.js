const $=id=>document.getElementById(id);
const canvas=$('land');
const keys=new Set();
const motor=new Motor();
const pressed=(...codes)=>codes.some(c=>keys.has(c));
let game,scene,paused=false,muted=false,clean=false;
let first=false,look=0,tilt=-.13,orbit=0,returnDelay=0,drag=false;
let speedFov=0,cameraYaw=0,cameraPitch=0,current=null;
let sawJump=false, aim=null;
const keyMap = {
    driving:'<kbd>WASD</kbd> Drive &nbsp; <kbd>Shift</kbd> Boost<br><kbd>Space</kbd> Slide &nbsp; <kbd>F</kbd> Exit<br><kbd>X</kbd> Cut rock &nbsp; <kbd>H</kbd> Help',
    walking:'<kbd>Space</kbd> Jets &nbsp; <kbd>F</kbd> Interact &nbsp; <kbd>B</kbd> Build<br><kbd>C</kbd> View &nbsp; <kbd>R</kbd> Return<br><kbd>X</kbd> Cut rock &nbsp; <kbd>H</kbd> Help',
    editing:'<kbd>1–6</kbd> Shape &nbsp; <kbd>Tab</kbd> Kit &nbsp; <kbd>Q</kbd> Rotate<br><kbd>Click</kbd> Fit &nbsp; <kbd>X</kbd> Take &nbsp; <kbd>Z</kbd> Swap &nbsp; <kbd>B</kbd> Done'
};
function pause(on){
    paused=on;
    $('help').hidden=!on;
    keys.clear();
    if(on)document.exitPointerLock?.();
    motor.update(game,muted||paused);
}
function keydown(e) {
    if(e.ctrlKey||e.metaKey||e.altKey||!game)return;
    const k=e.code;
    if(['Space','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Tab'].includes(k))e.preventDefault();
    if(e.repeat)return;
    motor.start();
    if(k==='KeyH'||(k==='Escape'&&paused)){pause(!paused);return;}
    if(paused)return;
    keys.add(k);
    if(k==='KeyF'){
        game.act();
        look=game.car.yaw;cameraYaw=look;orbit=0;tilt=-.13;
    } else if(k==='KeyR'||k==='KeyG'){
        if(game.carry&&k==='KeyG') {game.say('Drive the lift pad back to the garage');return;}
        game.recover(k==='KeyG');cameraYaw=game.car.yaw;orbit=0;tilt=-.13;
    } else if(k==='KeyC'){first=!first;orbit=0;tilt=-.13;}
    else if(k==='KeyM'){muted=!muted;game.say(muted?'Sound off':'Sound on');}
    else if(k==='KeyV'){clean=!clean;$('hud').hidden=clean;}
    else if(k==='KeyB'){
        if(!game.pilot)game.say('Press F to leave the seat before a refit');
        else {game.build=!game.build;tilt=-.3;}
    } else if(game.build){
        if(k==='Tab')game.choice+=game.choice<6?9:-9;
        if(k==='KeyQ')game.rot=(game.rot+1)%4;
        if(k==='KeyX')edit('take');
        if(k==='KeyZ')edit('swap');
        if(/^Digit[1-6]$/.test(k))game.choice=Number(e.key)-1+(game.choice>=9?9:0);
    }
}
function input() {
    const steer=+pressed('KeyD','ArrowRight')-+pressed('KeyA','ArrowLeft');
    const gas=+pressed('KeyW','ArrowUp')-+pressed('KeyS','ArrowDown');
    if(game.pilot){
        look+=dt*(+pressed('KeyE')-+pressed('KeyQ')*Number(!game.build))*2;
    }
    return {gas,steer,cutter:!game.build&&pressed('KeyX')?aim:null,boost:pressed('ShiftLeft','ShiftRight'),brake:pressed('Space'),jump:pressed('Space'),yaw:look};
}
function pick(view) {
    if(!game.build)return null;
    let best=null;
    for(const [base,assembly] of [[game.car,game.rig],[home,game.garage]]){
        const v=forwardArt(frame(base));
        const hit=assembly.pick(v.map(a=>dot(sub(view.eye,pos(base)),a)),v.map(a=>dot(view.ahead,a)),best?.range||7);
        if(!hit)continue;
        const c=game.choice,rot=game.rot;
        const dims=[...art.sizes[c]];
        if(rot%2)[dims[0],dims[1]]=[dims[1],dims[0]];
        const coord=hit.point.map((x,i)=>floor(x/cell)-(i===hit.axis?(hit.sign<0?dims[i]-1:0):floor((dims[i]-1)/2)));
        const add=[c,...coord,...dims,rot, 'coat'];
        const inside=assembly.fits(add);
        const pilot=game.pilot;
        const centreWorld=worldPoint(base,...centre(add));
        const clear=abs(centreWorld[0]-pilot.x)>dims[0]*.125+.24||
            abs(centreWorld[1]-pilot.y)>dims[1]*.125+.24||centreWorld[2]-dims[2]*.125>pilot.z+1.87;
        const valid=inside&&clear&&game.inventory[c]>0;
        best={...hit,assembly,base,add,valid};
    }
    return best;
}
function edit(action){
    if(!current||!game.build)return;
    const {assembly,p,add,valid}=current;
    const i=p[0];
    if(action==='fit'){
        if(!valid){game.say('Choose a clear, adjacent space');return;}
        game.inventory[add[0]]--;assembly.mount(add);
    } else {
        if(!structural(i)){game.say('Seat, wheel and jet mount locked');return;}
        if(action==='take'){
            assembly.remove(p);
            game.inventory[i]++;
        } else {
            const next=i<6?i+9:i-9;
            if(!game.inventory[next]||!assembly.replace(p,next)) {game.say('No matching spare for this footprint');return;}
            game.inventory[next]--;game.inventory[i]++;
        }
    }
    current=null;
    game.say(round(game.rig.mass)+' kg  /  Keel');
}
function view(elapsed) {
    const c=game.car,p=game.pilot;
    const cockpit=!p&&first;
    const eyes=p&&(first||game.build);
    const lerp=1-exp(-8.9*elapsed);
    if(returnDelay>0)returnDelay-=elapsed;
    if(!p&&returnDelay<=0&&!drag){
        orbit*=1-lerp*.6;
        tilt=mix(tilt,-.13,lerp*.45);
    }
    const yawGoal=p?look:c.yaw+orbit;
    cameraYaw=eyes||cockpit||p?yawGoal:turn(cameraYaw+turn(yawGoal-cameraYaw)*lerp);
    const v=abs(c.speed);
    speedFov=mix(speedFov,p?0:min(1,v/53)+(c.burning?.41:0),lerp*.47);
    cameraPitch=mix(cameraPitch,c.pitch,lerp*.61);
    let pitch=tilt,eye,base;
    if(p){
        base=[p.x,p.y,p.z+1.62];
        eye=eyes?base:add(base,axes(cameraYaw,pitch)[1],-3.61);
        if(!eyes)eye=add(eye,axes(cameraYaw)[0],.68);
    } else if(cockpit){
        eye=worldPoint(c,.368,.085,1.88);
        pitch=tilt+.083+cameraPitch*.79;
    } else {
        const chase=8.6+speedFov*1.6;
        base=[c.x,c.y,c.z+1.44];
        const orbitPitch=tilt-.153+cameraPitch*.68+clamp(c.vz*.004,-.08,.084);
        eye=add(base,axes(cameraYaw,orbitPitch)[1],-chase);
        pitch=orbitPitch+.142;
        if(game.impact>.005)eye[2]+=cos(game.time*64)*.15*game.impact;
    }
    if(!eyes&&!cockpit){
        let blocked=0;
        for(let i=1;i<=10;i++){
            const t=i*.1;
            const at=add(base,sub(eye,base),t);
            if(distance(home,{x:at[0],y:at[1]})<6&&game.garage.byCell.has(voxelKey(
                floor((at[0]-home.x)/cell),floor((home.y-at[1])/cell),floor((at[2]-home.z)/cell)))){blocked=t;break;}
        }
        const ray=sub(eye,base),limit=hypot(...ray);
        const wall=traceStone(base,norm(ray),limit);
        if(wall<limit) blocked=min(blocked||1,wall/limit);
        if(blocked)eye=add(base,sub(eye,base),max(0,blocked-.15));
        eye[2]=max(ground(eye[0],eye[1])+.58,eye[2]);
    }
    const [right,ahead,up]=axes(cameraYaw,pitch,p?0:c.roll*(first?.43:.14));
    const scale=1/Math.tan((p?61:55+speedFov*10)*PI/360);
    return {eye,right,ahead,up,lens:[scale*canvas.height/canvas.width,scale],cockpit,first:eyes};
}
function label(id,value) {
    const el=$(id);
    if(el.textContent!==value)el.textContent=value;
}
let previousTip='';
function instruments(){
    const c=game.car,p=game.pilot,a=p||c;
    const speed=hypot(a.vx,a.vy);
    const tip=game.build?'editing':p?'walking':'driving';
    if(previousTip!==tip) { $('tip').innerHTML=keyMap[tip];previousTip=tip; }
    label('vehicle',p?'Diver  /  Jets':'Keel  /  '+(game.partsLost?game.partsLost+' lost':'Boost'));
    label('speed',round(speed*3.6).toString().padStart(3,'0'));
    label('state',p?(p.deck?'ON DECK':p.flying?'PACK ACTIVE':p.grounded?'ON FOOT':'FALLING'):
        c.air>4?'AIR  '+(c.air*dt).toFixed(2)+' S':c.burning?'BOOST':c.slip>6?'DRIFT':c.speed<-.3?'REVERSE':'DRIVE    '+round(game.rig.mass)+' KG');
    $('charge').style.transform='scaleX('+(p?p.fuel:c.boost)+')';
    $('message').hidden=game.notice<=0;
    label('message',game.notes);
    $('reticle').hidden=!p&&!pressed('KeyX')&&document.pointerLockElement!==canvas;
    $('edit').hidden=!game.build;
    if(game.build){
        const i=game.choice;
        const name=(i<6?'Foundry':'Trestle')+' '+art.names[i];
        label('edit',name+' × '+game.inventory[i]+'   /   '+game.rot*90+'°   ·   '+(current?
            'Target '+art.names[current.p[0]]+(current.valid?'  + Fit':'  · Blocked'):'Aim at the Keel or garage'));
    }
    if(game.longest>1.1||a.y>20)sawJump=true;
    const catchUp=game.carry||game.pads===3;
    const goal=p&&!p.deck&&distance(c,p)>28?c:catchUp?home:sawJump||p?game.truck:{x:0,y:-37};
    const bearing=turn(atan2(goal.x-a.x,goal.y-a.y)-cameraYaw);
    const marker=$('pointer');
    marker.style.left=clamp(50+bearing*37,9,91)+'%';
    const name=goal===c?'KEEL':goal===home?'GARAGE':goal===game.truck?'HAULER':'JUMP';
    label('pointer',(bearing<-1.19?'‹ ':'')+name+' '+round(distance(goal,a))+' m'+(bearing>1.19?' ›':''));
    label('job',catchUp?'Return run':sawJump||p?'Breakwater':'First run');
    label('objective',game.carry?'Bring the lift pad to the garage.':game.pads===3?'All lift pads fitted.':p?.deck?'Take a pad from the rear roof.':
        sawJump||p?'Jet onto the hauler’s rear roof.':'Drive through the arch. Take the jump.');
    label('detail',game.pads?game.pads+' / 3 PADS FITTED':game.longest?'BEST AIR  '+game.longest.toFixed(2)+' S':'C  View   ·   G  Garage');
    label('region',a.x>314?'The Gorge':distance(a,home)<9?'The Belfry':abs(a.x)<17&&abs(a.y-174)<50?'Mountain cut':'Saltwind');
}
function resize() {
    const scale=min(devicePixelRatio,1800/innerWidth,1152/innerHeight);
    canvas.width=max(1,round(innerWidth*scale));
    canvas.height=max(1,round(innerHeight*scale));
}
function events() {
    addEventListener('keydown',keydown);
    addEventListener('keyup',e=>keys.delete(e.code));
    addEventListener('resize',resize);
    addEventListener('blur',()=>{keys.clear();drag=false;motor.update(game,true);});
    document.addEventListener('visibilitychange',()=>{if(document.hidden)motor.update(game,true);});
    canvas.addEventListener('mousedown',e=>{
        if(paused)return;
        motor.start();drag=true;
        if(game.build&&e.button===0)edit('fit');
        if(!document.pointerLockElement)canvas.requestPointerLock?.()?.catch(()=>{});
    });
    addEventListener('mouseup',()=>drag=false);
    addEventListener('mousemove',e=>{
        if(paused||(!drag&&document.pointerLockElement!==canvas))return;
        if(game.pilot)look=turn(look+e.movementX*.003);
        else{orbit=turn(orbit+e.movementX*.003);returnDelay=1.75;}
        tilt=clamp(tilt-e.movementY*.0025,-1.26,.91);
    });
    canvas.addEventListener('webglcontextlost',()=>error(new Error('Graphics context lost. Reload to restart.')));
}
function error(e){
    $('splash').hidden=false;
    $('splash').textContent='Drywake could not start. '+e.message;
    console.error(e);
}
async function boot(){
    const g=canvas.getContext('webgl2',{antialias:true,alpha:false,powerPreference:'high-performance'});
    if(!g)throw Error('Enable WebGL 2 in a desktop browser and reload.');
    const compressed=Uint8Array.from(atob(encoded),c=>c.charCodeAt(0));
    const raw=await new Response(new Blob([compressed]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer();
    prepareGround();buildGeology();
    scene=new Landscape(g,raw,canvas);
    game=new Drive();
    resize();events();
    $('splash').hidden=true;
    $('hud').hidden=false;
    let last=performance.now(),accum=0;
    function frameLoop(now){
        const elapsed=clamp((now-last)*.001,0,.1);
        last=now;
        try {
            if(!paused){
                accum+=elapsed;
                while(accum>=dt){
                    game.step(input());
                    scene.particles(game);
                    accum-=dt;
                }
                const camera=view(elapsed);
                aim=camera; current=pick(camera);
                scene.render(game,camera,current);
                if(!clean)instruments();
                motor.update(game,muted||document.hidden||!document.hasFocus());
            }
        } catch(e) {error(e);return;}
        requestAnimationFrame(frameLoop);
    }
    requestAnimationFrame(frameLoop);
}
boot().catch(error);
