from pathlib import Path
import subprocess,sys,zipfile,io
sys.path.insert(0,'tools/worldgen/qa')
import seams
base=Path(__file__).resolve().parent
rid='bialystok-skorupy'
other='bialystok-dojlidy-kolonia'
ref='a673380a4'
blob=subprocess.check_output(['git','archive','--format=zip',ref,'Data/Regions/'+other])
with zipfile.ZipFile(io.BytesIO(blob)) as z:z.extractall(base/'snapshot')
class Inputs:
 def __truediv__(self,t):
  return ((base/'snapshot' if t==other else Path.cwd())/'Data/Regions'/t)
seams.REG=Inputs()
sys.exit(seams.main(['--tiles',rid+','+other,'--json',str(base/'seam-south.json'),'--md',str(base/'seam-south.md')]))
