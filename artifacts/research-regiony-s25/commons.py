from download import *
P=pool()
chosen={k:select(k,P) for k in R}
todo={str(r[0]):(file(k,r),r) for k,a in chosen.items() for r in a if str(r[0]).isdigit()}
counts=Counter()
for f,r in [(f,r) for f,r in todo.values() if not valid(f)][:int(sys.argv[1])]:
 url=urls(r)[1].replace('upload.wikimedia.org','thumb.wikimedia.org')
 for _ in range(2):
  try:
   res=S.get(url,timeout=12)
   counts[res.status_code]+=1
   if res.ok:
    im=Image.open(io.BytesIO(res.content))
    im.verify()
    f.parent.mkdir(exist_ok=True)
    f.write_bytes(res.content)
    break
   if res.status_code==429:
    time.sleep(int(res.headers.get('Retry-After','10'))+1)
    continue
   if len(counts)<4:print(res.status_code,res.text[:100])
   url=url.replace('upload.wikimedia.org','thumb.wikimedia.org')
  except Exception as e:print(str(e)[:80])
 time.sleep(.55)
print(counts)


