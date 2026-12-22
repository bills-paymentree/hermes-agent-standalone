// Browser integration test, no agent, host response or real audio.
const {chromium}=require('@playwright/test');const fs=require('node:fs'),assert=require('node:assert/strict');
(async()=>{
 const browser=await chromium.launch({channel:'chrome',headless:true});try{
 const source=fs.readFileSync(process.argv[2]||__dirname+'/plugin.js','utf8');
 for(const profile of ['one','two']){
 const page=await browser.newPage({viewport:{width:950,height:670},forcedColors:'active'});
 const errors=[];page.on('pageerror',err=>errors.push(err.message));
 await page.setContent(`<main><div data-slot="composer-bounds" style="position:relative;contain:layout paint;height:645px;overflow:hidden"><div style="height:600px;overflow:auto"><div style="height:1400px"></div><section data-slot="tool-approval-stack" data-approval-stack data-session-id="${profile}"><article data-slot="tool-approval-card" data-request-id="A"><div>Run command</div><pre>show the test message</pre><div data-slot="tool-approval-actions"><button data-approval-deny>Deny</button><button>Always</button><button data-approval-run>Run</button></div></article></section></div></div><div data-slot="composer-root" data-mic-phase="recording" style="position:absolute;top:520px;left:50px;width:800px;height:90px"></div></main>`);
 await page.evaluate(async code=>{
 window.words=[];window.actions=[];window.stops=0;window.speechSynthesis.speak=u=>{words.push(u.text);window.current=u};window.speechSynthesis.getVoices=()=>[{name:'Microsoft David',lang:'en-US',localService:true}];window.speechSynthesis.cancel=()=>stops++;window.SpeechSynthesisUtterance=class{constructor(t){this.text=t}};
 const q=x=>document.querySelector(x);q('[data-approval-run]').onclick=()=>actions.push('once');q('[data-approval-deny]').onclick=()=>actions.push('deny');
 const mod=await import(URL.createObjectURL(new Blob([code],{type:'text/javascript'})));mod.default.register({onDispose(fn){window.dispose=fn}})
 },source);
 const get=()=>page.evaluate(()=>({actions,words,stops}));const root=page.locator('[data-mic-phase]');const card=page.locator('article');const set=(el,key,value)=>el.evaluate((e,[k,v])=>e.setAttribute(k,v),[key,value]);
 const yes=page.getByRole('button',{name:'YES',exact:true}),no=page.getByRole('button',{name:'NO',exact:true});await yes.waitFor({timeout:3000});assert.ok(await no.isVisible());assert.equal(await page.getByRole('button').count(),2);assert.deepEqual((await get()).words,[]);
 const box=await page.locator('section').boundingBox();assert.ok(Math.abs(box.y+box.height-514)<2,JSON.stringify(box));assert.equal(await yes.evaluate(b=>getComputedStyle(b).backgroundColor),'rgb(0, 100, 0)');assert.equal(await no.evaluate(b=>getComputedStyle(b).backgroundColor),'rgb(176, 0, 32)');
 await set(root,'data-mic-phase','idle');await page.waitForFunction(()=>words.length===1);assert.deepEqual((await get()).words,['Allow show the test message']);assert.deepEqual((await get()).actions,[]);
 await set(root,'data-mic-phase','recording');await page.waitForFunction(()=>stops===1);await set(card,'data-request-id','B');await card.locator('pre').evaluate(e=>e.textContent='read a sample');await set(root,'data-mic-phase','idle');await page.waitForFunction(()=>words.length===2);assert.equal((await get()).words[1],'Allow read a sample');await page.evaluate(()=>current.onend());
 await yes.click();await no.click();assert.deepEqual((await get()).actions,['once','deny']);
 await set(card,'inert','');await yes.waitFor({state:'hidden'});await set(card,'data-approval-kind','network');await card.evaluate(e=>e.removeAttribute('inert'));await page.waitForTimeout(90);assert.equal(await yes.count(),0);await page.evaluate(()=>dispose());assert.equal(await page.locator('[data-permission-dock]').count(),0);assert.deepEqual(errors,[]);console.log(profile,'PASS: position, colors, native once/deny handlers, speech, MIC deferral, stale/next, specialized exclusion, unload');await page.close();
 }
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1})
