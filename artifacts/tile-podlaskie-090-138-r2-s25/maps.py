import sys,pathlib
sys.path.insert(0,'tools/worldgen')
import qa_report as q
q.OUT=pathlib.Path(__file__).parent
q.main()
