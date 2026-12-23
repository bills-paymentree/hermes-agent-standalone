// Shared toolbar: presentation only. The native card owns all responses and lifetime.
const stackSelector = 'section[data-approval-stack][data-slot="tool-approval-stack"]'
const cardSelector = 'article[data-slot="tool-approval-card"][data-request-id]:not([inert]):not([aria-hidden="true"])'
const rootSelector = '[data-slot="composer-root"][data-mic-phase]'
// Presentation only. The native composer owns all transitions and submission.
const css = `
@layer toolbarMic {
 :root [data-slot="composer-root"]:is([data-mic-phase="review"],[data-mic-phase="sending"],[data-mic-phase="transcribing"]) :is(button.portal-composer-mic,button[aria-label="Dictate"],button[aria-label="Stop dictation"],button[aria-label="Turn off dictation"]):not([data-talk-end]) {
   background:#007331!important;color:white!important;opacity:1!important;forced-color-adjust:none!important;transition:none!important;
 }
 :root [data-slot="composer-root"][data-mic-phase="recording"] :is(button.portal-composer-mic,button[aria-label="Stop dictation"],button[aria-label="Turn off dictation"]) {background:#c00!important;color:white!important;forced-color-adjust:none!important;transition:none!important}
 :root [data-mic-phase="talk"] :is([data-dialogue-control="reader"],button.portal-composer-mic:not([data-talk-end])) {display:none!important}
}

[data-permission-dock] {position:fixed!important;z-index:29!important;max-width:none!important;box-sizing:border-box!important;padding:0!important;background:#000!important;color:#fff!important;forced-color-adjust:none;max-height:var(--pb-max)!important;overflow:auto!important;pointer-events:auto!important;isolation:isolate;border:2px solid white!important;border-radius:10px;}
[data-permission-dock] [data-approval-activity]{display:none!important}
[data-permission-binary]{background:#000!important;color:white!important;padding:8px!important;display:flex!important;flex-direction:column;gap:6px;user-select:text!important}
[data-permission-binary] > div:first-child:not(:has(.tabular-nums)) {display:none!important}
[data-permission-binary] > div:first-child > :not(.tabular-nums){display:none!important}
[data-permission-dock]{bottom:auto!important;right:auto!important;margin:0!important}
[data-permission-binary] > pre{display:block!important;margin:0!important;white-space:pre-wrap!important;overflow-wrap:anywhere!important;max-height:22vh!important;overflow:auto!important;user-select:text!important;color:white!important;background:black!important;font:600 21px/1.3 'Segoe UI',sans-serif!important;padding:3px 7px!important;direction:ltr;unicode-bidi:isolate}
[data-permission-binary] > pre::before{content:'Allow '}
[data-permission-binary] > pre::selection {color:white!important;background:red!important}
[data-permission-binary] > [data-slot="tool-approval-actions"]{display:flex!important;gap:12px!important;padding:0!important}
[data-permission-binary] > [data-slot="tool-approval-actions"] > button:not([data-approval-run]):not([data-approval-deny]){display:none!important}
[data-permission-binary] button[data-permission-label]{flex:1 1 0!important;min-width:0!important;font-size:0!important;min-height:50px!important;border:2px solid white!important;color:white!important;forced-color-adjust:none!important;cursor:pointer;border-radius:8px!important}
[data-permission-binary] button[data-permission-label] > *{display:none!important}
[data-permission-binary] button[data-permission-label]::after{content:attr(data-permission-label);font:700 24px/1.2 'Segoe UI',sans-serif!important;color:white!important}
[data-permission-binary] button[data-approval-run]{order:-1;background:#006400!important}
[data-permission-binary] button[data-approval-deny]{background:#b00020!important}
[data-permission-binary] button:focus-visible {outline:3px solid yellow!important;outline-offset:-5px!important}
[data-permission-binary] button:disabled {opacity:.55!important}
[data-permission-binary][data-voice-error]::after{content:'Permission speech unavailable';font-size:16px;color:white}
`
function visible(el) {
  return !!el && el.isConnected && !el.closest('[hidden],[inert],[aria-hidden="true"]') && el.getClientRects().length > 0 && getComputedStyle(el).visibility === 'visible'
}
function readCard(stack) {
  const cards = stack.querySelectorAll(cardSelector)
  if (cards.length !== 1) return null
  const card = cards[0]
  if (!card.dataset.requestId || card.hasAttribute('data-approval-kind') || card.querySelector('form,input,textarea,[data-slot="tool-approval-risk"]')) return null
  const text = card.querySelector(':scope > pre')?.textContent?.trim()
  const actions = card.querySelector(':scope > div[data-slot="tool-approval-actions"]')
  const yes = actions?.querySelector(':scope > button[data-approval-run]')
  const no = actions?.querySelector(':scope > button[data-approval-deny]')
  if (!text || !yes || !no || actions.querySelectorAll('[data-approval-run],[data-approval-deny]').length !== 2) return null
  const test = stack.hasAttribute('data-toolbar-local-test')
  return {stack,card,yes,no,test,message:'Allow '+text,key:JSON.stringify([stack.dataset.sessionId,card.dataset.requestId,text])}
}
function place({stack}, root) {
  const r=root.getBoundingClientRect()
  if (r.top<150 || r.width<220) return false
  const width=Math.min(innerWidth-12,r.width)
  const left=Math.max(6,Math.min(innerWidth-width-6,r.left))
  stack.setAttribute('data-permission-dock','')
  stack.style.setProperty('--pb-max',Math.floor(r.top-12)+'px')
  stack.style.setProperty('width',width+'px','important')
  // Hermes panes may establish a fixed containing block. Correct in screen coordinates.
  const b=stack.getBoundingClientRect()
  const dx=left-b.left,dy=r.top-6-b.bottom
  if(Math.abs(dx)>.5) stack.style.setProperty('left',((parseFloat(getComputedStyle(stack).left)||0)+dx)+'px','important')
  if(Math.abs(dy)>.5) stack.style.setProperty('top',((parseFloat(getComputedStyle(stack).top)||0)+dy)+'px','important')
  return true
}
function install(ctx) {
  const style=document.createElement('style');style.textContent=css;document.head.append(style)
  const mounted=new Map(), spoken=new Set()
  let speaking=null, frame=0, closed=false
  function stop(){
    const old=speaking;speaking=null
    if(old){old.utter.onend=old.utter.onerror=null;window.speechSynthesis.cancel()}
  }
  function announce(row){
    const synth=window.speechSynthesis
    if(!synth || !window.SpeechSynthesisUtterance){row.card.setAttribute('data-voice-error','');return}
    if(synth.speaking || synth.pending || synth.paused) return
    const local=synth.getVoices().filter(v=>v.localService && /^en/i.test(v.lang))
    if(!local.some(v=>/Microsoft David/i.test(v.name))){row.card.setAttribute('data-voice-error','');return}
    const utter=new SpeechSynthesisUtterance((row.test?'Test only. ':'')+row.message)
    utter.voice=local.find(v=>/Microsoft David/i.test(v.name))||local[0]
    row.card.removeAttribute('data-voice-error')
    speaking={key:row.key,utter}
    utter.onend=()=>{if(speaking?.utter===utter){spoken.add(row.key);speaking=null}}
    utter.onerror=()=>{if(speaking?.utter===utter){row.card.setAttribute('data-voice-error','');spoken.add(row.key);speaking=null}}
    try{synth.speak(utter)}catch{utter.onerror()}
  }
  function reset(row){
    const {card,yes,no,stack}=row
    for(const btn of [yes,no]){btn.removeAttribute('data-permission-label');btn.removeAttribute('aria-label')}
    card.removeAttribute('data-permission-binary');card.removeAttribute('data-voice-error');stack.removeAttribute('data-permission-dock')
    for(const k of ['top','left','width','--pb-max'])stack.style.removeProperty(k)
    mounted.delete(stack)
  }
  function update(){
    frame=0;if(closed)return
    const rows=[]
    for(const stack of document.querySelectorAll(stackSelector)){
      const row=readCard(stack)
      if(!row || !visible(stack)) continue
      const bounds=stack.closest('[data-slot="composer-bounds"]')
      let roots=[...(bounds?.parentElement || document).querySelectorAll(rootSelector)].filter(visible)
      if(!roots.length && document.querySelectorAll(stackSelector).length===1)roots=[...document.querySelectorAll(rootSelector)].filter(visible)
      if(roots.length!==1) continue
      row.root=roots[0];rows.push(row)
    }
    for(const old of [...mounted.values()])if(!rows.some(r=>r.stack===old.stack && r.card===old.card && r.yes===old.yes && r.no===old.no && r.key===old.key))reset(old)
    for(const row of rows){
      if(!mounted.has(row.stack)){
        if(row.yes.hasAttribute('aria-label')||row.no.hasAttribute('aria-label'))continue
        row.card.setAttribute('data-permission-binary','')
        for(const [btn,label] of [[row.yes,'YES'],[row.no,'NO']]){btn.dataset.permissionLabel=label;btn.setAttribute('aria-label',label)}
        mounted.set(row.stack,row)
      }
      if(!place(row,row.root))reset(row)
    }
    const row=rows.length===1?rows[0]:null
    const safe=row && row.root.dataset.micPhase==='idle' && mounted.has(row.stack) && visible(row.yes) && visible(row.no) && !row.yes.disabled && !row.no.disabled && document.visibilityState==='visible' && document.hasFocus() && !document.querySelector('[data-mic-phase="recording"],[data-mic-phase="transcribing"],[data-mic-phase="talk"],[data-shared-mic-state="recording"],[data-dictating],[role="dialog"][aria-modal="true"]')
    if(speaking && (!safe || speaking.key!==row.key))stop()
    if(safe && !speaking && !spoken.has(row.key))announce(row)
  }
  function schedule(){if(!closed && !frame)frame=requestAnimationFrame(update)}
  const observer=new MutationObserver(()=>{
    if(speaking && document.querySelector('[data-mic-phase="recording"],[data-mic-phase="talk"],[data-dictating]'))stop()
    schedule()
  })
  observer.observe(document.body,{subtree:true,childList:true,characterData:true,attributes:true,attributeFilter:['disabled','inert','hidden','aria-hidden','data-request-id','data-session-id','data-mic-phase','data-shared-mic-state','data-dictating']})
  const protect=e=>{if(e.target.closest?.('[data-permission-binary] > pre'))e.stopPropagation()}
  document.addEventListener('pointerdown',protect,true)
  const timer=setInterval(()=>{if(mounted.size || document.querySelector(cardSelector))schedule()},350)
  window.addEventListener('resize',schedule);window.addEventListener('blur',stop);window.addEventListener('focus',schedule)
  ctx.onDispose(()=>{closed=true;document.removeEventListener('pointerdown',protect,true);observer.disconnect();cancelAnimationFrame(frame);clearInterval(timer);stop();for(const old of [...mounted.values()])reset(old);style.remove();window.removeEventListener('resize',schedule);window.removeEventListener('blur',stop);window.removeEventListener('focus',schedule)})
  schedule()
}
export default {id:'toolbar-permissions',name:'Shared toolbar · Permissions',register:install}
