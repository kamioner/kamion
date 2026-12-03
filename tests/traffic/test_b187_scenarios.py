"""Executable reference for the B-187 documentation, independent of Unity."""

import csv
from pathlib import Path

import pytest


ZONE_BY_SCENARIO = {
    "roundabout": (0, 10, "hold_conflict"),
    "stop_line": (0, 10, "hold_conflict"),
    "signal_queue": (10, 20, "hold_queue"),
}


def decide(snapshot):
    scenario = snapshot["scenario"]
    start, end, occupied = ZONE_BY_SCENARIO[scenario]
    signal = snapshot["signal"]
    stop_complete = snapshot["stop_complete"]
    rear, front = snapshot["player_rear"], snapshot["player_front"]

    if snapshot["path"] != "ready" or not rear or not front:
        return "hold_unknown"
    if scenario == "signal_queue" and signal not in ("red", "yellow", "green"):
        return "hold_unknown"
    if scenario == "stop_line" and stop_complete not in ("yes", "no"):
        return "hold_unknown"
    if scenario == "signal_queue" and signal != "green":
        return "hold_signal"
    if scenario == "stop_line" and stop_complete == "no":
        return "hold_stop"
    if int(rear) <= end and int(front) >= start:
        return occupied
    return "enter"


@pytest.mark.parametrize("scenario", ZONE_BY_SCENARIO)
def test_documented_trace(scenario):
    with Path(__file__).with_name("b187_scenarios.tsv").open(encoding="utf-8") as file:
        snapshots = [
            row for row in csv.DictReader(file, delimiter="\t")
            if row["scenario"] == scenario
        ]

    assert snapshots
    assert [int(row["tick"]) for row in snapshots] == list(range(len(snapshots)))
    for order in (snapshots, reversed(snapshots)):
        for row in order:
            assert decide(row) == row["expected"], row
            assert decide(dict(row)) == row["expected"], row
