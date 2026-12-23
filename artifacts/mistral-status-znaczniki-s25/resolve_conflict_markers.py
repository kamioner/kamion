#!/usr/bin/env python3
"""Resolve stale git conflict markers in STATUS.md without losing content.

Rules (per task mistral-status-znaczniki-s25):
- remove only the marker lines (<<<<<<< / ======= / >>>>>>>),
- keep the content of BOTH sides, in order (HEAD side first),
- repeated identical entries are kept once (exact duplicate non-blank
  lines inside the conflict block collapse to their first occurrence),
- consecutive blank lines inside a resolved block collapse to one.

Writes proof artifacts next to this script:
- region-<start>.before.txt / region-<start>.after.txt  (raw block content)
- proof.json / proof.md                                  (line accounting)
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent.parent  # worktree root
STATUS = ROOT / "STATUS.md"
OUT = Path(__file__).resolve().parent

RE_START = re.compile(r"^<{7} ")
RE_MID = re.compile(r"^={7}$")
RE_END = re.compile(r"^>{7} ")


def parse_blocks(lines):
    blocks = []
    i = 0
    while i < len(lines):
        if RE_START.match(lines[i]):
            start = i
            mid = end = None
            j = i + 1
            while j < len(lines):
                if mid is None and RE_MID.match(lines[j]):
                    mid = j
                elif mid is not None and RE_END.match(lines[j]):
                    end = j
                    break
                j += 1
            if mid is None or end is None:
                raise SystemExit(f"Unterminated conflict block at line {start + 1}")
            blocks.append((start, mid, end))
            i = end + 1
        else:
            i += 1
    return blocks


def resolve_block(side_a, side_b):
    merged = side_a + side_b
    seen = set()
    out = []
    removed = []
    for ln in merged:
        if ln == "":
            if out and out[-1] == "":
                removed.append(("<blank>", 1))
                continue
            out.append(ln)
            continue
        if ln in seen:
            removed.append((ln, 1))
            continue
        seen.add(ln)
        out.append(ln)
    while out and out[0] == "":
        out.pop(0)
        removed.append(("<blank-lead>", 1))
    while out and out[-1] == "":
        out.pop()
        removed.append(("<blank-trail>", 1))
    return out, removed


def main():
    text = STATUS.read_text(encoding="utf-8")
    lines = text.split("\n")
    blocks = parse_blocks(lines)
    if not blocks:
        print("no conflict markers found")
        return 0

    proof = {"file": "STATUS.md", "blocks": [], "ok": True}
    new_lines = []
    cursor = 0
    for (s, m, e) in blocks:
        label_start = lines[s].strip()
        label_end = lines[e].strip()
        side_a = lines[s + 1 : m]
        side_b = lines[m + 1 : e]
        resolved, removed = resolve_block(side_a, side_b)
        before = side_a + side_b
        after = resolved

        before_set = {}
        for ln in before:
            before_set[ln] = before_set.get(ln, 0) + 1
        after_set = {}
        for ln in after:
            after_set[ln] = after_set.get(ln, 0) + 1
        missing = [ln for ln in before_set if ln not in after_set]
        if missing:
            proof["ok"] = False
        dup_removed = [
            {"line": ln, "count_before": c, "count_after": after_set.get(ln, 0)}
            for ln, c in before_set.items()
            if ln != "" and after_set.get(ln, 0) < c
        ]

        (OUT / f"region-{s + 1}.before.txt").write_text(
            "\n".join(lines[s : e + 1]) + "\n", encoding="utf-8"
        )
        (OUT / f"region-{s + 1}.after.txt").write_text(
            "\n".join(resolved) + "\n", encoding="utf-8"
        )

        proof["blocks"].append(
            {
                "start_line": s + 1,
                "mid_line": m + 1,
                "end_line": e + 1,
                "label_start": label_start,
                "label_end": label_end,
                "side_a_lines": len(side_a),
                "side_b_lines": len(side_b),
                "resolved_lines": len(after),
                "unique_lines_before": len(before_set),
                "unique_lines_after": len(after_set),
                "missing_unique_lines": missing,
                "duplicates_collapsed": dup_removed,
                "blank_collapses": sum(1 for ln, _ in removed if ln.startswith("<blank")),
            }
        )

        new_lines.extend(lines[cursor:s])
        new_lines.extend(resolved)
        cursor = e + 1
    new_lines.extend(lines[cursor:])

    old_unique = set(lines)
    new_unique = set(new_lines)
    marker_lines = {l for l in old_unique if RE_START.match(l) or RE_MID.match(l) or RE_END.match(l)}
    lost = sorted(l for l in (old_unique - marker_lines) if l not in new_unique)
    proof["global_lost_unique_lines"] = lost
    if lost:
        proof["ok"] = False

    STATUS.write_text("\n".join(new_lines), encoding="utf-8")
    (OUT / "proof.json").write_text(
        json.dumps(proof, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )

    md = ["# Dowod rozwiazania znacznikow konfliktu (STATUS.md)", ""]
    for b in proof["blocks"]:
        md.append(
            f"## Blok linie {b['start_line']}-{b['end_line']} "
            f"(`{b['label_start']}` vs `{b['label_end']}`)"
        )
        md.append("")
        md.append(f"- strona A: {b['side_a_lines']} linii, strona B: {b['side_b_lines']} linii, po resolucji: {b['resolved_lines']} linii")
        md.append(f"- unikalnych linii przed: {b['unique_lines_before']}, po: {b['unique_lines_after']}, zaginionych: {len(b['missing_unique_lines'])}")
        if b["duplicates_collapsed"]:
            md.append("- zduplikowane wpisy pozostawione raz:")
            for d in b["duplicates_collapsed"]:
                md.append(f"  - `{d['line'][:160]}` (bylo {d['count_before']}, jest {d['count_after']})")
        md.append("")
    md.append(f"Globalnie zaginionych unikalnych linii (poza markerami): **{len(proof['global_lost_unique_lines'])}**")
    md.append(f"Werdykt: {'OK' if proof['ok'] else 'FAIL'}")
    (OUT / "proof.md").write_text("\n".join(md) + "\n", encoding="utf-8")

    print(f"resolved {len(blocks)} blocks; ok={proof['ok']}; lost_unique={len(proof['global_lost_unique_lines'])}")
    for b in proof["blocks"]:
        print(f"  block {b['start_line']}-{b['end_line']}: A={b['side_a_lines']} B={b['side_b_lines']} -> {b['resolved_lines']} lines, missing={len(b['missing_unique_lines'])}")
    return 0 if proof["ok"] else 1


if __name__ == "__main__":
    sys.exit(main())
