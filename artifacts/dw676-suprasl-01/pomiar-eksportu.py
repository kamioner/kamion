"""Verify world chunk digests and sweep both directed DW676 carriageways."""
from pathlib import Path
import hashlib
import json
import sys

sys.path.insert(0, str(Path.cwd() / "tools/worldgen"))
from qa import route_obstacles
from roads import pipeline
from roads.build_world import control_route_path
from roads.route import lane_route


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def verified(item):
    path = Path(item["file"])
    with path.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    assert digest == item["sha256"], path
    if "bytes" in item:
        assert path.stat().st_size == item["bytes"], path
    return path.stat().st_size


def main():
    rid = "dw676-suprasl-01"
    region = Path("Data/Regions") / rid
    out = Path(__file__).resolve().parent
    manifest = load(region / "generated/world_manifest.json")
    chunks = manifest["chunks"]
    assert len(chunks) == 64 and len({chunk["id"] for chunk in chunks}) == 64
    bytes_per_kind = {"High": sum(verified(chunk) for chunk in chunks),
                      "Low": sum(verified(chunk["low"]) for chunk in chunks),
                      "instances": sum(verified(chunk["instances"]) for chunk in chunks)}
    graph, routing, path = control_route_path(rid)
    outbound_ways = [routing[u][v]["id"].split(":")[0] for u, v in zip(path, path[1:])]
    assert outbound_ways == ["w1225165147", "w1328547583"], outbound_ways
    inbound, = [edge for edge in graph["edges"] if edge["osm_way"] == 249686131]
    assert routing.has_edge(inbound["from"], inbound["to"])
    assert not routing.has_edge(inbound["to"], inbound["from"])
    turn_restrictions = load(region / "turn_restrictions.json")["restrictions"]
    dw_ways = {1225165147, 1328547583, 249686131}
    related_restrictions = [row for row in turn_restrictions if {row["from_way"], row["to_way"]} & dw_ways]
    net, _, _, _ = pipeline.build_network(rid, graph)
    manifest_origin = manifest["origin_epsg2180"]
    node_xy = {node["id"]: (node["x"] - manifest_origin["x"], node["y"] - manifest_origin["y"])
               for node in graph["nodes"]}
    lane, _, _, length = lane_route(net, [(inbound["id"], inbound["from"], inbound["to"])], node_xy, 2.0)
    links = [dict(tile=rid, id="qa_dw676_powrot_do_wygody", e=lane[:, 0], n=lane[:, 1])]
    sweep = route_obstacles.run_tile(rid, links)
    assert sweep["built"] and len(sweep["routes"]) == 2, sweep
    report = dict(chunks_per_tier=64, bytes_per_kind=bytes_per_kind, outbound_graph_nodes=path,
                  inbound_graph_edge=inbound["id"], inbound_lane_length_m=round(float(length), 3),
                  turn_restrictions=len(turn_restrictions), dw676_turn_restrictions=related_restrictions,
                  route_obstacles=sweep)
    (out / "pomiar-eksportu.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    for route in sweep["routes"]:
        print(route)
    return int(any(route["colliders"] or route["no_surface_samples"] for route in sweep["routes"]))


if __name__ == "__main__":
    sys.exit(main())
