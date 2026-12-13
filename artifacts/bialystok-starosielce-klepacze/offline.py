from pathlib import Path
import sys
sys.path.insert(0,str(Path("tools/worldgen").resolve()))
import build_region as b
work=Path(__file__).resolve().parent/"scratch"
b.DERIVED=work/"products"
b.RAW_ROOT=work/"unpacked"
b.osm_extract.CACHE_DIR=work/"cache"
rid=Path(__file__).resolve().parent.name
assert sys.argv[1:]==["--region",rid,"--offline-index"]
r=b.regions.get(rid)
assert not r.water and not r.rail
b.main()
