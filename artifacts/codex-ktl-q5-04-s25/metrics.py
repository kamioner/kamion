import csv,sys,math,pathlib
p=pathlib.Path(sys.argv[1])
rows=list(csv.DictReader((p/'frames.csv').open()))
for key,data in [('ms',rows),('allocated_bytes',rows),('factory_ms',list(csv.DictReader((p/'builds.csv').open())))]:
 v=sorted(float(r[key]) for r in data)
 print(key,len(v),dict(zip(('p50','p95','p99','p99.9','max'),[v[math.ceil(q*len(v))-1] for q in (.5,.95,.99,.999,1)])))
 if key=='ms': print('>100ms', [r['ms'] for r in data if float(r[key])>100])
