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

const kits = all('#compare img');
const titles = ['Foundry','Trestle','Moult'];
const original = kits.map(i => i.alt);
const lists = kits.map((img,k) => {
  const list = document.createElement('div');
  list.className = 'sizes';
  for (const i of [3,4,5,0,1,2]) {
    const item = document.createElement('span');
    const title = document.createElement('b');
    title.textContent = plans[k].names[i];
    item.append(title,plans[k].dims[i].join(' × '));
    list.append(item);
  }
  img.closest('article').append(list);
  return list;
});
buttonSet('format', loose => {
  $('compare').classList.toggle('loose', Boolean(loose));
  kits.forEach((img,k) => {
    show(img,(loose ? 'tray-' : 'kit-') + plans[k].key,
      loose ? titles[k] + ' · Six loose blocks in two rows' : original[k]);
    lists[k].hidden = !loose;
  });
});

buttonSet('kitPicker', active => {
  kits.forEach((image,i) => image.closest('article').classList.toggle('picked',i === active));
});

let installed = false;
$('bolt').onclick = () => {
  installed = !installed;
  show($('fitting'),installed ? 'fit' : 'aim',installed ?
    'One quarter-turned slab protects the front wheel' :
    'An empty six-cell volume over the front wheel in the Belfry');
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
  show($('house'),'base' + i,'The Belfry · ' + name);
  $('baseName').textContent = name;
  $('baseStory').textContent = [
    'Drive in at ground level. There are 366 structural pieces in this bay, including the floor. In first person, one player can extend the roof while the other fits a seat or replaces cracked slabs below.',
    'The crew brought back 197 more pieces. A second storey and a low wall give you somewhere to watch the convoy. Climb its ladder, then take the service cable up to the turbine.',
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
