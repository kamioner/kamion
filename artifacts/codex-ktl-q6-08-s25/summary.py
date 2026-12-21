import csv,sys
from pathlib import Path
p=Path(sys.argv[1])
def rows(name):
    with (p/(name+'.csv')).open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
frames=rows('frames')
pub=rows('publication')
for rows_,key,limit in [(frames,'ms',100),(pub,'publication_ms',4)]:
    values=[float(r[key]) for r in rows_]
    print(key,len(values),max(values),'above',limit,sum(x>limit for x in values))
print('stopped',sum(r['stopped'].lower()=='true' for r in pub),'wait_ms',round(sum(float(r['wait_ms']) for r in pub),4))
print('gc samples available',sum(int(r['gc_bytes'])>=0 for r in frames))
print((p/'stream.txt').read_text())
print((p/'gate.txt').read_text())
print(rows('ready'))
print(rows('builds'))
