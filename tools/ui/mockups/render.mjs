import {styles,screens,read} from './check.mjs'
import {chromium} from '../../../artifacts/ui-s25-cache/node_modules/playwright-core/index.mjs'
import fs from 'node:fs'
import path from 'node:path'
import {fileURLToPath} from 'node:url'
const root=fileURLToPath(new URL('../../../',import.meta.url))
const out=path.resolve(process.argv[2]||'artifacts/codex-ui-projekt-s25')
const browser=await chromium.launch({executablePath:process.env.EDGE||'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',headless:true})
try{
const p=await browser.newPage({viewport:{width:1920,height:1080}})
p.on('pageerror',console.error)
await p.route('**/*',route=>{
 const file=new URL(route.request().url()).pathname.slice(1)
 if(!/^(tools\/ui\/mockups\/|game\/Assets\/_Project\/UI\/Resources\/Fonts\/Inter-|docs\/design\/hud-0283-)/.test(file))return route.abort()
 return route.fulfill({path:path.join(root,file)})
})
const base='http://kamion.local/tools/ui/mockups/'
if(!process.argv.includes("--telefon")) for(const id of styles){
 fs.mkdirSync(path.join(out,id),{recursive:true})
 for(const screen of [...screens,"dialog"]){
 await p.goto(base+id+'/index.html?'+screen,{waitUntil:'domcontentloaded'})
 await p.waitForSelector('article,aside',{state:'attached'})
 await p.evaluate(()=>document.fonts.ready)
 const defects=await p.evaluate(()=>[...document.querySelectorAll('body,header,article,main,footer,aside,.row,.title,section,nav,button,small')].filter(e=>e.scrollWidth>e.clientWidth+2||e.scrollHeight>e.clientHeight+2||e.getBoundingClientRect().bottom>1081).map(e=>[e.tagName,e.className,e.scrollHeight-e.clientHeight,e.scrollWidth-e.clientWidth]))
 if(defects.length){console.error(id,screen,JSON.stringify(defects));process.exitCode=1}
 await p.screenshot({path:path.join(out,id,screen+'.png')})
 }
}
await p.setViewportSize({width:2400,height:1080})
await p.goto(base+'puls/index.html?telefon')
await p.waitForSelector('.wheel')
await p.evaluate(()=>document.fonts.ready)
await p.screenshot({path:path.join(out,'puls','telefon.png')})
if(!process.argv.includes("--telefon")){
await p.setViewportSize({width:1920,height:1080})
for(const sky of ['clear','overcast']){
 const color=sky==='clear'?'#d6d6d6':'#606060'
 for(const version of ['przed','po']){
  if(version==='przed'){
   await p.setContent('<style>body{margin:0;background:'+color+'}img{width:100%}</style><img src="'+base+'../../../docs/design/hud-0283-extended-16x9.svg">')
  }else{
   await p.goto(base+'puls/index.html?hud')
   await p.waitForSelector('.dash')
   await p.evaluate(c=>document.body.style.background=c,color)
  }
  await p.evaluate(()=>document.fonts.ready)
  await p.screenshot({path:path.join(out,sky+'-'+version+'.png')})
 }
}
await p.setViewportSize({width:3040,height:1560})
const data=f=>'data:image/png;base64,'+fs.readFileSync(path.join(out,f+'.png')).toString('base64')
const info=[
['Bursztyn i mat','Mocne liczby, niski pasek','Najbliżej ADR 0283','Niski · obecny pasek','Powiększyć skróty'],
['Druk i pieczęć','Wyraźne cyfry, dużo linii','Jasna karta razi nocą','Średni · linie i pola','Rozsunąć wiersze'],
['Zakola Narwi','Trasa na pierwszym planie','Potrzebny wariant nocny','Wyższy · maski mapy','Duże cele, mniej miejsca'],
['Tablica zmian','Silne wyróżnienie wyboru','Pas konkuruje z kontrolkami','Średni · osobne nagłówki','Wyraźne pola akcji']]
await p.setContent(`<!doctype html><style>@font-face{font-family:Inter;src:url(${base}../../../game/Assets/_Project/UI/Resources/Fonts/Inter-Regular.otf)}body{margin:40px;background:#13191c;color:white;font:26px Inter}h1{font-size:44px;margin:0 0 24px}div{display:grid;grid-template-columns:202px repeat(7,380px);gap:16px;align-items:center;margin-bottom:16px}img{width:380px}b{font-size:34px}small{display:block;color:#cad2d4;font-size:20px;margin-top:8px}table{border-collapse:collapse;width:100%;margin-top:32px;text-align:left}td,th{padding:18px;border-top:1px solid #576268}th{color:#ffd18b}</style>
<h1>KAMION　 /　 Cztery kierunki interfejsu</h1>
<div><span></span>${['Start','Baza','Oferty','Trasa','Jazda','Rozliczenie','Ustawienia'].map(x=>'<span>'+x+'</span>').join('')}</div>
${styles.map((id,i)=>`<div><span><b style="color:${read(id+'/tokens.json').accent.replace('#244D99','#9cbfff').replace('#08644E','#95e4bf')}">${read(id+'/tokens.json').name}</b><small>${info[i][0]}</small></span>${screens.map(x=>'<img src="'+data(id+'/'+x)+'">').join('')}</div>`).join('')}
<table><tr><th>Styl</th><th>Odczyt w ruchu</th><th>Kabina</th><th>Koszt UI Toolkit / uGUI · ocena</th><th>Dotyk</th></tr>${styles.map((id,i)=>'<tr><td>'+read(id+'/tokens.json').name+'</td>'+info[i].slice(1).map(a=>'<td>'+a+'</td>').join('')+'</tr>').join('')}</table>`)
await p.evaluate(()=>document.fonts.ready)
await p.screenshot({path:path.join(out,'porownanie.png'),fullPage:true})
await p.setViewportSize({width:1520,height:840})
await p.evaluate(()=>document.body.style.zoom=.5)
await p.screenshot({path:path.join(out,'mini.png'),fullPage:false})
await p.setContent('<style>body{margin:0;background:#111;display:grid;grid-template-columns:repeat(2,760px)}img{width:760px}</style>'+['clear-przed','clear-po','overcast-przed','overcast-po',...styles.map(x=>x+'/dialog')].map(f=>'<img src="'+data(f)+'">').join(''))
await p.screenshot({path:path.join(out,'kontrola.png'),fullPage:true})
}}finally{await browser.close()}

