from archive import *

for tile in ids:
    src=store/tile
    dst=proof/'produkty'/tile
    manifest=read(src/'manifest.json')
    for key,(n,h,*_) in manifest['files'].items():
        target=dst/key
        if not target.resolve().is_relative_to(dst.resolve()):
            raise ValueError(key)
        target.parent.mkdir(parents=True,exist_ok=True)
        if not target.exists():
            shutil.copyfile(src/key,target)
        with target.open('rb') as f:
            if target.stat().st_size!=n or hashlib.file_digest(f,'sha256').hexdigest()!=h:
                raise ValueError(target)
    shutil.copyfile(src/'manifest.json',dst/'manifest.json')
    print(tile,len(manifest['files']),flush=True)
