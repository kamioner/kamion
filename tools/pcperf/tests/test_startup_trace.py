import csv
import json
from pathlib import Path
import sys

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import startup_trace  # noqa: E402

TRACE = Path(__file__).with_name("fixtures") / "b223-startup.csv"


def test_synthetic_cold_restart_and_missing_readiness():
    cold, restart, interrupted = startup_trace.analyze(TRACE)
    assert [
        (run["status"], run["shortcut_to_process_ms"], run["shortcut_to_menu_ms"], run["selection_to_driving_ms"])
        for run in (cold, restart, interrupted)
    ] == [
        ("COMPLETE", 140, 2870, 1230),
        ("COMPLETE", 85, 1730, 830),
        ("INCOMPLETE", 90, 1850, None),
    ]
    assert interrupted["missing"] == ["driving_ready"]


@pytest.mark.parametrize("run_id", ["cold-01", "restart-01"])
@pytest.mark.parametrize(
    ("event", "metric"),
    [("menu_ready", "shortcut_to_menu_ms"), ("driving_ready", "selection_to_driving_ms")],
)
def test_missing_visible_response_invalidates_pair(tmp_path, monkeypatch, capsys, run_id, event, metric):
    trace = tmp_path / "startup.csv"
    pair = {"cold-01", "restart-01"}
    with TRACE.open(encoding="utf-8") as source, trace.open("w", encoding="utf-8", newline="") as output:
        rows = csv.DictReader(source)
        writer = csv.DictWriter(output, fieldnames=rows.fieldnames)
        writer.writeheader()
        for row in rows:
            if row["run_id"] in pair and (row["run_id"], row["event"]) != (run_id, event):
                writer.writerow(row)

    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace), "--require-cold-and-restart"])
    assert startup_trace.main() == 2
    result = capsys.readouterr()
    runs = {run["run_id"]: run for run in json.loads(result.out)}
    assert runs[run_id]["status"] == "INCOMPLETE"
    assert runs[run_id]["missing"] == [event]
    assert runs[run_id][metric] is None
    assert runs[run_id]["start_kind"] in result.err
    other, = pair - {run_id}
    assert runs[other]["status"] == "COMPLETE"


@pytest.mark.parametrize(
    ("original", "corrupt", "error"),
    [
        ("cold-01,cold,driving_ready,6230", "cold-01,cold,driving_lab_selected,5000", "powtórzenie"),
        ("cold-01,cold,shortcut_start,0", "cold-01,cold,shortcut_start,1", "t_ms=0"),
        ("cold-01,cold,menu_ready,2870", "cold-01,cold,menu_ready,139", "kolejność"),
        ("cold-01,cold,menu_ready,2870", "cold-01,cold,process_start,2870", "powtórzenie"),
        ("cold-01,cold,menu_ready,2870", "cold-01,restart,menu_ready,2870", "start_kind"),
    ],
)
def test_rejects_bad_trace(tmp_path, original, corrupt, error):
    trace = tmp_path / "startup.csv"
    trace.write_text(TRACE.read_text(encoding="utf-8").replace(original, corrupt), encoding="utf-8")
    with pytest.raises(ValueError, match=error):
        startup_trace.analyze(trace)


@pytest.mark.parametrize(
    ("run_ids", "missing_kinds", "analysis_code"),
    [
        (("cold-01", "restart-01"), "", 0),
        (("cold-01",), "restart", 0),
        (("restart-01",), "cold", 0),
        (("cold-01", "restart-02"), "restart", 2),
        (("cold-01", "cold-02"), "restart", 0),
        (("restart-01", "restart-03"), "cold", 0),
        (("cold-01", "restart-01", "restart-02"), "", 2),
        (("restart-02",), "cold, restart", 2),
    ],
)
def test_cli_acceptance_preserves_run_results(tmp_path, monkeypatch, capsys, run_ids, missing_kinds, analysis_code):
    header, *rows = TRACE.read_text(encoding="utf-8").splitlines()
    rows += [row.replace("cold-01", "cold-02", 1) for row in rows if row.startswith("cold-01,")]
    rows += [row.replace("restart-01", "restart-03", 1) for row in rows if row.startswith("restart-01,")]
    trace = tmp_path / "startup.csv"
    selected_rows = [row for row in rows if row.split(",", 1)[0] in run_ids]
    trace.write_text("\n".join([header, *selected_rows, ""]), encoding="utf-8")

    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace)])
    assert startup_trace.main() == analysis_code
    analysis = capsys.readouterr()
    assert not analysis.err
    results = json.loads(analysis.out)
    assert {run["run_id"] for run in results} == set(run_ids)

    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace), "--require-cold-and-restart"])
    assert startup_trace.main() == (2 if missing_kinds else 0)
    acceptance = capsys.readouterr()
    assert acceptance.out == analysis.out
    expected_error = f"INCOMPLETE: brak kompletnej próby dla: {missing_kinds}\n" if missing_kinds else ""
    assert acceptance.err == expected_error


def test_cli_acceptance_rejects_invalid_trace(monkeypatch, capsys, tmp_path):
    trace = tmp_path / "startup.csv"
    trace.write_text("invalid_header\n", encoding="utf-8")
    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace), "--require-cold-and-restart"])

    assert startup_trace.main() == 2
    output = capsys.readouterr()
    assert not output.out
    assert output.err.startswith("INVALID:")


@pytest.mark.parametrize(
    ("source_kind", "quoted_interleaved", "third_run", "selection_shift", "expected"),
    [
        ("cold", False, False, 0, 2),
        ("restart", False, False, 0, 2),
        ("cold", True, False, 0, 2),
        ("cold", True, True, 0, 0),
        ("restart", True, True, 0, 0),
        ("cold", False, False, 1, 0),
    ],
)
def test_cli_acceptance_uses_full_event_times(
    tmp_path, monkeypatch, capsys, source_kind, quoted_interleaved, third_run, selection_shift, expected
):
    trace = tmp_path / "startup.csv"
    other_kind = "restart" if source_kind == "cold" else "cold"
    with TRACE.open(newline="", encoding="utf-8") as stream:
        rows = list(csv.reader(stream))[1:]
    source = [row for row in rows if row[0] == f"{source_kind}-01"]
    copied = [
        ["copy,01", other_kind, event, int(time) + (selection_shift if event in startup_trace.EVENTS[-2:] else 0)]
        for _, _, event, time in source
    ]
    with trace.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream, quoting=csv.QUOTE_ALL if quoted_interleaved else csv.QUOTE_MINIMAL)
        writer.writerow(startup_trace.HEADER)
        writer.writerows([row for pair in zip(source, copied) for row in pair] if quoted_interleaved else source + copied)
        if third_run:
            writer.writerows(row for row in rows if row[0] == f"{other_kind}-01")

    argv = ["startup_trace.py", str(trace)]
    monkeypatch.setattr(sys, "argv", argv)
    assert startup_trace.main() == 0
    descriptive = capsys.readouterr()

    monkeypatch.setattr(sys, "argv", [*argv, "--require-cold-and-restart"])
    assert startup_trace.main() == expected
    acceptance = capsys.readouterr()
    assert acceptance.out == descriptive.out
    runs = json.loads(acceptance.out)
    assert runs[0] | {"run_id": "copy,01", "start_kind": other_kind} == runs[1]
    if expected == 2:
        assert repr(source[0][0]) in acceptance.err
        assert repr("copy,01") in acceptance.err
    else:
        assert not acceptance.err


@pytest.mark.parametrize("kind", ["valid", "other-session", "bad-header", "missing"])
def test_cli_process_evidence_requires_pair_mode(tmp_path, monkeypatch, capsys, kind):
    evidence = tmp_path / "processes.csv"
    if kind == "bad-header":
        evidence.write_text("invalid_header\n", encoding="utf-8")
    elif kind != "missing":
        restart_session = "boot-b" if kind == "other-session" else "boot-a"
        evidence.write_text(
            ",".join(startup_trace.PROCESS_HEADER)
            + f"\ncold-01,boot-a,42,100\nrestart-01,{restart_session},43,100000100\n",
            encoding="utf-8",
        )

    def fail_on_open(path, *args, **kwargs):
        pytest.fail(f"Nieoczekiwany odczyt pliku: {path}")

    monkeypatch.setattr(Path, "open", fail_on_open)
    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(TRACE), "--process-evidence", str(evidence)])
    with pytest.raises(SystemExit) as error:
        startup_trace.main()

    assert error.value.code == 2
    output = capsys.readouterr()
    assert not output.out
    assert "--process-evidence wymaga --require-cold-and-restart" in output.err


@pytest.mark.parametrize(
    ("evidence_rows", "expected", "error"),
    [
        ("restart-equal,boot-a,42,62300100\n", 0, ""),
        ("restart-equal,boot-a,00042,0100\n", 2, "wspólna tożsamość"),
        ("", 2, "brak dowodu procesu dla run_id: 'restart-equal'"),
        ("restart-equal,boot-a,42,0\n", 2, "process_start_filetime"),
        ("restart-equal,boot-a,42,101\ncold-01,boot-a,42,102\n", 2, "powtórzony"),
        ("unknown,boot-a,42,101\n", 2, "nieznany"),
    ],
)
def test_cli_acceptance_checks_process_evidence(tmp_path, monkeypatch, capsys, evidence_rows, expected, error):
    header, *rows = TRACE.read_text(encoding="utf-8").splitlines()
    cold = [row for row in rows if row.startswith("cold-01,")]
    restart = [row.replace("cold-01,cold,", "restart-equal,restart,", 1) for row in cold]
    trace = tmp_path / "startup.csv"
    trace.write_text("\n".join([header, *cold, *restart, ""]), encoding="utf-8")
    evidence = tmp_path / "processes.csv"
    evidence.write_text(
        ",".join(startup_trace.PROCESS_HEADER) + "\ncold-01,boot-a,42,100\n" + evidence_rows,
        encoding="utf-8",
    )
    argv = ["startup_trace.py", str(trace)]
    monkeypatch.setattr(sys, "argv", argv)
    assert startup_trace.main() == 0
    descriptive = capsys.readouterr()

    monkeypatch.setattr(sys, "argv", [*argv, "--require-cold-and-restart", "--process-evidence", str(evidence)])
    assert startup_trace.main() == expected
    acceptance = capsys.readouterr()
    assert acceptance.out == descriptive.out
    if error:
        assert error in acceptance.err
    else:
        assert not acceptance.err


@pytest.mark.parametrize(
    ("session", "pid", "created_offset", "equal_times", "alternative", "reason"),
    [
        ("boot-a", 43, 300_000_000, False, False, ""),
        ("boot-a", 43, 50_900_000, False, False, "odstęp FILETIME 50900000 taktów"),
        ("boot-a", 43, 50_900_000, True, False, "cold process_start → driving_ready 6090 ms"),
        ("boot-a", 43, 60_890_000, False, False, "restart przed cold driving_ready"),
        ("boot-a", 43, 60_890_001, False, False, "restart shortcut_start przed cold driving_ready"),
        ("boot-a", 43, 60_899_999, False, False, "restart shortcut_start przed cold driving_ready"),
        ("boot-a", 43, 60_900_000, False, False, "restart shortcut_start przed cold driving_ready"),
        ("boot-b", 43, 300_000_000, False, False, "różne sesje Windows"),
        ("boot-a", 43, -300_000_000, False, False, "restart ma wcześniejszy FILETIME"),
        ("boot-a", 43, 0, False, False, "identyczny FILETIME"),
        ("boot-a", 42, 0, False, False, "wspólna tożsamość"),
        ("boot-b", 43, 300_000_000, True, False, "różne sesje Windows"),
        (None, None, None, False, False, ""),
        ("boot-a", None, None, False, False, "brak dowodu procesu dla run_id: 'restart-01'"),
        ("boot-a", None, None, False, True, ""),
        ("boot-b", 43, 300_000_000, False, True, ""),
        ("boot-a", 43, 50_900_000, False, True, ""),
    ],
)
def test_cli_acceptance_checks_process_session_and_order(
    tmp_path, monkeypatch, capsys, session, pid, created_offset, equal_times, alternative, reason
):
    with TRACE.open(newline="", encoding="utf-8") as stream:
        rows = list(csv.reader(stream))
    cold = [row for row in rows if row[0] == "cold-01"]
    restart = [row for row in rows if row[0] == "restart-01"]
    if equal_times:
        restart = [["restart-01", "restart", event, time] for _, _, event, time in cold]
    trace = tmp_path / "startup.csv"
    with trace.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(startup_trace.HEADER)
        writer.writerows(cold + restart)
        if alternative:
            writer.writerows(["restart-alt", *row[1:]] for row in restart)

    pair_args = ["--require-cold-and-restart"]
    if session is not None:
        created = 134_411_040_000_000_000
        evidence = tmp_path / "processes.csv"
        with evidence.open("w", newline="", encoding="utf-8") as stream:
            writer = csv.writer(stream)
            writer.writerow(startup_trace.PROCESS_HEADER)
            writer.writerow(("cold-01", "boot-a", 42, created))
            if created_offset is not None:
                writer.writerow(("restart-01", session, pid, created + created_offset))
            if alternative:
                # PID może zostać ponownie użyty w prawidłowej parze.
                writer.writerow(("restart-alt", "boot-a", 42, created + 110_900_000))
        pair_args.extend(["--process-evidence", str(evidence)])

    argv = ["startup_trace.py", str(trace)]
    monkeypatch.setattr(sys, "argv", argv)
    assert startup_trace.main() == 0
    analysis = capsys.readouterr()
    assert not analysis.err
    runs = json.loads(analysis.out)
    expected_ids = ["cold-01", "restart-01", "restart-alt"] if alternative else ["cold-01", "restart-01"]
    assert [run["run_id"] for run in runs] == expected_ids
    assert all(run["status"] == "COMPLETE" for run in runs)

    monkeypatch.setattr(sys, "argv", [*argv, *pair_args])
    code = startup_trace.main()
    acceptance = capsys.readouterr()
    assert acceptance.out == analysis.out
    assert code == (2 if reason else 0)
    if reason:
        assert acceptance.err.startswith("INCOMPLETE:")
        assert reason in acceptance.err
        assert "'cold-01'" in acceptance.err
        assert "'restart-01'" in acceptance.err
    else:
        assert not acceptance.err


@pytest.mark.parametrize(
    ("evidence_rows", "missing_ids"),
    [
        ("restart-01,boot-a,43,134411040050900000\n", "'cold-01'"),
        ("", "'cold-01', 'restart-01'"),
    ],
)
def test_cli_acceptance_rejects_missing_process_evidence(tmp_path, monkeypatch, capsys, evidence_rows, missing_ids):
    header, *rows = TRACE.read_text(encoding="utf-8").splitlines()
    trace = tmp_path / "startup.csv"
    selected_rows = [row for row in rows if row.startswith(("cold-01,", "restart-01,"))]
    trace.write_text("\n".join([header, *selected_rows, ""]), encoding="utf-8")
    evidence = tmp_path / "processes.csv"
    evidence.write_text(",".join(startup_trace.PROCESS_HEADER) + "\n" + evidence_rows, encoding="utf-8")
    argv = ["startup_trace.py", str(trace), "--require-cold-and-restart"]

    monkeypatch.setattr(sys, "argv", argv)
    assert startup_trace.main() == 0
    historical = capsys.readouterr()
    assert not historical.err
    assert [run["status"] for run in json.loads(historical.out)] == ["COMPLETE", "COMPLETE"]

    monkeypatch.setattr(sys, "argv", [*argv, "--process-evidence", str(evidence)])
    assert startup_trace.main() == 2
    acceptance = capsys.readouterr()
    assert acceptance.out == historical.out
    assert acceptance.err.startswith("INCOMPLETE:")
    assert f"brak dowodu procesu dla run_id: {missing_ids})" in acceptance.err


@pytest.mark.parametrize(
    ("restart_process_ms", "shortcut_delta_ticks", "alternative", "expected_code"),
    [
        (85, 4_150_000, False, 0),
        (1500, -10_000_000, False, 2),
        (85, -20_001, False, 2),
        (85, -20_000, False, 2),
        (85, -19_999, False, 0),
        (1500, -10_000_000, True, 0),
    ],
)
def test_cli_acceptance_checks_restart_shortcut(
    tmp_path, monkeypatch, capsys, restart_process_ms, shortcut_delta_ticks, alternative, expected_code
):
    header, *rows = TRACE.read_text(encoding="utf-8").splitlines()
    cold = [row for row in rows if row.startswith("cold-01,")]
    restart = [row for row in rows if row.startswith("restart-01,")]
    restart = [row.replace(",process_start,85", f",process_start,{restart_process_ms}") for row in restart]
    trace = tmp_path / "startup.csv"
    evidence = tmp_path / "processes.csv"
    created = 134_411_040_000_000_000
    process_offset = (6090 + restart_process_ms) * 10_000 + shortcut_delta_ticks
    identities = [("cold-01", "boot-a", 42, created), ("restart-01", "boot-a", 43, created + process_offset)]
    expected_ids = ["cold-01", "restart-01"]
    extra = []
    if alternative:
        extra = [row.replace("restart-01", "restart-alt", 1) for row in restart]
        identities.append(("restart-alt", "boot-a", 44, created + 80_000_000))
        expected_ids.append("restart-alt")
    trace.write_text("\n".join([header, *cold, *restart, *extra, ""]), encoding="utf-8")
    with evidence.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(startup_trace.PROCESS_HEADER)
        writer.writerows(identities)

    argv = ["startup_trace.py", str(trace), "--require-cold-and-restart"]
    monkeypatch.setattr(sys, "argv", argv)
    assert startup_trace.main() == 0
    historical = capsys.readouterr()
    assert not historical.err
    assert [(run["run_id"], run["status"]) for run in json.loads(historical.out)] == [
        (run_id, "COMPLETE") for run_id in expected_ids
    ]

    monkeypatch.setattr(sys, "argv", [*argv, "--process-evidence", str(evidence)])
    assert startup_trace.main() == expected_code
    acceptance = capsys.readouterr()
    assert acceptance.out == historical.out
    if expected_code == 2:
        assert "cold 'cold-01', restart 'restart-01'" in acceptance.err
        assert f"odstęp FILETIME {process_offset} taktów" in acceptance.err
        assert "cold process_start → driving_ready 6090 ms" in acceptance.err
        assert f"restart shortcut_start → process_start {restart_process_ms} ms" in acceptance.err
        assert f"wyliczony skrót {60_900_000 + shortcut_delta_ticks} taktów" in acceptance.err
    else:
        assert not acceptance.err
