from pathlib import Path
import xml.etree.ElementTree as ET,csv,collections,sys,re
d=Path(__file__).parent
prev=Path(sys.argv[1])/'codex-odbior-g48-g50-s25'
for mode in ['EditMode','PlayMode']:
 def read(p):return ET.parse(p/(mode+'.xml')).getroot()
 root=read(d)
 def cases(r):return collections.Counter((x.get('fullname'),x.get('result')) for x in r.iter('test-case'))
 new,old=cases(root),cases(read(prev))
 print(mode,len(new-old),len(old-new),[(k,v) for k,v in (new-old).items() if k[1]!='Passed'][:4])
 print([k for k in new if k[1]=='Inconclusive' or 'AirRecovery(True)' in k[0]])
 if mode=='EditMode':edit=root
rows=list(csv.DictReader((d/'audit.tsv').open(encoding='utf-8-sig'),delimiter='\t'))
assert len(set(x['path'] for x in rows))==288
table=['|Karta|Pliki|Klasa|Przypadki XML|Passed|Wynik|','|---|---|---|---:|---:|---|'];missing=[];count=0
for card in dict.fromkeys(x['card'] for x in rows):
 group=[x for x in rows if x['card']==card]
 assert len(group)==4 and all(Path(x['path']).is_file()==(x['present']=='True') for x in group)
 test=next(Path(x['path']) for x in group if '/Tests/' in x['path'] and x['path'].endswith('.cs'))
 label=test.stem
 n=sum(x['present']=='True' for x in group)
 name=label+' (brak źródła)';status='UNVERIFIED';total=0
 if n==4:
  src=test.read_text(encoding='utf-8-sig')
  assert re.search(r'class\s+'+label+r'\b',src) and 'EditMode' in test.parts
  ns=re.search(r"namespace\s+([\w.]+)",src);name=(ns[1]+"." if ns else "")+label
  f,=[x for x in edit.iter('test-suite') if x.get('classname')==name and x.get('type')=='TestFixture']
  cases=list(f.iter('test-case'));total=len(cases)
  assert total==int(f.get('testcasecount'))==int(f.get('passed'))>0 and all(x.get('classname')==name and x.get('result')=='Passed' and x.get('start-time') for x in cases)
  count+=total;status='PASS'
 else: missing.append(card)
 table.append(f'|{card}|{n}/4|{name}|{total}|{total}|{status}|')
print(count,missing)
(d/'table.md').write_text('\n'.join(table)+'\n',encoding='utf8')

