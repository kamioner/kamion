import os
import re
from pathlib import Path
from collections import Counter

ROOT = Path.cwd()
PROJ = ROOT / "game" / "Assets" / "_Project"
GAMEPLAY = PROJ / "Gameplay"

all_cs = list(PROJ.rglob("*.cs"))
print(f"Total .cs in _Project: {len(all_cs)}")

# Read all non-test .cs contents keyed by path
non_test_texts = {}
test_texts = {}
for p in all_cs:
    rel = p.relative_to(PROJ).as_posix()
    txt = p.read_text(encoding="utf-8", errors="ignore")
    if rel.startswith("Tests/"):
        test_texts[rel] = txt
    else:
        non_test_texts[rel] = txt

# Also check root Gameplay .cs files
gameplay_root_cs = sorted(GAMEPLAY.glob("*.cs"))
print(f"Gameplay root .cs: {len(gameplay_root_cs)}")

# Count references to each class name (stem) across non-test code and test code
# Build word index for speed
def word_to_files(texts):
    idx = {}
    pat = re.compile(r"\b[A-Z][A-Za-z0-9_]{2,}\b")
    for rel, txt in texts.items():
        for w in set(pat.findall(txt)):
            idx.setdefault(w, set()).add(rel)
    return idx

nt_idx = word_to_files(non_test_texts)
t_idx = word_to_files(test_texts)

# Also check asmdefs and unity scenes/prefabs? Check .unity and .prefab too just in case
orphan_non_test = []
only_self = []
referenced_in_gameplay_only = []
referenced_outside_gameplay = []
lines_total = 0
orphan_lines = 0
mono_count = 0
so_count = 0
static_class_count = 0
prefixes = Counter()

for p in gameplay_root_cs:
    rel = p.relative_to(PROJ).as_posix()
    txt = non_test_texts[rel]
    nlines = txt.count("\n") + 1
    lines_total += nlines
    stem = p.stem

    # Prefix before second capital letter
    m = re.match(r"^([A-Z][a-z]+)", stem)
    prefixes[m.group(1) if m else stem[:8]] += 1

    if re.search(r":\s*MonoBehaviour\b", txt):
        mono_count += 1
    if re.search(r":\s*ScriptableObject\b", txt):
        so_count += 1
    if re.search(r"\bstatic\s+class\b", txt):
        static_class_count += 1

    # Check declared public type names (class/struct/enum/interface)
    types = set(re.findall(r"\b(?:class|struct|enum|interface|record)\s+([A-Z][A-Za-z0-9_]*)\b", txt))
    if not types:
        types = {stem}

    other_nt = set()
    any_t = set()
    for t in types:
        other_nt |= (nt_idx.get(t, set()) - {rel})
        any_t |= t_idx.get(t, set())

    if not other_nt:
        orphan_non_test.append((stem, nlines, len(any_t)))
        orphan_lines += nlines
    else:
        outside = [r for r in other_nt if not r.startswith("Gameplay/")]
        if outside:
            referenced_outside_gameplay.append((stem, nlines, len(outside)))
        else:
            referenced_in_gameplay_only.append((stem, nlines, len(other_nt)))

print(f"Gameplay root total lines: {lines_total}")
print(f"  MonoBehaviour: {mono_count}, ScriptableObject: {so_count}, static class: {static_class_count}")
print(f"  NO reference in any other non-test .cs (orphans): {len(orphan_non_test)} files ({orphan_lines} lines)")
print(f"    of which referenced in Tests/: {sum(1 for _, _, tc in orphan_non_test if tc > 0)}")
print(f"    of which NOT even in Tests/: {sum(1 for _, _, tc in orphan_non_test if tc == 0)}")
print(f"  Referenced ONLY by other Gameplay/ files: {len(referenced_in_gameplay_only)}")
print(f"  Referenced OUTSIDE Gameplay/ (UI/World/Core/Editor/...): {len(referenced_outside_gameplay)}")
print("\nTop 25 filename prefixes in Gameplay root:")
for k, v in prefixes.most_common(25):
    print(f"  {k:20s}: {v}")

print("\nSample referenced outside Gameplay (first 25):")
for stem, nl, cnt in referenced_outside_gameplay[:25]:
    print(f"  {stem:35s} ({nl:4d} lines, {cnt} outside refs)")

print("\nSample orphans NOT referenced outside Tests (first 20):")
for stem, nl, tc in orphan_non_test[:20]:
    print(f"  {stem:35s} ({nl:4d} lines, {tc} test files)")

# Check Gameplay .asmdef and Test EditMode count
edit_tests = list((PROJ / "Tests" / "EditMode").glob("*.cs"))
play_tests = list((PROJ / "Tests" / "PlayMode").glob("*.cs"))
print(f"\nTests/EditMode .cs: {len(edit_tests)}, Tests/PlayMode .cs: {len(play_tests)}")
print(f"Total Test .cs in _Project/Tests: {len(test_texts)}")
# Check how many EditMode tests mention a Gameplay root orphan
orphan_stems = {s for s, _, _ in orphan_non_test}
test_with_orphan = 0
for rel, txt in test_texts.items():
    if any(w in orphan_stems for w in re.findall(r"\b[A-Z][A-Za-z0-9_]{2,}\b", txt)):
        test_with_orphan += 1
print(f"Test files referencing at least one Gameplay-root orphan: {test_with_orphan}")
