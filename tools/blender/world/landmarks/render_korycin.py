"""Render Korycin with the same cameras and clear/overcast checks as Unity."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_grajewo import REPO, main


if __name__ == "__main__":
    main(REPO / "artifacts/codex-hero-korycin-s25", "korycin", ("fence",),
         {"church": (142.5, 480, 30000), "belfry": (90, 330, 675)})
