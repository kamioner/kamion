import fs from 'node:fs'
export const styles=['puls','kwit','dolina','zmiana']
export const screens=['start','baza','oferty','mapa','hud','kwit','ustawienia']
export const read=file=>JSON.parse(fs.readFileSync(new URL(file,import.meta.url)))
const lum=h=>h.slice(1).match(/../g).reduce((s,c,i)=>{
 const n=parseInt(c,16)/255
 return s+[.2126,.7152,.0722][i]*(n<=.04045?n/12.92:((n+.055)/1.055)**2.4)
},0)
console.log("styl,tekst,tło,kontrast")
for(const id of styles){
 const t={...read(id+'/tokens.json'),white:'#ffffff',green:'#14714b',black:'#121212',red:'#B52028'}
 for(const bg of ['bg','surface','accent','white']){
  for(const fg of bg==='white'?['black','red','green']:bg==='accent'?['onAccent']:['ink','muted','accent']){
   let [a,b]=[lum(t[fg]),lum(t[bg])].sort((a,b)=>a-b)
   const r=(b+.05)/(a+.05)
   console.log([id,fg,bg,r.toFixed(2)].join(','))
   if(r<4.5)throw Error('AA')
  }
 }
}
