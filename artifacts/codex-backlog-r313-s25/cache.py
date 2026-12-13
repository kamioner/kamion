import runpy
from pathlib import Path
import sys
from unittest.mock import patch
sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
print("B-1002 target",cache.resolve(), "outside",not cache.resolve().is_relative_to(Path.cwd()))
restore = roads["_restore"]
for before in ({cache:b"old"},):
    after = {}
    with patch.object(Path,"mkdir",autospec=True) as mkdir, patch.dict(restore.__globals__, _snapshot=lambda:after), \
         patch.object(Path,"write_bytes",autospec=True) as write, \
         patch.object(Path,"unlink",autospec=True) as delete:
        restore(before,after)
        print("B-1002 simulated", "deleted mkdir/write/unlink",mkdir.call_count,write.call_count,delete.call_count)
