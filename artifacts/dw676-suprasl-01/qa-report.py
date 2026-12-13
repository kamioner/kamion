"""Run the repository QA reporter within the tile's evidence directory."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path.cwd() / "tools/worldgen"))
import qa_report

qa_report.OUT = Path(__file__).resolve().parent / "gis"
qa_report.main()
