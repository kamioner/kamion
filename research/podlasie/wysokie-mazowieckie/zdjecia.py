"""Resume the Commons selection recorded by tools/refs/open_sources.py."""
import csv
import hashlib
import io
from pathlib import Path
import sys
import time

from PIL import Image
import requests

folder = Path(__file__).resolve().parent
sys.path.insert(0, str(folder.parents[2] / "tools/refs"))
import open_sources as sources


def fetch():
    manifest = folder / "attribution.csv"
    with manifest.open(encoding="utf-8", newline="") as stream:
        rows = list(csv.DictReader(stream))
    session = requests.Session()
    session.headers["User-Agent"] = sources.rc.USER_AGENT
    for row in rows:
        path = folder / row["file"]
        if sources.rc.normalize_license(row["license"]) not in sources.rc.LICENSES:
            raise ValueError(row["license"])
        if path.exists():
            data = path.read_bytes()
        else:
            response = session.get(row["download"], timeout=45)
            if response.status_code == 429:
                print("Retry-After:", response.headers.get("Retry-After"))
                break
            response.raise_for_status()
            data = response.content
            time.sleep(5)
        with Image.open(io.BytesIO(data)) as photo:
            if photo.format != "JPEG":
                raise ValueError(path)
            photo.verify()
        checksum = hashlib.sha256(data).hexdigest()
        if row["sha256"] and row["sha256"] != checksum:
            raise ValueError(f"SHA256: {path}")
        if not path.exists():
            path.write_bytes(data)
        row.update(sha256=checksum, status="LOCAL")
        with manifest.with_suffix(".tmp").open("w", encoding="utf-8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=list(rows[0]), lineterminator="\n")
            writer.writeheader()
            writer.writerows(rows)
        manifest.with_suffix(".tmp").replace(manifest)
    print(sum(r["status"] == "LOCAL" for r in rows), "/", len(rows))
    return any(r["status"] != "LOCAL" for r in rows)


if __name__ == "__main__":
    sys.exit(fetch())
