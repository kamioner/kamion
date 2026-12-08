#!/usr/bin/env python3
"""Generuje docs/adr/README.md (indeks ADR) i drukuje audyt na stdout.

Uruchomienie z katalogu glownego repo:
    uv run --no-project python tools/docs/adr_index.py
    uv run --no-project python tools/docs/adr_index.py --check  # audyt i kontrola aktualności

Bez zaleznosci ( sama biblioteka standardowa ). Indeks: numer, tytul, status,
data, link. Audyt: duplikaty numerow, brakujace rodziny numerow, rodziny
bez dokumentu bazowego, ADR bez statusu,
odwolania "ADR NNNN" (md/py/cs/ps1) wskazujace nieistniejace ADR-y.
"""

import os
import re
import sys
from collections import Counter, defaultdict
from datetime import datetime
from itertools import islice

REPO_ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
ADR_DIR = os.path.join(REPO_ROOT, "docs", "adr")
OUT_FILE = os.path.join(ADR_DIR, "README.md")

REF_EXTENSIONS = (".md", ".py", ".cs", ".ps1")
NUMBER_RE = re.compile(r"^(\d{4}[a-z]?)-")
REF_RE = re.compile(r"\bADR[ \-]?(\d{4}[a-z]?)\b")
ISO_DATE = r"\b(20\d{2}-\d{2}-\d{2})\b"
DATE_RE = re.compile(ISO_DATE)
DATE_FIELD_RE = re.compile(
    r"^(?:[-*]\s+)?(?:\*\*)?(?:Data(?: rozpoczęcia)?|Date)(?:\*\*)?\s*[:：]"
    r"(?:\*\*)?\s*" + ISO_DATE,
    re.IGNORECASE,
)
FENCE_RE = re.compile(r"^ {0,3}(`{3,}|~{3,})")
H1_RE = re.compile(r"^#\s+(.*)$")
STATUS_RE = re.compile(
    r"^(?:[-*]\s+)?(?:\*\*)?(?:(?:Data|Date)(?: rozpoczęcia)?:[^.]+\.\s+)?"
    r"(?:status|stan)(?:\s+(?:bieżący|r\d+))?(?:\*\*)?\s*[:：](?:\*\*)?\s*(.+?)\s*$",
    re.IGNORECASE,
)
DATED_STATUS_RE = re.compile(
    r"^Status\s+(do odbioru przez lidera),\s+(\d{2}\.\d{2}\.\d{4})(?=\.?(?:\s|$))",
    re.IGNORECASE,
)
TITLE_PREFIX_RE = re.compile(r"^ADR\s?-?\s*\d{4}[a-z]?\s*[—–:\-]?\s*", re.IGNORECASE)


def parse_adr(path):
    number = None
    m = NUMBER_RE.match(os.path.basename(path))
    if m:
        number = m.group(1)
    title = ""
    status = None
    date = None
    status_date = None
    in_header = True
    fence = None
    with open(path, encoding="utf-8-sig") as f:
        head = list(islice(f, 15))
    for index, line in enumerate(head):
        marker = FENCE_RE.match(line)
        if fence:
            if marker and marker.group(1).startswith(fence) and not line[marker.end():].strip():
                fence = None
            continue
        if marker:
            fence = marker.group(1)
            continue
        if line.startswith(("    ", "\t")):
            continue
        line = line.strip()
        if not title:
            h = H1_RE.match(line)
            if h:
                title = TITLE_PREFIX_RE.sub("", h.group(1)).strip()
                # The dated declaration is the first nonblank line after the title.
                declaration = next((entry.strip() for entry in head[index + 1:] if entry.strip()), "")
                dated_status = DATED_STATUS_RE.match(declaration)
                if dated_status:
                    status, declared_date = dated_status.groups()
                    try:
                        date = datetime.strptime(declared_date, "%d.%m.%Y").date().isoformat()
                    except ValueError:
                        date = None
                    break
        if re.match(r"^#{2,6}\s", line):
            in_header = False
        if in_header and date is None:
            declared_date = DATE_FIELD_RE.match(line)
            if declared_date:
                date = declared_date.group(1)
        if status is None:
            s = STATUS_RE.match(line)
            if s:
                status = s.group(1)
                declared_date = DATE_RE.search(status)
                if not declared_date and status.endswith(",") and index + 1 < len(head):
                    # Some older status declarations wrap immediately before the date.
                    declared_date = DATE_RE.match(head[index + 1].lstrip(" "))
                if declared_date:
                    status_date = declared_date.group(1)
    if not title:
        title = os.path.basename(path)
    return {
        "number": number,
        "file": os.path.basename(path),
        "title": title,
        "status": status,
        "date": date or status_date or "—",
    }


def collect_adrs():
    adrs = []
    for name in sorted(os.listdir(ADR_DIR)):
        if name.endswith(".md") and name != "README.md":
            adrs.append(parse_adr(os.path.join(ADR_DIR, name)))
    return adrs


def numbering(adrs):
    counts = Counter(a["number"] for a in adrs if a["number"])
    dupes = sorted(number for number, count in counts.items() if count > 1)
    families = {number[:4] for number in counts}
    suffix_only = sorted(families.difference(counts))
    span = "—"
    gaps = []
    if families:
        first, last = min(families), max(families)
        span = f"{first}–{last}"
        gaps = [
            f"{n:04d}"
            for n in range(int(first), int(last) + 1)
            if f"{n:04d}" not in families
        ]
    return dupes, gaps, suffix_only, span


def audit(adrs):
    dupes, gaps, suffix_only, _ = numbering(adrs)
    existing = {a["number"] for a in adrs}
    no_status = [a for a in adrs if a["status"] is None]

    dangling = defaultdict(set)
    skip = {".git", ".claude", "Library", "Data", "_Generated", ".venv", "node_modules", "artifacts", "Temp", "obj", "bin"}
    for dirpath, dirnames, filenames in os.walk(REPO_ROOT):
        dirnames[:] = [d for d in dirnames if d not in skip]
        for fn in filenames:
            if not fn.lower().endswith(REF_EXTENSIONS):
                continue
            p = os.path.join(dirpath, fn)
            rel = os.path.relpath(p, REPO_ROOT)
            try:
                with open(p, encoding="utf-8", errors="replace") as f:
                    text = f.read()
            except OSError:
                continue
            for m in REF_RE.finditer(text):
                n = m.group(1)
                if n not in existing:
                    dangling[n].add(rel)
    return dupes, gaps, suffix_only, no_status, dict(dangling)


def esc(text):
    return re.sub(r"(?<!\\)\|", r"\\|", text)


def render_readme(adrs):
    dupes, gaps, suffix_only, span = numbering(adrs)
    drafts = sum(a["number"] is None for a in adrs)
    lines = [
        "# Indeks ADR",
        "",
        "Automatycznie generowany przez `tools/docs/adr_index.py` — nie edytuj ręcznie.",
        "Uruchom `uv run --no-project python tools/docs/adr_index.py` z katalogu głównego repo.",
        "Opcja `--check` sprawdza aktualność indeksu i wyświetla audyt.",
        "",
        f"Liczba dokumentów ADR: **{len(adrs)}**. Zakres numerów: **{span}**. Szkice bez numeru: **{drafts}**.",
        f"Brakujące rodziny numerów w zakresie: **{len(gaps)}**. Powtórzone numery: **{', '.join(dupes) or 'brak'}**.",
        f"Rodziny z dokumentami tylko z sufiksem ({len(suffix_only)}): **{', '.join(suffix_only) or 'brak'}**.",
        "Kolumna Status przytacza deklaracje z dokumentów źródłowych.",
        "",
        "| Numer | Tytuł | Status | Data | Link |",
        "|---|---|---|---|---|",
    ]
    for a in adrs:
        status = a["status"] if a["status"] else "⚠ brak statusu"
        lines.append(
            "| {n} | {t} | {s} | {d} | [{f}]({f}) |".format(
                n=a["number"] or "DRAFT",
                t=esc(a["title"]),
                s=esc(status),
                d=a["date"],
                f=a["file"],
            )
        )
    lines.append("")
    return "\n".join(lines)


def main():
    check_only = "--check" in sys.argv
    adrs = collect_adrs()
    dupes, gaps, suffix_only, no_status, dangling = audit(adrs)

    print(f"ADR: {len(adrs)} plików")
    print(f"Duplikaty numerów: {dupes if dupes else 'brak'}")
    print(f"Brakujące rodziny numerów ({len(gaps)}): {', '.join(gaps) or 'brak'}")
    print(f"Rodziny z dokumentami tylko z sufiksem ({len(suffix_only)}): {', '.join(suffix_only) or 'brak'}")
    print(f"ADR bez statusu ({len(no_status)}):")
    for a in no_status:
        print(f"  - {a['file']}")
    print(f"Odwołania ADR NNNN do nieistniejących ADR ({len(dangling)}):")
    for n in sorted(dangling):
        for rel in sorted(dangling[n]):
            print(f"  - ADR {n}: {rel}")

    expected = render_readme(adrs)
    if check_only:
        try:
            with open(OUT_FILE, encoding="utf-8") as f:
                if f.read() == expected:
                    print("Indeks ADR jest aktualny.")
                    return 0
        except FileNotFoundError:
            pass
        print("Indeks ADR wymaga ponownego wygenerowania.", file=sys.stderr)
        return 1
    else:
        with open(OUT_FILE, "w", encoding="utf-8") as f:
            f.write(expected)
        print(f"Zapisano: {os.path.relpath(OUT_FILE, REPO_ROOT)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
