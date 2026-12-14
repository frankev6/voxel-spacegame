'use strict';
const $ = id => document.getElementById(id);
const src = id => 'img/' + id + '.jpg';
const plates = {
  cover:'Keel · The Salt Run', sirocco:'Spar · Red squall', sound:'Mantle · Night crossing',
  fen:'Glass Fen · Low causeway', pass:'Blue Teeth · Upper works',
  keel:'A · Keel', spar:'B · Spar', mantle:'C · Mantle',
  'keel-split':'Keel · Exploded', 'spar-split':'Spar · Exploded', 'mantle-split':'Mantle · Exploded',
  'keel-aft':'Keel · Sprint jets', 'spar-aft':'Spar · Sprint jets', 'mantle-aft':'Mantle · Sprint jets',
  wheel:'Mud wheel', seat:'Passenger seat', cargo:'Cargo cage', fan:'Sprint jet', pulse:'Pulse turret', magnet:'Tow magnet',
  bike:'Needle · Trail bike', crew:'Divers · Front & back', pack:'Pack · Empty',
  packjets:'Pack · Twin jets',packcargo:'Pack · Hauler',packmix:'Pack · Mixed',packsentry:'Pack · Turret',
  home:'The Switchyard · Ferry landing',roof:'The Switchyard · Lookout',rig:'Breakwater · Scale study',
  ride:'The chase',board:'The transfer',deck:'The prize',build:'The refit',
  step2:'Early cube study · Frame',step3:'Early cube study · Finished',wreck:'Early cube study · Damage'
};
function plate(el,id){
  el.dataset.plate=id;
  el.src=src(id);
  el.alt=plates[id];
}
function pills(id,choose){
  const buttons=[...$(id).querySelectorAll('button')];
  const set=value=>{
    buttons.forEach(b=>b.setAttribute('aria-pressed',b.dataset.value===value));
    choose(value);
  };
  buttons.forEach(b=>b.addEventListener('click',()=>set(b.dataset.value)));
  set(buttons.find(b=>b.getAttribute('aria-pressed')==='true').dataset.value);
  return set;
}
const scenes=['cover','fen','pass','sirocco','sound'];
let sceneIndex=0;
function cycle(n){
  sceneIndex=(sceneIndex+n+scenes.length)%scenes.length;
  const key=scenes[sceneIndex];
  $('hero').src=src(key);
  $('hero').alt=plates[key];
  $('sceneName').textContent=['The Salt Run','Glass Fen','Blue Teeth','Red squall','Night crossing'][sceneIndex];
  $('counter').textContent='0'+(sceneIndex+1)+' / 05';
}
document.querySelector('.prev').onclick=()=>cycle(-1);
document.querySelector('.next').onclick=()=>cycle(1);
pills('views',suffix=>{
  document.querySelectorAll('[data-rig]').forEach(b=>{
    const id=b.dataset.rig+suffix;
    b.querySelector('img').src=src(id);
    b.querySelector('img').alt=plates[id];
  });
});

const packs={
  pack:[0,6.2,7.4,'A solo diver can clear the 5.9 m aft rail with a clean burn. Take a second pulse in reserve for a missed approach.'],
  packmix:[14,5.4,8.1,'One jet, one cage. Take the high rail and pocket a small part. A full cage leaves 10 kg for its contents.'],
  packjets:[16,5.3,10.6,'Reach the roof of the condenser in one burn. The extra mass still slows the run-up.'],
  packcargo:[12,5.5,6.3,'Two empty cages. Fill them with another 12 kg and lift falls to 5.1 m. Drop a cage or try the rear ladder.'],
  packsentry:[18,5.1,5.6,'Your friend brought a turret. The second socket has 6 kg left. The open rail is now too high from level ground.']
};
pills('loads',id=>{
  const [kg,speed,lift,text]=packs[id];
  plate($('packImg'),id);
  $('kg').textContent=kg+' kg';
  $('speed').textContent=speed.toFixed(1)+' m/s';
  $('lift').textContent=lift.toFixed(1)+' m';
  $('effect').textContent=text;
});

const routes={
  home:[
    [45,70,'Ferry floor','Drive straight up the old slipway. The two of you can walk around the same chassis. Put your haul on the actual floor and see what you have left to work with.'],
    [38,51,'Radio kitchen','Take the yellow stairs to the old ticket office. Pin the convoy times you heard over supper to the chart. Its grease marks still show the high tide.'],
    [66,39,'Counterweight','Use the crane to raise a wreck. Ride the empty hook to the rim, then walk out along the blades. Weighted cargo lowers the hook toward a submerged service hatch.'],
    [39,26,'Beacon loft','The last ladder winds around the lamp. Up here the fog thins enough to see the pump train’s dust plume crossing the salt.']
  ],
  roof:[[43,41,'A line of sight','A lit ring in the forest blinks twice, then goes dark. Line it up with the broken rail from the roof. That’s the bearing to a switching station where the next convoy stops.']],
  fen:[[36,26,'Glass Fen','Old inspection paths run just above the flood. Follow floating pollen to a shaft of warm air under the ring. Needle slips between the railings. A wider rig has to ford below or lay its own deck.']],
  cover:[[28,31,'Salt Run','On the dry lake a dust trail warns you before you hear an engine. Race the pump crews to the next ring, or climb its service stairs and wait for their train below.']],
  pass:[[75,29,'Blue Teeth','The upper spillway has lost its middle. A sprint-jet refit can clear the gap. Take the slow route with six wheels and a tow line to haul a missing bridge section back up. Either way, you reach the relay above the clouds.']]
};
pills('routes',id=>{
  plate($('worldImg'),id);
  const pins=$('pins');
  pins.replaceChildren();
  routes[id].forEach(([x,y,title,text],i)=>{
    const b=document.createElement('button');
    b.textContent=(i+1).toString().padStart(2,'0');
    b.setAttribute('aria-label',title);
    b.style.left=x+'%';
    b.style.top=y+'%';
    b.onclick=()=>{
      for(const other of pins.children)other.setAttribute('aria-pressed',other===b);
      $('place').textContent=title;
      $('routeCopy').textContent=text;
    };
    pins.append(b);
    if(!i)b.click();
  });
});

const beats={
  ride:['Catch the pump train.','Keep the truck just off your nose. Let your friend drive while you look for two cyan bars above the last axle. You can match speed on the straight or take a shorter, rougher line over the berm.','BREAKWATER &nbsp; / &nbsp; AFT DECK','<strong>108</strong> KM/H'],
  board:['Carry your speed.','Eject at any speed. The car rolls on and you keep its motion. Aim across the gap, then spend the last pulse on the landing. Your friend stays below to catch a falling prize or pick you up.','JETPACK &nbsp; / &nbsp; 2 PULSES','DECK &nbsp; +5.9 M'],
  deck:['Take one or take both.','Detach one cyan cassette and pass it down. The second wakes the escort. A matched pair gives the lift you need for the high road, but the driver has to give up both cargo slots to carry them.','TOLL UNION &nbsp; / &nbsp; AFT RACK','[ F ] &nbsp; RELEASE JET'],
  build:['Build shoulder to shoulder.','Back at the Switchyard, point at a face, rotate the ghost, then snap the part on. One player fits the jets while the other repairs the frame. If you reach for the same socket, the second ghost stays in hand. No lost part.','SHARED BAY &nbsp; / &nbsp; 2 BUILDERS','[ R ] ROTATE &nbsp; [ E ] FIT'],
  pass:['The high road stays open.','Take the jump with your new jets, then lower a service ramp from the other side. Tomorrow a friend can bring up a heavier machine. On the relay roof, a clipped voice answers your radio from somewhere under the lake.','BLUE TEETH &nbsp; / &nbsp; RELAY 03','<strong>812</strong> M']
};
pills('beats',key=>{
  const [title,body,task,value]=beats[key];
  plate($('raidImg'),key);
  $('beatTitle').textContent=title;
  $('beatBody').textContent=body;
  $('hud').innerHTML='<b>'+task+'</b><span>'+value+'</span>'+(key==='ride'||key==='pass'?'':'<i></i>');
});

const dialog=$('viewer'), keys=Object.keys(plates);
let current=0;
function view(id){
  $('sheets').hidden=!!id;
  $('single').hidden=!id;
  $('plateName').textContent=id ? plates[id] : 'All plates / '+keys.length;
  if(id){
    current=keys.indexOf(id);
    $('large').src=src(id);
    $('large').alt=plates[id];
  }
  if(!dialog.open)dialog.showModal();
  dialog.scrollTop=0;
  $('close').focus({preventScroll:true});
}
keys.forEach(id=>{
  const button=document.createElement('button');
  button.innerHTML='<img loading="lazy" src="'+src(id)+'" alt="">'+plates[id];
  button.onclick=()=>view(id);
  $('sheets').append(button);
});
document.querySelectorAll('img[data-plate]').forEach(img=>{
  if(!img.hasAttribute('src'))img.src=src(img.dataset.plate);
  img.tabIndex=0;
  img.setAttribute('role','button');
  img.onclick=()=>view(img.dataset.plate);
  img.onkeydown=e=>{
    if(['Enter',' '].includes(e.key)){e.preventDefault();img.click();}
  };
});
$('gallery').onclick=$('all').onclick=()=>view();
$('close').onclick=()=>dialog.close();
$('next').onclick=()=>view(keys[(current+1)%keys.length]);
$('previous').onclick=()=>view(keys[(current+keys.length-1)%keys.length]);
dialog.onkeydown=e=>{
  if(!$('single').hidden && e.key==='ArrowRight')$('next').click();
  if(!$('single').hidden && e.key==='ArrowLeft')$('previous').click();
};
const links=[...document.querySelectorAll('nav a')];
function track(){
  const active=links.filter(a=>document.querySelector(a.hash).getBoundingClientRect().top<160).pop();
  links.forEach(a=>a.classList.toggle('on',a===active));
}
window.addEventListener('scroll',track,{passive:true});
track();
