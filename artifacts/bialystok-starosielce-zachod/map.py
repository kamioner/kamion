import sys
from pathlib import Path
sys.path.insert(0, 'tools/worldgen')
import qa_report
qa_report.OUT = Path(__file__).parent / 'map'
qa_report.main()
