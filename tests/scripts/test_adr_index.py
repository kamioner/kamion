import sys
from pathlib import Path

import pytest

from tools.docs import adr_index


@pytest.mark.parametrize(
    ("body", "status", "date"),
    [
        (
            "Status do odbioru przez lidera, 02.12.2026. Powiązane decyzje.\n\n"
            "Otwarcie potwierdzono 20.10.2026 (2026-10-20).",
            "do odbioru przez lidera",
            "2026-12-02",
        ),
        ("Status do odbioru przez lidera, 31.02.2026.", "do odbioru przez lidera", "—"),
        ("**Status:** Accepted, 2026-11-09", "Accepted, 2026-11-09", "2026-11-09"),
        ("Data: 2026-11-09\nStatus: Accepted", "Accepted", "2026-11-09"),
        ("**Date**: 2026-11-09. Decision: accepted.", None, "2026-11-09"),
        ("Data rozpoczęcia: 2026-11-09. Status: Proposed", "Proposed", "2026-11-09"),
        ("Status: Proposed (world-builder),\n2026-11-09. Kontekst.", "Proposed (world-builder),", "2026-11-09"),
        ("~~~markdown\nData: 2023-09-03\n~~~\nStatus: Proposed", "Proposed", "—"),
        ("## Źródła\nData: 2023-09-03", None, "—"),
        (
            "## Kontekst\n\nStatus do odbioru przez lidera, 20.10.2026.",
            None,
            "—",
        ),
        ("Otwarcie potwierdzono 20.10.2026.", None, "—"),
    ],
)
def test_parse_adr_status_and_date(tmp_path, body, status, date):
    path = tmp_path / "0001-decyzja.md"
    path.write_text(f"# ADR 0001 — Decyzja\n\n{body}\n", encoding="utf-8")

    adr = adr_index.parse_adr(path)

    assert (adr["status"], adr["date"]) == (status, date)


@pytest.mark.parametrize("position", ["original", "before_metadata", "in_section"])
@pytest.mark.parametrize("declared_date", [None, "2026-12-02"])
def test_b057_date_ignores_photo_credit(tmp_path, position, declared_date):
    source = Path(adr_index.ADR_DIR) / "DRAFT-b057-obrobka-i-podjazd-bram.md"
    title, body = source.read_text(encoding="utf-8").split("\n\n", 1)
    if position != "original":
        body, credit = body.rstrip().rsplit("\n\n", 1)
    metadata = f"Data: {declared_date}\n\n" if declared_date else ""
    if position == "before_metadata":
        metadata = f"> {credit}\n\n{metadata}"
    if position == "in_section":
        body += f"\n\n## Źródła\n\n> {credit}"
    path = tmp_path / source.name
    path.write_text(f"{title}\n\n{metadata}{body}\n", encoding="utf-8")

    assert adr_index.parse_adr(path)["date"] == (declared_date or "—")


@pytest.mark.parametrize(
    ("files", "gaps", "gap_count", "duplicates"),
    [
        (("0001-a", "0002b-b", "0003-c"), "brak", 0, "brak"),
        (
            ("0001-a", "0002b-b", "0002b-kopia", "0004-d", "0004a-e"),
            "0003",
            1,
            "['0002b']",
        ),
    ],
)
def test_index_reports_missing_families_separately(
    tmp_path, monkeypatch, capsys, files, gaps, gap_count, duplicates
):
    out = tmp_path / "README.md"
    monkeypatch.setattr(adr_index, "REPO_ROOT", str(tmp_path))
    monkeypatch.setattr(adr_index, "ADR_DIR", str(tmp_path))
    monkeypatch.setattr(adr_index, "OUT_FILE", str(out))
    monkeypatch.setattr(sys, "argv", ["adr_index.py"])

    for name in files:
        (tmp_path / f"{name}.md").write_text(
            f"# {name}\nStatus: Accepted\n", encoding="utf-8"
        )
    (tmp_path / "odwolania.py").write_text(
        "# " + " i ".join(f"ADR {number}" for number in ("0002", "0002b")),
        encoding="utf-8",
    )

    assert adr_index.main() == 0
    stdout = capsys.readouterr().out.splitlines()
    assert f"Brakujące rodziny numerów ({gap_count}): {gaps}" in stdout
    assert "Rodziny z dokumentami tylko z sufiksem (1): 0002" in stdout
    assert f"Duplikaty numerów: {duplicates}" in stdout
    assert [line for line in stdout if line.startswith("  - ADR ")] == [
        "  - ADR 0002: odwolania.py"
    ]

    index = out.read_text(encoding="utf-8")
    assert f"Brakujące rodziny numerów w zakresie: **{gap_count}**." in index
    assert "Rodziny z dokumentami tylko z sufiksem (1): **0002**." in index
    assert [line.split("|")[1].strip() for line in index.splitlines() if "| [" in line] == [
        name.split("-")[0] for name in files
    ]

    monkeypatch.setattr(sys, "argv", ["adr_index.py", "--check"])
    assert adr_index.main() == 0
    assert "Indeks ADR jest aktualny." in capsys.readouterr().out


def test_repository_adr_numbers_are_unique():
    duplicates, *_ = adr_index.numbering(adr_index.collect_adrs())
    assert not duplicates, f"Duplicate ADR numbers: {duplicates}"
