import subprocess,collections,pathlib,re
rows=subprocess.check_output(['git','ls-tree','-rl','47c22d2d']).splitlines()
files={p.decode():int(h.split()[-1]) for h,p in (r.split(b'\t',1) for r in rows) if h.split()[-1]!=b'-'}
for prefix in ('','artifacts/','game/','research/','game/Assets/_Project/Gameplay/','game/Assets/_Project/Tests/EditMode/','game/Assets/_Project/Tests/PlayMode/'):
 a=[p for p in files if p.startswith(prefix)]
 print(prefix or 'all',len(a),sum(files[p] for p in a),'cs',sum(p.endswith('.cs') for p in a),'unity',sum(p.endswith('.unity') for p in a))
print('exe',[(p,files[p]) for p in files if p.endswith('/Kamion.exe')])
print('seams',collections.Counter(l.split()[-1] for l in pathlib.Path('artifacts/lead-s25/seamfix-seam-z-po.log').read_text(encoding='utf8').splitlines() if 'collision' in l))
print('backlog',sum(bool(re.search(r'docs/owner/BACKLOG-S\d+.md$',p)) for p in files))
print('ktl factory',subprocess.run(['git','grep','-n','KtlRootFactory','47c22d2d','--','game/Assets/*.cs'],capture_output=True).stdout.decode())
