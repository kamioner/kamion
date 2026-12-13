from tools.worldgen.qa import route_obstacles as qa
import json
original = qa._surface_z
def trace(s, tree, point, previous):
    z = original(s, tree, point, previous)
    if z is None:
        print("missing", point.tolist())
    return z
qa._surface_z = trace
print(qa.run_tile("bialystok-dojlidy-stoczni", json.loads(qa.LINKS.read_text(encoding="utf-8"))["links"]))
