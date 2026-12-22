"""Run four foreground pytest shards. Also loaded as their reporting plugin."""
import json
import os
import subprocess
import sys
import time
from collections import Counter
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path


def pytest_collection_finish(session):
    Path(os.environ["GIS_IDS"]).write_text(
        json.dumps([item.nodeid for item in session.items]), encoding="utf8"
    )


def pytest_runtest_logreport(report):
    with open(os.environ["GIS_TIMES"], "a", encoding="utf8") as out:
        print(json.dumps([report.nodeid, report.when, report.duration, report.outcome, hasattr(report, "wasxfail")]), file=out)


def main():
    start = time.monotonic()
    root = Path("artifacts/gis")
    run = root / time.strftime("%Y%m%d-%H%M%S")
    run.mkdir(parents=True)
    print(run, flush=True)

    def invoke(name, args):
        ids = run / f"{name}.json"
        env = dict(os.environ, GIS_IDS=str(ids), GIS_TIMES=str(run / f"{name}.jsonl"),
                   PYTHONUTF8="1")
        with (run / f"{name}.log").open("wb") as log:
            code = subprocess.call(
                ["cmd", "/c", sys.argv[1], "-m", "pytest", "-p", "scripts.gis_parallel",
                 "-q", "--color=no", f"--basetemp={run}/tmp{name}", "-o",
                 f"cache_dir={run}/cache{name}", *args],
                env=env, stdout=log, stderr=subprocess.STDOUT)
        return code, json.loads(ids.read_text()) if ids.exists() else []

    code, expected = invoke("collect", ["--collect-only", "tests/gis"])
    if code or not expected:
        print("Collection failed, see collect.log")
        return code or 2
    history = root / "seconds.json"
    # Cold start from the measured four-worker run 20261222-022820.
    previous = json.loads(Path(__file__).with_name("gis_seconds.json").read_text())
    if history.exists():
        previous.update(json.loads(history.read_text()))
    counts = Counter(node.split("::")[0] for node in expected)
    weights = {f: previous.get(f, count) for f, count in counts.items()}
    bins = [[] for _ in range(4)]
    totals = [0.0] * 4
    for file in sorted(counts, key=weights.get, reverse=True):
        i = totals.index(min(totals))
        bins[i].append(file)
        totals[i] += weights[file]

    def worker(i):
        files = run / f"{i}.txt"
        files.write_text("\n".join(sorted(bins[i])), encoding="utf8")
        return invoke(i, ["--durations=30", f"@{files}"])

    with ThreadPoolExecutor(4) as pool:
        results = list(pool.map(worker, range(4)))
    actual = Counter()
    seconds = Counter()
    executed = Counter()
    outcomes = Counter()
    phases = []
    summary = []
    for i, (status, nodes) in enumerate(results):
        code = max(code, status if status >= 0 else 2)
        actual.update(nodes)
        log = (run / f"{i}.log").read_text(encoding="utf8", errors="replace")
        summary.append(f"{i} exit={status} collected={len(nodes)} {log.strip().splitlines()[-1:]}")
        for line in log.splitlines():
            if line.startswith(("FAILED ", "ERROR ")):
                summary.append(line)
        timing = run / f"{i}.jsonl"
        if timing.exists():
            for line in timing.read_text().splitlines():
                node, phase, duration, outcome, expected_failure = json.loads(line)
                if expected_failure:
                    outcomes["xfailed" if outcome == "skipped" else "xpassed"] += 1
                elif phase == "call" or outcome != "passed":
                    outcomes["errors" if phase != "call" and outcome == "failed" else outcome] += 1
                seconds[node.split("::")[0]] += duration
                if phase == "setup":
                    executed[node] += 1
                phases.append((duration, phase, node))
    summary.append("Total " + " ".join(f"{k}={v}" for k, v in sorted(outcomes.items())))
    summary.append(f"Collected {actual.total()}/{len(expected)} in {time.monotonic()-start:.2f}s")
    summary.append(f"Started {executed.total()}/{len(expected)}")
    if executed != Counter(expected):
        summary.append(f"Not started {Counter(expected)-executed}, extra starts {executed-Counter(expected)}")
        code = 2
    if actual != Counter(expected):
        summary.append(f"Missing {Counter(expected)-actual}, extra {actual-Counter(expected)}")
        code = 2
    elif code < 2 and all(status in (0, 1) for status, _ in results):
        history.write_text(json.dumps(seconds, indent=2))
    summary.extend(f"{d:.2f}s {p} {n}" for d, p, n in sorted(phases, reverse=True)[:30])
    report = "\n".join(summary)
    (run / "summary.txt").write_text(report, encoding="utf8")
    print(report)
    return code


if __name__ == "__main__":
    sys.exit(main())
