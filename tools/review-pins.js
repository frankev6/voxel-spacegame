// Local review overlay. Kept out of the reviewed document's CSS and keyboard handlers.
(()=>{
'use strict'
const {page,server,key}=document.currentScript.dataset
const endpoint=server+'/'+page+'/notes', prefix='drywake.notes.'+page+'.'
const host=document.createElement('div')
host.id='drywake-review'
host.style.cssText='all:initial;position:fixed;inset:0;z-index:2147483646;pointer-events:none;display:block'
document.body.append(host)
const ui=host.attachShadow({mode:'open'})
ui.innerHTML='<style>'+
':host{color-scheme:light}*{box-sizing:border-box}button,textarea,aside,div{font:14px/1.45 Inter,system-ui,sans-serif}button,textarea,aside,summary{pointer-events:auto}summary{margin-top:12px;cursor:pointer;font-weight:600}button{cursor:pointer;border:none;background:#e1ece9;color:#132932;border-radius:6px;padding:8px 12px;text-align:left;font-weight:600}button:hover{background:#abd8cb}button:focus-visible{outline:3px solid #f87c48}button:disabled{opacity:.55}#toggle{position:absolute;right:16px;bottom:16px;border-radius:24px;background:#132836;color:#fff;padding:11px 16px;border:1px solid #8cafbb;box-shadow:0 3px 10px #11293845}#toggle span{color:#a5eddd;font-weight:500;margin-left:10px}#toggle[data-warn]{background:#872e16}aside{position:absolute;color:#172933;background:#fffdf6;width:min(385px,calc(100% - 24px));max-height:calc(100% - 92px);overflow:auto;overscroll-behavior:contain;right:14px;bottom:72px;box-shadow:0 12px 56px #08182350;border:1px solid #8ea4a6;border-radius:12px;padding:17px}h3{font-size:18px;margin:0 0 8px}p{margin:5px 0;overflow-wrap:anywhere}small{display:block;color:#516368;white-space:pre-wrap;overflow-wrap:anywhere}textarea{background:white;color:#102831;border:1px solid #88aaae;border-radius:7px;padding:10px;width:100%;min-height:125px;resize:vertical;margin:10px 0}#save{background:#175e59;color:white}#msg{margin-top:9px;font-size:13px;color:#974018}.pin{pointer-events:auto;position:absolute;transform:translate(-50%,-100%);border-radius:18px 18px 18px 2px;min-width:26px;height:26px;padding:2px 6px;text-align:center;border:2px solid white;font-size:12px;color:#132737;background:#ff8c56;box-shadow:0 1px 5px #14243188}.here{background:#96f5df}.row{display:flex;flex-wrap:wrap;align-items:center;gap:6px}.row h3{flex:1;margin:0}.card{display:block;max-width:100%;width:100%;margin-top:9px;white-space:pre-wrap;overflow-wrap:anywhere}.card small{font-weight:400}#location{margin:10px 0;border-left:3px solid #ff7b47;padding-left:9px}#close{font-size:18px;padding:4px 10px}#toggle[aria-expanded=true] span{display:none}@media(max-width:600px){#toggle span{display:none}}'+
'</style><div id="pins"></div><button id="toggle" aria-expanded="false"></button><aside hidden aria-label="Page comments"><div class="row"><h3>Comments</h3><button id="close" aria-label="Close comments">×</button></div><div id="content"></div><div id="msg" role="status"></div></aside>'
const $=s=>ui.querySelector(s), area=$('#content'),panel=$('aside'), toggle=$('#toggle')
let notes=[],current=null,mode='',picking=false,online=false,busy=false,dirty=false,seq=0
function node(tag,text,cls=''){const e=document.createElement(tag);e.textContent=text;e.className=cls;return e}
function button(text,action){const b=node('button',text);b.onclick=action;return b}
function cache(k,v){try{if(v===null)localStorage.removeItem(prefix+k);else localStorage.setItem(prefix+k,JSON.stringify(v));return true}catch{return false}}
function cached(k){try{return JSON.parse(localStorage.getItem(prefix+k))}catch{return null}}
function pending(){
 try{return Object.keys(localStorage).filter(k=>k.startsWith(prefix+'pending.')).map(k=>JSON.parse(localStorage.getItem(k))).filter(Boolean)}catch{return []}
}
async function request(body){
 const result=await fetch(endpoint,{method:'POST',headers:{'Content-Type':'application/json','X-Drywake-Review':key},body:JSON.stringify(body),signal:AbortSignal.timeout(4500),credentials:'omit',referrerPolicy:'no-referrer'})
 if(result.status===409)throw Error('conflict')
 if(!result.ok)throw Error('save')
 return (await result.json()).notes
}
function badge(){
 const offline=pending().length
 toggle.textContent=picking?'Tap a spot · Cancel':(offline?offline+' unsynced':online?'✎  Comments  '+notes.filter(n=>n.state==='open').length:'✎  Local notes')
 toggle.toggleAttribute('data-warn',!!offline)
 if(!picking)toggle.append(node('span',offline?'Retry sync':'Shift + click'))
 toggle.setAttribute('aria-expanded',String(!panel.hidden))
}
function pathFor(el){
 const path=[]
 while(el&&el!==document.body){
  if(el.id&&document.getElementById(el.id)===el){path.unshift('#'+CSS.escape(el.id));break}
  const parent=el.parentElement
  if(!parent)break
  path.unshift(el.localName+':nth-child('+(Array.from(parent.children).indexOf(el)+1)+')')
  el=parent
 }
 return path.join('>')||'body'
}
const textOf=e=>(e?.innerText||e?.getAttribute('aria-label')||e?.getAttribute('alt')||'').replace(/\s+/g,' ').trim().slice(0,240)
const frac=(v,size)=>Math.round(Math.max(0,Math.min(1,v/Math.max(1,size)))*10000)/10000
function locate(ev){
 let leaf=ev.target.closest('svg,video,img,canvas')||ev.target.closest('p,li,h1,h2,h3,h4,button,small,summary,td,th,figcaption,blockquote,pre,label,a')||ev.target
 // Keep zoomed image notes on the same picture after the gallery closes.
 const bounds=leaf.getBoundingClientRect()
 const dialog=leaf.closest('dialog[open]')
 const original=dialog&&leaf.dataset.reviewOriginal&&document.getElementById(leaf.dataset.reviewOriginal)?.querySelector('img')
 if(original){dialog.close();leaf=original;leaf.scrollIntoView({block:'center',behavior:'instant'})}
 const a=leaf.closest('article[id],details[id],[data-review-id],section[id],figure[id],[id]')||leaf
 const s=leaf.closest('section')||leaf.closest('article[id],main,header,footer')||document.body
 const now=new Date().toISOString()
 const cp=document.caretPositionFromPoint?.(ev.clientX,ev.clientY)
 const range=cp?null:document.caretRangeFromPoint?.(ev.clientX,ev.clientY)
 const para=cp?.offsetNode||range?.startContainer,off=cp?.offset??range?.startOffset
 const passage=para?.nodeType===3&&leaf.contains(para)?para.textContent.slice(Math.max(0,off-80),off+100).trim():''
 const heading=s.querySelector('h1,h2,h3,h4,summary')||leaf.closest('section')?.querySelector('h2')
 const group=leaf.closest('article,details,figure,.diagram')
 const topic=group?.querySelector('h3,summary')||group?.querySelector('figcaption')
 return {id:crypto.randomUUID(),rev:0,passage,title:document.title.slice(0,300),section:textOf(heading)||s.id||'Page',topic:textOf(topic),anchor:a.id||s.id||'',selector:pathFor(leaf).slice(0,1000),quote:leaf===document.body?'':textOf(leaf),x:frac(ev.clientX-bounds.left,bounds.width),y:frac(ev.clientY-bounds.top,bounds.height),pageX:frac(ev.pageX,document.documentElement.scrollWidth),pageY:frac(ev.pageY,document.documentElement.scrollHeight),created:now,updated:now,state:'open',text:''}
}
function target(note){
 let e
 try{e=document.querySelector(note.selector)}catch{}
 if(note.quote&&textOf(e)!==note.quote){
  const base=document.getElementById(note.anchor)||document
  e=Array.from(base.querySelectorAll('p,li,td,button,summary,h1,h2,h3,h4,small,figcaption,svg')).find(n=>textOf(n)===note.quote)
 }
 // A rewritten page can explicitly point old selections at the new discussion.
 // Use the saved position within a section to distinguish split topics.
 if(!e&&note.anchor)e=Array.from(document.querySelectorAll('[data-review-from]')).find(
   marker=>marker.dataset.reviewFrom===note.anchor&&note.y<=Number(marker.dataset.reviewUntil??1))
 return e
}
function place(){
 $('#pins').replaceChildren()
 function pin(n,label){
  const el=target(n),r=el?.getBoundingClientRect()
  if(!r||!r.width||!r.height)return
  const top=r.top+n.y*r.height,left=r.left+n.x*r.width
  if(top<0||top>innerHeight+24||left<0||left>innerWidth)return
  const b=button(label,()=>edit(n));b.className='pin'+(n===current?' here':'');b.title=n.text||'New comment'
  b.style.left=Math.max(14,Math.min(innerWidth-14,left))+'px';b.style.top=Math.max(28,top)+'px'
  $('#pins').append(b)
 }
 notes.forEach((n,i)=>{if(n.state==='open'&&!picking)pin(n,String(i+1))})
 if(current&&!current.rev&&mode==='edit')pin(current,'+')
}
function setMessage(m){$('#msg').textContent=m}
function display(type){
 mode=type;panel.hidden=!type;area.replaceChildren();setMessage('');panel.scrollTop=0
 panel.style.left='';panel.style.right='14px'
 badge();place()
}
function close(){
 if(busy)return
 const draft=$('textarea')
 if(dirty&&draft&&draft.value.trim()&&!cache('draft',{...current,text:draft.value})){setMessage('Could not store draft. Keep this window open.');return}
 dirty=false;current=null;display('')
}
function edit(n,jump=false){
 if(busy||dirty)return
 current=n;display('edit')
 const el=target(n)
 if(jump&&el){for(let d=el.closest('details');d;d=d.parentElement?.closest('details'))d.open=true;el.scrollIntoView({block:'center',behavior:'instant'})}
 if(innerWidth>800&&el&&el.getBoundingClientRect().left+n.x*el.getBoundingClientRect().width>innerWidth-420){panel.style.left='14px';panel.style.right='auto'}
 $('h3').textContent=n.rev?'Edit comment':'New comment'
 const loc=node('div','');loc.id='location';loc.append(node('strong',n.topic||n.section),node('small',(n.passage||n.quote).slice(0,180)))
 const input=node('textarea','');input.placeholder='What should change here?';input.setAttribute('aria-label','Comment');input.value=n.text;input.maxLength=8000
 input.oninput=()=>{dirty=true;cache('draft',{...n,text:input.value})}
 const row=node('div','','row'),save=button('Save comment',()=>submit(n.state));save.id='save'
 row.append(save,button('Cancel',()=>{dirty=false;cache('draft',null);close()}))
 if(n.rev)row.append(button(n.state==='open'?'Resolve':'Reopen',()=>submit(n.state==='open'?'resolved':'open')))
 area.append(loc,input,row,node('small','⌘ / Ctrl + Enter to save. Esc keeps a draft.'))
 if(el?.hasAttribute('data-review-from'))setMessage('This section was revised. Your original selection is shown above.')
 else if(!el||!el.getClientRects().length)setMessage('This spot is filtered out or has changed. The original text is above.')
 input.focus({preventScroll:true});place()
}
async function submit(state){
 const field=$('textarea'),text=field.value.trim()
 if(!text||busy){if(!text)setMessage('Write a comment first.');return}
 const note={...current,text,state,updated:new Date().toISOString()}
 const stored=cache('pending.'+note.id,note)
 busy=true;seq++;field.disabled=true;setMessage('Saving…')
 try{
  notes=await request(note);online=true;cache('pending.'+note.id,null);cache('draft',null);cache('list',notes)
  busy=false;dirty=false;current=null;display('')
  toggle.textContent='✓ Saved to disk';setTimeout(badge,1800)
 }catch(err){
  busy=false;field.disabled=false
  if(err.message==='conflict'){
   cache('pending.'+note.id,null);current={...note,id:crypto.randomUUID(),rev:0};dirty=true
   setMessage('This note changed elsewhere. Save again to add your text separately.')
  }else{
   online=false
   setMessage(stored?'Held in this browser. Retry Save to sync to disk or export from Comments.':'Save failed. Keep this window open and copy your text.')
   if(stored){notes=notes.filter(n=>n.id!==note.id).concat(note);dirty=false;cache('draft',null)}
  }
  badge()
 }
}
function list(){
 if(busy)return
 current=null;display('list');$('h3').textContent='Comments'
 const draft=cached('draft')
 const row=node('div','','row')
 row.append(button('Pick a spot',()=>{picking=true;display('')}),button('Refresh',refresh),button('Export',()=>{
  const a=document.createElement('a'),blob=new Blob([JSON.stringify({page,notes,pending:pending()},null,2)],{type:'application/json'})
  a.href=URL.createObjectURL(blob);a.download=page+'.comments.json';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),1000)
 }))
 area.append(node('p','Shift + click anywhere, or pick a spot below.'),row)
 if(draft?.text)area.append(button('Resume draft',()=>edit(draft,true)))
 if(!online||pending().length)setMessage('Offline or unsynced. Refresh to reconnect. Export keeps a copy.')
 else area.append(node('small','Saved beside this page on disk.'))
 const resolved=node('details','')
 const count=notes.filter(n=>n.state==='resolved').length
 if(count)resolved.append(node('summary','Resolved ('+count+')'))
 notes.forEach((n,i)=>{
  const card=button((i+1)+' · '+(n.topic||n.section),()=>edit(n,true))
  card.className='card';card.append(node('small',n.text))
  const parent=n.state==='resolved'?resolved:area
  parent.append(card)
 })
 if(count)area.append(resolved)
}
async function refresh(){
 if(busy)return
 const id=++seq
 try{
  let synced=await request({read:true})
  for(const note of pending()){
   if(id!==seq)return
   try{synced=await request(note);cache('pending.'+note.id,null)}catch(err){
    if(err.message!=='conflict')throw err
    // Another tab changed the original. Keep this offline edit as a separate open note.
    const copy={...note,id:crypto.randomUUID(),rev:0,state:'open'}
    if(cache('pending.'+copy.id,copy))cache('pending.'+note.id,null)
   }
  }
  if(id!==seq)return
  notes=synced;online=true;cache('list',notes)
 }catch{if(id!==seq)return;online=false;notes=cached('list')||[]}
 for(const note of pending())if(!notes.some(n=>n.id===note.id&&n.rev>note.rev))notes=notes.filter(n=>n.id!==note.id).concat(note)
 if(mode==='list')list();else{badge();place()}
}
toggle.onclick=()=>{if(picking){picking=false;badge();place()}else if(mode==='edit')close();else if(mode)close();else{list();refresh()}}
$('#close').onclick=close
window.addEventListener('click',ev=>{
 if(ev.composedPath().includes(host)||!(ev.shiftKey||picking)||ev.button!==0)return
 ev.preventDefault();ev.stopImmediatePropagation()
 if(busy||dirty){setMessage('Save or cancel the current comment first.');return}
 picking=false;edit(locate(ev))
},true)
window.addEventListener('keydown',e=>{
 if(picking&&e.key==='Escape'){picking=false;badge();place();return}
 if(!e.composedPath().includes(host))return
 if(e.key==='Escape'){e.preventDefault();close()}
 if(e.key==='Enter'&&(e.metaKey||e.ctrlKey)&&mode==='edit'){e.preventDefault();submit(current.state)}
 e.stopImmediatePropagation()
},true)
let frame
function schedule(){if(!frame)frame=requestAnimationFrame(()=>{frame=0;place()})}
addEventListener('resize',schedule);addEventListener('scroll',schedule,true)
new ResizeObserver(schedule).observe(document.body)
addEventListener('focus',()=>{if(!dirty)refresh()})
document.addEventListener('input',schedule)
document.addEventListener('click',schedule)
badge();refresh()
})()
