r"""Weryfikacja offline 3 kafli partii 027 przez schema.decode + SHA-256 vs manifest.

Uruchomienie (cwd = worktree partii):
  cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-eksport2-027-s25\verify_decode.py
"""
import hashlib
import json
import sys
from pathlib import Path

ROOT = Path(r"C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport2-027-s25")
sys.path[:0] = [
    str(ROOT / "tools" / "worldgen" / "ktl"),
    r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25\deps",
]
import schema  # noqa: E402

OUT = Path(r"F:\kamion-archiwum\ktl-podlasie")
TILES = ["podlaskie-100-125", "podlaskie-101-089", "podlaskie-101-067"]  # ziarno 20261219+27
EXPECTED_SECTIONS = {1, 2, 3, 4, 5, 7}


def main():
    manifest = json.loads((OUT / "manifest.json").read_text(encoding="utf-8"))
    print(f"manifest schema={manifest.get('schema')} generator={manifest.get('generator')} "
          f"library={manifest.get('library')} library_sha256={manifest.get('library_sha256')}")
    lib = hashlib.sha256(b"ktl-library-1").hexdigest()
    print(f"library_digest(ktl-library-1)={lib} match={lib == manifest.get('library_sha256')}")
    ok = True
    for tile in TILES:
        path = OUT / f"{tile}.ktl"
        blob = path.read_bytes()
        header, sections = schema.decode(blob)  # rzuci przy CRC/zakresie/rozmiarze
        sha = hashlib.sha256(blob).hexdigest()
        entry = manifest["tiles"].get(tile, {})
        sha_match = entry.get("sha256") == sha
        bytes_match = entry.get("bytes") == len(blob)
        sec_ok = set(sections) == EXPECTED_SECTIONS
        ok &= sha_match and bytes_match and sec_ok
        print(f"{tile}: {len(blob)} B sha256={sha}")
        print(f"  header: generator={header.generator_version} library={header.library_version} "
              f"grid_id={header.grid_id} base_evrf_cm={header.base_evrf_cm}")
        print(f"  sections: { {k: {'version': v[0], 'records': v[1], 'raw_bytes': len(v[2])} for k, v in sorted(sections.items())} }")
        print(f"  sections=={{1,2,3,4,5,7}}: {sec_ok}  sha256==manifest: {sha_match}  bytes==manifest: {bytes_match}")
    print("VERIFY:", "OK" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    raise SystemExit(main())
