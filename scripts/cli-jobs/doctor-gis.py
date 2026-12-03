"""Probe the GIS runtime without loading project configuration or world data."""

from importlib import import_module
from pathlib import Path


def main() -> None:
    if Path.cwd().resolve() != Path(__file__).resolve().parents[2]:
        print("doctor-gis:cwd")
        return

    for package in ("rasterio", "osmium"):
        try:
            import_module(package)
        except Exception:
            print(f"doctor-gis:{package}")
            return

    print("doctor-gis:ok")


if __name__ == "__main__":
    main()
