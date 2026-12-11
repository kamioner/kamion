exec(open('artifacts/research-dw676-suprasl-02-s25/check.py').read().split('a,t=')[0])
out=Image.new('RGB',(960,320))
for i,(x,y) in enumerate([(782025,597495),(781477,597636),(782455,598690)]):
 a,t=merge(sorted(src,key=lambda x:x.name),bounds=(x-40,y-40,x+40,y+40),res=.25,indexes=[1,2,3],method='last')
 out.paste(Image.fromarray(a.transpose(1,2,0)),(i*320,0))
out.save('artifacts/research-dw676-suprasl-02-s25/detail.png')
