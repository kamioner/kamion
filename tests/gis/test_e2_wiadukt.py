"""B-136. Exercise the E-2 pass and the following route-sign stage in memory."""
import json
from pathlib import Path

import numpy as np
import pytest

from roads import network, junctions
from streetscape import furniture as FU, signs_route as SR


def _emit(graph, boundary=None):
    net = network.load(graph, tuple(graph["bbox"][:2]))
    network.assign_sides(net, [], built_up=False)
    junctions.build_junctions(net, [])
    if boundary:
        net.nodes[boundary]["boundary"] = True
    attrs = {e["id"]: e["attrs"] for e in graph["edges"]}
    pl = FU.Placer(lambda e, n: np.zeros_like(e))
    report, boards = {}, {}
    FU.direction_boards(pl, net, attrs, report, boards)
    SR.roundabout_signs(pl, net, [], attrs, report, set(), boards)
    items = [i for i in pl.items if i["src"].startswith("rule:destination:")]
    faces = {i["src"]: i for i in items if i["p"].startswith("board_E-2_")}
    assert len(items) == 2 * len(faces) == 2 * report["direction_boards"]
    assert {i["src"] for i in items if i["p"] == "sign_post"} == faces.keys()
    return faces


def test_dw669_wiadukt():
    path = Path(__file__).resolve().parents[2] / "Data/Regions/dw669-wiadukt/roads.graph.json"
    graph = json.loads(path.read_text(encoding="utf-8"))
    nodes = {"n2429640421", "n5887401131", "n6063790965"}
    graph["edges"] = [e for e in graph["edges"] if nodes.intersection((e["from"], e["to"]))]
    faces = _emit(graph)
    print(faces)
    assert set(faces) == {
        "rule:destination:c:w598865197:2429640421-5887401131",
        "rule:destination:c:w318135586:7110803160-6063790965",
    }
