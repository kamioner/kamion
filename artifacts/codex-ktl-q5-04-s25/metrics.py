import csv,sys,math,pathlib
p=pathlib.Path(sys.argv[1])
rows=list(csv.DictReader((p/'frames.csv').open()))
for key,data in [('ms',rows),('allocated_bytes',rows),('factory_ms',list(csv.DictReader((p/'builds.csv').open())))]:
 v=sorted(float(r[key]) for r in data)
 print(key,len(v),dict(zip(('p50','p95','p99','p99.9','max'),[v[math.ceil(q*len(v))-1] for q in (.5,.95,.99,.999,1)])))
 if key=='ms': print('>100ms', [r['ms'] for r in data if float(r[key])>100])
def report(key, data):
 values=sorted(float(row[key]) for row in data if key in row and float(row[key])>=0)
 if values:
  print(key,len(values),{q:values[math.ceil(q*len(values))-1] for q in (.5,.95,.99,.999,1)})
 else:
  print(key,'UNVERIFIED')
report('gc_bytes',rows)
for column in ('peak_step_ms','elapsed_ms'):
 report(column,list(csv.DictReader((p/'builds.csv').open())))
if (p/'unload.csv').exists():
 contacts=list(csv.DictReader((p/'unload.csv').open()))
 failures=[r for r in contacts if r['old_hit']!='MISS' or r['live_hit']!=r['current']]
 print('unload probes',len(contacts),'failures',failures)
