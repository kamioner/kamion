"""Run offline build_region with the county order assigned by the tile card."""
import sys
from dataclasses import replace
from pathlib import Path

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / "tools/worldgen"))

import build_region

tile = "dw676-suprasl-03"
registry = build_region.regions.REGIONS
registry[tile] = replace(registry[tile], teryt_powiat="2061", teryt_powiat_extra=("2002",))
sys.argv[1:] = ["--region", tile, "--offline-index"]
build_region.main()
