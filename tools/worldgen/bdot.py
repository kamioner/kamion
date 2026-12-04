"""Resolve the manifested BDOT10k GPKG package and extract its versioned layers."""

import hashlib
import shutil
import zipfile
from pathlib import Path

import sources


def _extract_members(archive_path: Path, suffixes: tuple[str, ...], out_dir: Path) -> dict[str, Path]:
    extracted = {}
    with archive_path.open("rb") as archive:
        # Hash and extract through the same handle so a path replacement cannot mix versions.
        digest = hashlib.file_digest(archive, "sha256").hexdigest()
        archive.seek(0)
        with zipfile.ZipFile(archive) as zipped:
            members = zipped.infolist()
            for suffix in suffixes:
                member = next((info for info in members if info.filename.endswith(suffix)), None)
                if member is None:
                    continue
                dest = out_dir / f"{digest}-{member.header_offset}" / Path(member.filename).name
                if not dest.is_file():
                    dest.parent.mkdir(parents=True, exist_ok=True)
                    with sources.atomic_output(dest) as tmp, zipped.open(member) as src, tmp.open("wb") as stream:
                        shutil.copyfileobj(src, stream)
                extracted[suffix] = dest
    return extracted


def extract_from_zip(zpath: Path, member_suffix: str, out_dir: Path) -> Path:
    """Extract one layer. Existing callers use StopIteration for an absent member."""
    extracted = _extract_members(zpath, (member_suffix,), out_dir)
    return next(iter(extracted.values()))


def layer_files(teryt: str, layers: tuple[str, ...], *, required: bool) -> dict[str, Path]:
    """Read requested layers from one ZIP revision. The ring may omit absent layers or packages."""
    dataset = f"gugik-bdot10k-{teryt}"
    manifest = sources.load_manifest(dataset)
    if not manifest or not manifest["files"]:
        if required:
            raise SystemExit(f"missing package in manifest {dataset}; run ingest.py first")
        return {}
    archive = sources.REPO_ROOT / manifest["files"][0]["local_path"]
    if not required and not archive.is_file():
        return {}

    cache = sources.RAW_ROOT / "gugik" / f"bdot10k-{teryt}" / "gpkg"
    suffixes = tuple(f"__{layer}.gpkg" for layer in layers)
    extracted = _extract_members(archive, suffixes, cache)
    result = {layer: extracted[suffix] for layer, suffix in zip(layers, suffixes) if suffix in extracted}
    if required and len(result) != len(layers):
        missing = ", ".join(layer for layer in layers if layer not in result)
        raise FileNotFoundError(f"{archive}: missing BDOT10k layers: {missing}")
    return result
