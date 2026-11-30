from hashlib import sha256
from json import dumps, loads
from subprocess import check_output

region = "Data/Regions/bialystok-industrial-c/generated/landmarks"
asset = "art-source/world/landmarks/viaduct_biezenstwa"
for revision in ("7dcba2cd9^1", "7dcba2cd9", "ddd4637d5", "1c4ef3449", "HEAD"):
    def read(path):
        return loads(check_output(["git", "show", f"{revision}:{path}"]))

    spec = read(f"{region}/viaduct_biezenstwa.spec.json")
    recorded = read(f"{asset}/viaduct_biezenstwa_meta.json")["spec_sha256"]
    calculated = sha256(dumps(spec, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    print(f"{revision}: {'MATCH' if recorded == calculated else 'MISMATCH'} spec={calculated} meta={recorded}")
