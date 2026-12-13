import sys
from pathlib import Path

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parents[1] / 'tools/worldgen'))
import qa_report

qa_report.OUT = here / 'gis'
qa_report.OUT.mkdir(exist_ok=True)
qa_report.main()
