"""Run the standard GIS reports inside the tile's evidence directory."""
from pathlib import Path
import sys

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import qa_report

qa_report.OUT = ROOT / "artifacts/bialystok-pieczurki-grabowka/gis"
qa_report.main()
