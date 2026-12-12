from pathlib import Path
import sys,json,csv,hashlib
sys.path.insert(0,"tools/worldgen")
import terrain
rid="bialystok-dojlidy-zabludowska"
src=list(csv.DictReader(open("artifacts/"+rid+"/wejscia/cache.csv")))
t=json.loads(Path("Data/Regions",rid,"terrain.json").read_bytes())
z=terrain.mosaic_nodes([Path(r["local_path"]) for r in src if r["local_path"].endswith(".asc")],t["bbox"])
q,_=terrain.encode_u16(z)
data=q.tobytes()
print(z.shape,hashlib.sha256(data).hexdigest())
assert hashlib.sha256(data).hexdigest()==t["sha256_r16"]
(Path(__file__).parent/"stage"/t["encoding"]["file"]).write_bytes(data)
