from audit_s25 import *
import csv
rows={}
for r in csv.DictReader((out/'coverage.csv').open()):
    if not int(r['nodata_nodes']):continue
    t=r['tile']
    x,y,a,b=map(int,e.grid.bbox_of(t))
    need=e.needed_sheets((x,y,a,b))
    extra={e.nmt_sheet(i,j) for i in range(x,a+1) for j in (y,b)}|{e.nmt_sheet(i,j) for j in range(y,b+1) for i in (x,a)}
    if extra-need:rows[t]=sorted(extra-need)
(out/'extra.json').write_text(json.dumps(rows,indent=2))
s=set().union(*rows.values())
print(len(rows),len(s),len(s-e.nmt_index().keys()))
