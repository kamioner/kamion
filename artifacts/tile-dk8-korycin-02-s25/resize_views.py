from PIL import Image
import glob, os

os.chdir(os.path.dirname(os.path.abspath(__file__)) + "/topview")
for f in sorted(glob.glob("*.jpg")):
    if f.endswith("_view.jpg"):
        continue
    im = Image.open(f)
    w, h = im.size
    if w > 960:
        im = im.resize((960, int(h * 960 / w)))
    im.save(f.replace(".jpg", "_view.jpg"), quality=88)
    print(f, im.size)
