"""ADR 0972. Apply after build_region until player acceptance."""
from hashlib import sha256
import json
from pathlib import Path
import yaml

root = Path(__file__).resolve().parents[1]
region = root / "region.yaml"
manifest = root / "build_manifest.json"
data = json.loads(manifest.read_bytes())
raw = region.read_bytes()
if sha256(raw).hexdigest() != data["sha256"]["region.yaml"]:
    raise ValueError("Unexpected region.yaml hash")
cfg = yaml.safe_load(raw)
if cfg["id"] != "dk19-sokolka-13" or cfg.get("definition_only") is False:
    raise ValueError("Check region ID and acceptance status")
text = raw.decode()
if "definition_only" not in cfg:
    text = text.replace("\ncrs:", "\ndefinition_only: true\ncrs:", 1)
start = text.index("\nrebuild:\n")
end = text.index("\nwater:", start)
text = text[:start] + """
rebuild:
- wgpy.cmd tools/worldgen/build_region.py --region dk19-sokolka-13 --offline-index
- wgpy.cmd Data/Regions/dk19-sokolka-13/authored_overrides/pending.py""" + text[end:]
assert yaml.safe_load(text)["definition_only"] is True
region.write_bytes(text.encode())
data["sha256"]["region.yaml"] = sha256(region.read_bytes()).hexdigest()
manifest.write_bytes((json.dumps(data, indent=1) + "\n").encode())
