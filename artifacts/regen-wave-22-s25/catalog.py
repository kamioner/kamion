"""Rejestracja scen etapu 4 i polskich tekstów menu Boot."""
from pathlib import Path
from runpy import run_path


if __name__ == "__main__":
    script = Path(__file__).resolve().parents[2] / "scripts/export-region-catalog.py"
    raise SystemExit(run_path(str(script))["main"](["--register-stage", "4"]))

