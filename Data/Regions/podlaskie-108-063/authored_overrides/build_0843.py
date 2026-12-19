"""ADR 0843. Local repair of invalid far-field polygons after rounding."""
from pathlib import Path
import sys

import shapely

REGION = "podlaskie-108-063"


class FarFieldGeometry:
    def __getattr__(self, name):
        return getattr(shapely, name)

    @staticmethod
    def union_all(parts):
        checked = []
        for part in parts:
            if part.geom_type == "Polygon" and not part.is_valid:
                print("ADR 0843 make_valid", shapely.is_valid_reason(part), part.bounds)
                part = shapely.make_valid(part)
            checked.append(part)
        return shapely.union_all(checked)


if __name__ == "__main__":
    sys.path.insert(0, str(Path(__file__).resolve().parents[4] / "tools/worldgen"))
    from roads import build_world
    from streetscape import far_field

    far_field.shapely = FarFieldGeometry()
    sys.argv = [sys.argv[0], "--region", REGION, "--context", "--refresh-restrictions"]
    build_world.main()
