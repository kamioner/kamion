from pathlib import Path
import subprocess,shutil,json,hashlib,sys,runpy,os
ev=Path(__file__).resolve().parent
rid=ev.name
lab=ev/'lab'
if sys.argv[1]=='stage':
    paths=subprocess.check_output(['git','-c','core.quotepath=false','ls-files','tools/worldgen','Data/Admin','Data/SourceManifests','Data/Regions/'+rid,'scripts/export-route.py','game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json','Data/Overrides','Data/Streaming','art-source/world','docs/reports/map/candidates.json','tools/__init__.py']).decode().splitlines()
    for p in paths:
        (lab/p).parent.mkdir(parents=True,exist_ok=True)
        shutil.copyfile(p,lab/p)
    for name in ['osm-geofabrik-podlaskie','wave-offline-nmt-'+rid,'wave-offline-orto-'+rid]+[f'gugik-{p}-{t}' for t in (2002,2061) for p in ('bdot10k','lod1-2024','lod2-2017')]:
        m=json.loads(Path(f'Data/SourceManifests/{name}.json').read_text('utf8'))
        for f in m.get('files',[m]):
            p=Path(f['local_path'])
            assert p.parts[:2]==('Data','raw') and '..' not in p.parts
            dst=lab/p
            dst.parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(p,dst)
            with dst.open('rb') as stream:
                sha=hashlib.file_digest(stream,'sha256').hexdigest()
            assert sha==f['sha256'] and dst.stat().st_size==f['size_bytes']
            print(sha,dst.stat().st_size,p)
else:
    os.chdir(lab)
    sys.argv=sys.argv[1:]
    sys.path[:0]=[str(Path(sys.argv[0]).resolve().parent),str(lab)]
    runpy.run_path(sys.argv[0],run_name='__main__')


