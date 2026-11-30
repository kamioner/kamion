"""Uzupełnia łącznice, ronda i krótkie drogi na dwóch węzłach."""
import json

import osmium

from ekstrakcja import KEYS, OUT, PBF, TRANSFORM


class Links(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.roads = []

    def way(self, w):
        t = w.tags
        hwy = t.get("highway", "")
        if not hwy or hwy in ("construction", "proposed") or len(w.nodes) < 2:
            return
        refs = set(t.get("ref", "").replace(" ", "").split(";"))
        extra = refs.intersection({"681", "682"})
        connector = hwy.endswith("_link") or t.get("junction") in ("roundabout", "circular")
        if not (extra or connector or hwy in ("primary", "secondary", "tertiary", "unclassified")):
            return
        if not all(n.location.valid() for n in w.nodes):
            return
        xs, ys = TRANSFORM.transform([n.location.lon for n in w.nodes], [n.location.lat for n in w.nodes])
        local = any(
            abs(x - cx) < rx and abs(y - cy) < ry for x, y in zip(xs, ys)
            for cx, cy, rx, ry in ((749600, 592400, 2300, 2200), (782900, 558500, 7500, 7200))
        )
        if not (extra or connector or local):
            return
        props = {k: t[k] for k in KEYS if k in t}
        props.setdefault("ref", "")
        self.roads.append([w.id, props, list(zip([n.ref for n in w.nodes], xs, ys)), connector, local])


if __name__ == "__main__":
    links = Links()
    links.apply_file(str(PBF), locations=True)
    (OUT / "osm-lacznice.json").write_text(json.dumps(links.roads, separators=(",", ":")), encoding="utf8")
    print(len(links.roads))
