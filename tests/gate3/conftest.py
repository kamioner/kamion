import json

import pytest


@pytest.fixture
def valid_audit(tmp_path):
    """Minimal Gate3Audit export with a material, a mesh and a ground hit."""
    audit = {
        "materials": [{"name": "concrete", "shader": "Lit", "base_color_srgb": [128, 128, 128],
                       "area_m2": 1, "base_map": ""}],
        "textures": [],
        "tiers": [{"name": name, "budgetTextureMB": budget}
                  for name, budget in (("Low", 64), ("Medium", 96), ("High", 256), ("Ultra", 384))],
        "mesh_summary": {"checked": 1, "missing_normals": 0, "missing_uv0": 0, "nan": 0,
                         "unreadable_by_api": 0},
        "meshes": [{"name": "post", "path": "post.asset", "has_normals": True,
                    "has_uv0": True, "nan_vertices": 0}],
        "ground_check": {"renderers_checked": 1, "renderers_floating": 0, "renderers_sunk": 0,
                         "renderers_no_ground": 0, "instances_probed": 0, "instances_floating": 0,
                         "instances_sunk": 0, "instances_no_ground": 0},
        "offenders": [],
    }
    path = tmp_path / "audit_raw.json"
    path.write_text(json.dumps(audit), encoding="utf-8")
    return path
