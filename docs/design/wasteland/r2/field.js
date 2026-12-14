'use strict';
const $ = id => document.getElementById(id);
const all = query => Array.from(document.querySelectorAll(query));
const src = id => 'img/' + id + '.jpg';

function buttonSet(id, change, initial = 0) {
  const buttons = all('#' + id + ' button');
  const choose = index => {
    buttons.forEach((button, i) => button.setAttribute('aria-pressed', i === index));
    change(index, buttons[index].textContent.trim());
  };
  buttons.forEach((button, i) => button.onclick = () => choose(i));
  choose(initial);
  return choose;
}

function show(img, id, description) {
  img.src = src(id);
  img.alt = description;
  img.setAttribute('aria-label', 'Enlarge ' + description);
}

function structural(type) {
  return type < 6 || (type >= 9 && type < 15);
}
function partStats(type, count) {
  const scale=count / inventory.dims[type].reduce((a,b)=>a*b);
  if (structural(type)) return [count*(type<6?2.72:1.02),scale*(type<6?68:26)];
  return inventory.values[type].map(n=>n*scale);
}
function totals(pieces) {
  let kg=0, hp=0;
  for (const [type,count] of pieces) {
    const [weight,health]=partStats(type,count);
    kg+=weight;
    hp+=health;
  }
  return Math.round(kg).toLocaleString('en')+' kg   /   '+Math.round(hp).toLocaleString('en')+' HP';
}

const kits = all('#compare img');
const keys = ['mixed','trestle','foundry'];
const original = kits.map(i=>i.alt);
const lists = kits.map((img,k) => {
  const list = document.createElement('div');
  list.className = 'sizes';
  const article=img.closest('article');
  const stats=document.createElement('div');
  stats.className='stats';
  stats.textContent=totals(inventory.designs[keys[k]].map(([t,x,y,z,w,d,h])=>[t,w*d*h]));
  article.querySelector('h3').after(stats);
  const ids=k===0?[2,11,1,10,5,14]:[3,4,5,0,1,2].map(n=>n+(k===1?9:0));
  for (const i of ids) {
    const item=document.createElement('span');
    const title=document.createElement('b');
    title.textContent=inventory.names[i];
    item.append(title,inventory.dims[i].join(' × '));
    list.append(item);
  }
  article.append(list);
  return list;
});
buttonSet('format', loose => {
  $('compare').classList.toggle('loose', Boolean(loose));
  kits.forEach((img,k) => {
    const desc = ['Sharing a footprint · cast slabs and girders','Trestle · Six parts','Foundry · Six parts'];
    show(img,(loose ? 'tray-' : 'kit-')+keys[k],loose ? desc[k] : original[k]);
    lists[k].hidden = !loose;
  });
});
buttonSet('kitPicker', active => {
  kits.forEach((image,i) => image.closest('article').classList.toggle('picked',i===active));
});

let installed = false;
$('bolt').onclick = () => {
  installed = !installed;
  show($('fitting'),installed ? 'fit' : 'aim',installed ?
    'One quarter-turned slab protects the front wheel' :
    'An empty six-cell volume over the front wheel in the Switchyard');
  $('pieceName').textContent = installed ? 'Slab · installed' : 'Slab · 1 available';
  $('bolt').textContent = installed ? 'Lift slab −' : 'Fit slab +';
  $('bolt').setAttribute('aria-pressed', installed);
};

buttonSet('looks', (i,name) => {
  const id = name.toLowerCase();
  show($('weather'),'storm-' + id,name + ' · Keel and the Diver on the high road');
  $('lookName').textContent = name;
  $('lookStory').textContent = [
    'My pick. Rust through ochre paint, black rubber and a pale helmet in copper dust. It feels hot and worked hard. Reserve the brightest lamps for things you can use.',
    'Steel blue, bone and a trace of sulphur. Frost makes the tread and glass easy to read. Dark gear can disappear against the shaded rock.',
    'Oxblood, burnt orange and soot under a red sky. The strongest silhouette of the three. It swallows the seams on the far side of the car.'
  ][i];
});
buttonSet('phase', (i,name) => {
  show($('house'),'base' + i,'The Switchyard · ' + name);
  $('baseName').textContent = name;
  $('baseStory').textContent = [
    'Drive in at ground level. There are 366 structural pieces in this bay, including the floor. In first person, one player can extend the roof while the other fits a seat or replaces cracked slabs below.',
    'The crew brought back 197 more pieces. A second storey and a low wall give you somewhere to watch the convoy. Climb its ladder, then take the service cable up to the service bridge.',
    'The corner loses 45 blocks in one hit. The hole opens a second way in. Borrow pieces from the parapet to close it, or leave a gap and turn the opening into a loading hatch.'
  ][i];
},1);
buttonSet('chase', (i,name) => show($('truck'),i ? 'leap' : 'breaker','Breakwater boarding · ' + name));

let mask = 0;
const slots = all('.slots button');
function fit(next) {
  mask = next;
  let mass = 0;
  const modules = [];
  slots.forEach((button,i) => {
    const on = Boolean(mask & 1 << i);
    button.setAttribute('aria-pressed', on);
    if (on) {
      mass += [8,3,9,6][i];
      modules.push(['cooling fan','relay','crate','boost coil'][i]);
    }
  });
  show($('back'),'pack' + mask,'Horizontal jetpack · ' + (modules.join(', ') || 'Empty mounts'));
  $('load').textContent = mass + ' / 26 kg';
  $('speed').textContent = (100 - mass) + '% run speed';
  document.querySelector('meter').value = mass;
  $('loadStory').textContent = mask ? [
    'Shorter cooldown.', 'Share a route marker.', 'Carry a spare block.', 'Get a second burst.'
  ].filter((_,i) => mask & 1 << i).join(' ') : 'Four free sockets. Full speed on foot and enough base thrust to reach the truck.';
  $('dump').disabled = !mask;
}
slots.forEach((button,i) => button.onclick = () => fit(mask ^ 1 << i));
$('dump').onclick = () => fit(0);
fit(0);

function plates(control, photo, title, detail, rows) {
  buttonSet(control,i=>{
    const [id,heading,copy]=rows[i];
    show($(photo),id,heading + ' · ' + copy);
    $(title).textContent=heading;
    $(detail).textContent=copy;
  });
}
plates('route','landscape','landmark','routeText',[
  ['arch','The throat','Two lines run under the ribs. Take the low side next to the hauler or climb the windward bank until you can look down into its cargo.'],
  ['climb','Slip face','A long climb and a blind drop. Cross the ridges diagonally to keep the tyres down. Hit them square to clear the trough.'],
  ['launch','The lip','The shelf ends abruptly. The white post marks the last straight run at the far ledge. Leave early and a sand chute catches you below.'],
  ['bore','The bore','A mountain road wide enough to pass the truck. Follow the roof lights out or break through a side chamber and cut a bend off the run.'],
  ['summit','The Cut','A second biome above the salt. Get out here. Cable bridges and broken floors lead down to the workshop in the gorge.']
]);
plates('dig','exposure','cutName','cutText',[
  ['cut-0','Trace a seam','A dark mineral layer crosses several blocks. The step below it gives the Diver somewhere to stand.'],
  ['cut-1','Read the depth','The first bite exposes a new surface inside the wall. You can still put your boots on the uncut ledge.'],
  ['cut-2','Open the line','The Keel is visible on the far side. Widen the opening for the tyres or keep it tight enough that only a person can follow.']
]);
plates('yard','yardShot','yardRole','yardText',[
  ['yard1','At the winch','Hook Ballast to the line and reverse to raise the lowest freight car. A friend on the cable calls the stop when both decks line up.'],
  ['yard2','On the rail','Boost across the couplings while the driver holds tension. Pull the first jet out and the driver has to pay out cable for your way back.']
]);
plates('flood','floodShot','floodRole','floodText',[
  ['flood1','In the cistern','Run across the maintenance bridge. One player unpins the pallet while the other climbs to the inlet wheel.'],
  ['flood2','At the wheel','Flood the chamber to carry your partner to the upper gallery. Stop short of the ceiling or the last ledge disappears under water.']
]);
all('[data-plan]').forEach(button=>button.onclick=()=>{
  $('target').querySelector('button').click();
  $('system').value=button.dataset.plan;
  $('system').dispatchEvent(new Event('change'));
  location.hash='bench';
});
const bins=[
  [[6,'wheel','Deep tread and a protected hub. Budget six cells above the axle for the tyre.'],
   [15,'part-15','Stay on top of loose sand with a heavy load. The extra width costs room at the hub.'],
   [16,'part-16','A narrow wheel that slips between broken rails. It sinks first on soft slopes.']],
  [[8,'jet','Push through a long climb. Leave the hot end clear of the cargo rack.'],
   [17,'part-17','A brief upward kick. Fit a pair on opposite sides to jump without rolling.'],
   [18,'part-18','Fast response out of a bend. Runs hot before the end of a long straight.']],
  [[19,'part-19','A short electric storm slows nearby pursuit vehicles. A second rider steers the field.'],
   [20,'part-20','Leave a false convoy on the scanners and make a quiet turn into the tunnel.'],
   [21,'part-21','A fork of violet light pushes a rival sideways. A light trike feels the recoil.']],
  [[7,'seat','One seat per rider. Free up its space when you travel alone.'],
   [22,'part-22','Return four small finds in one sealed bin. Pop the entire locker free if the car is stranded.'],
   [23,'part-23','Ride low between the wheels. A fast dismount matters more than protection on a scout.']]
];
const racks=all('#hardware article');
racks.forEach(article=>article.append(document.createElement('button')));
buttonSet('shelf',i=>bins[i].forEach(([type,id,copy],index)=>{
  const card=racks[index], name=inventory.names[type];
  show(card.querySelector('img'),id,name+' · '+copy);
  const size=document.createElement('span');
  size.textContent=inventory.dims[type].join(' × ');
  card.querySelector('h4').replaceChildren(name,size);
  card.querySelector('p').textContent=copy;
  const button=card.querySelector('button');
  button.textContent='Fit in bench ↗';
  button.setAttribute('aria-label','Fit '+name+' in bench');
  button.onclick=()=>{
    $('part').selectedIndex=type;
    $('part').dispatchEvent(new Event('change'));
    location.hash='bench';
  };
}));

const gallery = all('section img');
let page = 0;
const viewer = $('viewer');
function inspect(index) {
  page = (index + gallery.length) % gallery.length;
  const img = gallery[page];
  $('large').src = img.src;
  $('large').alt = img.alt;
  $('frame').textContent = 'PLATE ' + String(page + 1).padStart(2,'0') + ' / ' + gallery.length;
  $('caption').textContent = img.alt;
  if (!viewer.open) viewer.showModal();
}
gallery.forEach((img,i) => {
  img.setAttribute('role','button');
  img.setAttribute('aria-label','Enlarge ' + img.alt);
  img.tabIndex = 0;
  img.onclick = () => inspect(i);
  img.onkeydown = e => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      inspect(i);
    }
  };
});
$('prev').onclick = () => inspect(page - 1);
$('next').onclick = () => inspect(page + 1);
$('close').onclick = () => viewer.close();
viewer.addEventListener('click',e => { if (e.target === viewer) viewer.close(); });
viewer.addEventListener('keydown',e => {
  if (e.key === 'ArrowLeft') inspect(page - 1);
  if (e.key === 'ArrowRight') inspect(page + 1);
});
const links = all('nav a');
function markSection() {
  const current = links.filter(a => $(a.hash.slice(1)).getBoundingClientRect().top < 142).pop();
  for (const link of links) {
    if (link === current) link.setAttribute('aria-current','location');
    else link.removeAttribute('aria-current');
  }
}
addEventListener('scroll',markSection,{passive:true});
markSection();
