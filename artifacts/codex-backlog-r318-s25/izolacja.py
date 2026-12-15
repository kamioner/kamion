import sys
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path("tests/gis").resolve()))
import test_world_roads as roads
from roads import build_world
from streetscape import far_field, hero_bridge, hero_building, hero_depot
from navgraph import build_route_graph

def test_output_paths(tmp_path_factory):
    def probe(region, out_root, verbose):
        paths = [build_world.OUTPUT_ROOT, far_field.OUTPUT_ROOT, build_route_graph.OUT_DIR,
                 hero_bridge.REPO, hero_building.REPO, hero_depot.REPO, out_root]
        for path in paths:
            assert Path(path).resolve().is_relative_to(tmp_path_factory.getbasetemp().resolve())
        print("private outputs", len(paths))
        return None, None, None

    with patch.object(build_world, "build", side_effect=probe) as call, \
         patch.object(roads.shutil, "copytree"), patch.object(roads.shutil, "copyfile"):
        roads.world.__wrapped__(tmp_path_factory)
        call.assert_called_once()
