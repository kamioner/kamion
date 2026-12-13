from tools.worldgen.qa import route_obstacles as q
import json
original = q._surface_z
def trace(S, tree, p, previous):
    z = original(S, tree, p, previous)
    if z is None:
        print("Missing surface E,N relative to anchor:", p)
    return z
q._surface_z = trace
print(q.run_tile("bialystok-skorupy", json.loads(q.LINKS.read_text(encoding="utf-8"))["links"], None))
