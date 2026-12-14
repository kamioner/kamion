async function render(){
const t=await (await fetch('tokens.json')).json()
for(const [k,v] of Object.entries(t)) document.body.style.setProperty('--'+k,typeof v==='number'?v+'px':v)
const page=location.search.slice(1)||'start'
document.body.classList.add(page==='kwit'?'receipt':page)
const P=t.id==='puls',K=t.id==='kwit',D=t.id==='dolina',Z=t.id==='zmiana'
const repeat=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('')
const icon=id=>`<svg class="icon"><use href="../icons.svg#${id}"/></svg>`
const logo=`<b class="brand"><svg viewBox="0 0 62 44"><path fill="currentColor" d="M0 42 13 2h11L11 42Zm17 0L30 2h10l-5 16L49 2h13L43 22l7 20H38l-6-17-5 17z"/></svg>KAMION</b>`
const btn=(a,b='arrow')=>`<button>${a}${icon(b)}</button>`
const lab=(s,i)=>`<small>${i?icon(i):''}${s}</small>`
const row=(a,b)=>`<div class="row"><span>${a}</span><b>${b}</b></div>`
const bar=n=>`<div class="bar"><i style="width:${n}%"></i></div>`
const tabs=(a,j=0)=>`<nav>${a.split('|').map((s,i)=>`<span class="${i===j?'on':''}">${s}</span>`).join('')}</nav>`
const svg=(v,s)=>`<svg class="art" viewBox="0 0 ${v}" xmlns="http://www.w3.org/2000/svg">${s}</svg>`
const truck=svg('1000 430',`
<g fill="var(--accent)"><circle cx="711" cy="158" r="127"/>
${repeat(29,i=>`<path opacity=".36" d="M${i*37-20} 318l30 -${50+i*71%102} 30 ${50+i*71%102}Z"/>`)}</g>
<g stroke="var(--ink)" stroke-width="4" fill="var(--surface)" stroke-linejoin="round">
<path d="M0 359H1000M66 387H345m85 0h95m282 0h143M265 409h506"/>
<path d="M118 269H873V323H118z" fill="var(--ink)"/>
<path d="M64 98H657V284H64z"/>
<path d="M72 109H649M72 266H649"/>
${repeat(22,i=>`<path d="M${81+26*i} 256v18" stroke-width="3"/>`)}
<path d="M212 289h174v38H212zM233 289v38m129-38v38M430 290h74v36h-74z"/>
<path d="M682 289V107h68q55 0 77 45l19 38 14 67 31 16v46H682z"/>
<path d="M697 120h45l35 30h-80zM757 165h62l25 80h-87z" fill="var(--ink)"/>
<path d="M699 165h43v131h-43zM752 259h39m68-7h-13v-63h19v32h-16M880 288h-18v12h29M656 277h22"/>
<path fill="var(--accent)" stroke="none" d="M93 133h17v106H93zm30 0h8v106h-8zm26 106 86-106h51l-86 106zm70 0 86-106h20l-86 106z"/>
${[104,171,538,605,808].map(x=>`<g transform="translate(${x} 326)"><circle r="33" fill="var(--ink)"/><circle r="19"/><circle r="7"/></g>`).join('')}
</g>`)
const terrain=repeat(27,i=>`<path transform="translate(${i*9} ${i*13})" d="M-400 50Q120 -150 306 23T642 78T1100 -75" />`)
const route="M802 457L734 399 622 245 540 170 443 109 339 144 246 205 181 210 163 340 297 391 435 390 563 452 802 457"
const map=svg('1000 600',`<rect width="1000" height="600" fill="var(--surface)"/>
<g fill="none" stroke="var(--rule)" stroke-width="1.5" opacity=".6">${D?terrain:repeat(16,i=>`<path d="M${i*67} 0v600M0 ${i*67}h1000"/>`)}</g>
<g fill="var(--accent)" opacity=".09"><path d="M0 0h240l-51 88-115 18L0 190ZM630 0h370v243L850 210 719 134Z M0 400l196 103 34 97H0Z"/></g>
<g fill="none" stroke="var(--rule)" stroke-width="5"><path d="M20 590 181 210 63 0M540 170 613 0M0 178 181 210 399 303 540 170 473 0M415 600 435 390 399 303 720 313 965 191M563 452 555 600M1000 525 802 457 898 316 890 219 798 0M802 457 720 313 813 183M80 370 303 495 297 391 246 205M692 600 802 457 980 374"/>
<path stroke="var(--muted)" stroke-width="9" opacity=".55" d="M-10 244q74-65 121-29t127 19q53-38 87 30t78 71q67 5 31 121t88 160"/>
<path d="${route}" stroke="var(--accent)" stroke-width="12" stroke-linejoin="round"/>
<path d="M181 210 163 340 297 391 435 390 563 452 802 457" stroke="var(--surface)" stroke-dasharray="12 10" stroke-width="4"/></g>
<g font-family="Inter" font-size="29" font-weight="600" fill="var(--ink)" stroke="var(--surface)" stroke-width="10" paint-order="stroke">
${[[802,457,'Białystok',-65,55],[181,210,'Tykocin',-80,-32],[443,109,'Knyszyn',-64,-35],[297,391,'S8',-24,53],[622,245,'DK65',20,-10],[163,340,'DW671',-125,4]].map(([x,y,a,l,h],i)=>`<text x="${x+l}" y="${y+h}">${a}</text>${i<3?`<circle cx="${x}" cy="${y}" r="14" fill="var(--accent)"/>`:''}`).join('')}
<text x="445" y="338" font-size="21" fill="var(--muted)">Narew</text></g>
<path d="M712 392l-4-46 41 22-23 4z" fill="var(--ink)" stroke="var(--surface)" stroke-width="4"/>`)
const head=(title,num)=>`<header>${logo}${tabs('Baza|Oferty|Mapa|Finanse|Opcje',num)}<b>Leszczyna Transport　 /　${num===3?'10:15':'08:40'}</b></header><div class="title"><h1>${title}</h1>${lab(['Białystok · garaż 01','Białystok · 5 ofert','Podlaskie · schemat','Dostawa / 024','Profil · Iga'][num],['home','box','route','paper','gear'][num])}</div>`
const foot=(a,b)=>`<footer><span><kbd>Esc</kbd> Wróć</span><span>${a}</span>${btn(b)}</footer>`
const panel=s=>`<article>${s}</article>`
const layout=(a,b)=>`<main>${a}${b}</main>`
const start=`<header>${logo}<b>Podlaskie　 /　Białystok</b>${lab('Iga　·　Zmień profil','home')}</header>
<div class="cover"><div class="copy">${lab(K?'List przewozowy　/　01':D?'Dolina Narwi　 /　01':Z?'Zmiana 01　 /　08:40':'Baza 01　 /　Podlaskie','route')}<h1>Kamion</h1><h3>Symulator transportu</h3></div><div class="drawing">${D?map:truck}</div></div>
<aside>${btn('Wznów jazdę')}<b>Nowa firma</b><b>Wczytaj</b><b>Plac ćwiczeń</b><b>Ustawienia</b><b>Informacje</b><b>Wyjdź</b></aside>`
const chart=svg('600 130',`<path stroke="var(--rule)" d="M0 100H600M0 55H600M0 10H600"/>${[35,59,46,74,60,90,70].map((h,i)=>`<rect x="${i*86+6}" y="${100-h}" width="65" height="${h}" fill="var(--${i===6?'accent':'muted'})"/><text x="${i*86+26}" y="126" font-family="Inter" font-size="18" fill="var(--ink)">${['Pn','Wt','Śr','Cz','Pt','So','Nd'][i]}</text>`).join('')}`)
const base=head('Początek zmiany',0)+layout(panel(`${lab('Następny odbiór　 /　08:55','clock')}<h2>Białystok ${icon('arrow')} Tykocin</h2>Palety drewniane　 ·　 12,4 t　 ·　 Rampa 03<div class="hero">${D?map:truck}</div>`),`<section>${panel(`${lab('Saldo firmy','chart')}<h2>18 460,00 zł</h2>Wpływy z ostatnich 7 dni${chart}`)}${panel(`${lab('Zestaw 04　 /　Kurtyna','truck')}${row('Paliwo','312 l　 /　 78%')}${bar(78)}${row('Stan techniczny','Sprawny')}${row('Stali klienci','4')}`)}</section>`)+foot('Poczta (2)　　 Historia　　 Serwis','Jedź po ładunek')
const offers=[['Tykocin','Palety','12,4','860'],['Knyszyn','Tarcica','16,0','720'],['Wasilków','Papier','8,2','540'],['Sokółka','Skrzynie','11,0','980'],['Grajewo','Opakowania','6,5','1 240']]
const market=head('Przewozy',1)+layout(panel(tabs('Wszystkie|Stali klienci|Powrotne')+`<table><thead><tr><th>Cel</th><th>Ładunek</th><th>Masa (t)</th><th>Fracht (zł)</th></tr></thead><tbody>${offers.map(r=>`<tr>${r.map(a=>`<td>${a}</td>`).join('')}</tr>`).join('')}</tbody></table>`),panel(`${lab('Oferta 024　 /　do 09:00','box')}<h2>Tykocin</h2>Skład Nad Łąką<div class="mini">${map}</div>${row('Fracht','860,00 zł')}${row('Szac. koszt paliwa','108,00 zł')}${row('Po paliwie','752,00 zł')}`))+foot('Pokaż na mapie　　 Sortuj według celu','Przyjmij ofertę')
const world=head('Plan przejazdu',2)+layout(`<div class="world">${map}</div>`,panel(`${lab('Pętla　 /　1 z 4','loop')}<h2>Przez Knyszyn</h2>${['Białystok','Knyszyn','Tykocin','Białystok'].map((a,i)=>row('0'+(i+1)+'　 '+a,['Start','DK65','Rozładunek','S8'][i])).join('')}${bar(25)}<p>${icon('warning')} Most w Tykocinie</p>${row('Oferta 024','860 zł')}${row('Oferta 025','720 zł')}`))+foot('Dodaj postój　　 Porównaj oferty　　 Anuluj cel','Prowadź')
const receipt=head('Dostawa zakończona',3)+layout(panel(`${lab('Skład Nad Łąką　 /　Tykocin','pin')}<h2>Palety drewniane</h2>12,4 t　 /　 Rampa 03<div class="stamp">${icon('check')} Opłacono</div><h3>Stały klient</h3>${bar(100)}3 z 3 opłaconych dostaw. Nowe oferty dostępne.`),panel(`${lab('Rozliczenie　 /　PLN','paper')}${row('Fracht','860,00 zł')}${row('Paliwo · 18 l × 6,00 zł','−108,00 zł')}<h2>752,00 zł</h2>Wynik po koszcie paliwa${row('Saldo po wypłacie','19 320,00 zł')}<p>${icon('clock')} Raport dnia o północy</p>`))+foot('Historia firmy　　 Zobacz nowe oferty','Wróć do bazy')
const settings=head('Ustawienia',4)+tabs('Grafika|Dźwięk|Sterowanie|Kierownica|Lusterka|HUD|Język',4)+layout(panel(`${lab('Okienka lusterek','gear')}${row('Pokaż w czasie jazdy','Włączone　<i class="switch"></i>')}${row('Profil','‹　 Trasa　 ›')}${row('Wysokość','42%')}${bar(60)}${row('Na zewnątrz','0°')}${bar(50)}${row('W górę','0°')}${bar(50)}`),panel(`${lab('Podgląd　 /　16:9','truck')}<div class="preview"><i></i><i></i></div>Ustawienia cofania mają osobny profil.`))+foot('Przywróć domyślne','Zapisz zmiany')
const confirmBox=`<article role="dialog">${lab('Oferta 024　 /　Białystok','box')}<h2>Przyjąć przewóz?</h2>Odbierz palety z rampy 03 i dostarcz je do Tykocina.${row('Fracht','860,00 zł')}<div class="actions"><b>Anuluj</b>${btn('Przyjmij','check')}</div></article>`
const zoom=svg('400 220',`<g stroke="var(--rule)" stroke-width="9" fill="none"><path d="M0 50L400 190M0 176L380 0M120 0V220M210 50H400M210 205V0"/></g><path d="M210 220V68Q210 50 228 50H400" fill="none" stroke="var(--accent)" stroke-width="14"/><path d="M210 116l-25 56 25-11 25 11Z" fill="var(--ink)" stroke="var(--surface)" stroke-width="4"/><text x="18" y="106" fill="var(--ink)" stroke="var(--surface)" stroke-width="8" paint-order="stroke" font-family="Inter" font-size="24">DW671</text>`)
const hud=`<div class="mirror left"></div><div class="mirror right"></div>
<div class="toast">${icon('warning')} Kolejka do zatoki　 ·　 Zwolnij</div>
<article class="gps"><h3>${icon('turn')} 350 m　 /　 Tykocin</h3>${zoom}</article>
<article class="dash"><div class="speed"><strong>42</strong> km/h <b class="sign">50</b><strong>D6</strong> <span class="beam">${icon('light')}</span> <b>09:36</b></div>
<div class="tele">1 240 obr/min　 R0　 Tempomat wył.　 ${icon('fuel')} 312 l</div>
<div class="tele">I　8,1 bar　　 II　8,1 bar　　 Praca　02:14</div></article>
<article class="load">${lab('Kurtyna　 /　12,4 t','box')}${row('Osie','68% limitu')}${bar(68)}${row('Kamera','Zza pojazdu')}</article><div class="hint"><kbd>I</kbd> Zwiń　　Panel</div>`
const telefon=hud+`<div class="wheel">${svg('360 360','<g stroke="var(--ink)" stroke-width="24" fill="none"><circle cx="180" cy="180" r="151"/><path d="M29 166L180 192 331 166M180 192V331"/></g><circle cx="180" cy="186" r="52" fill="var(--accent)"/><path stroke="var(--accent)" stroke-width="28" d="M160 30h40"/>')}</div><div class="pedals"><b>Hamulec</b><b>Gaz</b></div><div class="shift">R　 N　 <b>D</b></div>`
if(page==='telefon')document.body.classList.add('hud')
document.body.insertAdjacentHTML('beforeend',({telefon,dialog:confirmBox,start,baza:base,oferty:market,mapa:world,kwit:receipt,ustawienia:settings,hud})[page])
}
render()

