import hashlib
import json
import subprocess
from pathlib import Path

BASE = "ee4fb1023"
SPEC = "Data/Regions/bialystok-industrial-c/generated/landmarks/viaduct_biezenstwa.spec.json"
META = "art-source/world/landmarks/viaduct_biezenstwa/viaduct_biezenstwa_meta.json"

for name, reader in (("commit bazowy", lambda path: subprocess.check_output(["git", "show", f"{BASE}:{path}"])),
                     ("worktree", lambda path: Path(path).read_bytes())):
    spec, meta = json.loads(reader(SPEC)), json.loads(reader(META))
    digest = hashlib.sha256(json.dumps(spec, sort_keys=True, separators=(",", ":")).encode()).hexdigest()
    print(f"{name}: spec={digest}; meta={meta['spec_sha256']}; match={digest == meta['spec_sha256']}")
