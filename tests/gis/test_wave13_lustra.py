"""Offline regression tests for the R46 source index."""
import pytest

from tools.refs.wave13_lustra import build_index


def test_versions_and_devices(tmp_path):
    path = tmp_path / "manifest.csv"
    path.write_text(
        "id;element;przepis;wersja_przepisu;uwagi\n"
        "A;CMS klasy IV;R46;Rev.6;\n"
        "B;Kamera-monitor klasy II;R46;Rev.6;\n"
        "C;Lusterko klasy IV;Regulamin EKG ONZ nr 46;Rev.5;CMS\n"
        'D;Pole widzenia klasy II;R46;Rev.5;"CMS; kl. IV"\n'
        "E;R46;GSR2;Rev.6;\n"
        "F;Lusterka klasy VI;R46;Rev.5;\n"
        "G;Lusterka klasy IV;R460;Rev.6;\n",
        encoding="utf-8-sig",
    )
    assert build_index(path) == {
        "versions": {
            "Rev.6": {"CMS": ["A", "B"]},
            "Rev.5": {"MIRROR_IV": ["C"], "MIRROR_II": ["D"], "OTHER": ["F"]},
        },
        "unverified": [],
    }


@pytest.mark.parametrize("version", ["", "  ", "-", "UNVERIFIED"])
def test_missing_version_preserves_id(tmp_path, version):
    path = tmp_path / "manifest.csv"
    path.write_text(
        "id;element;przepis;wersja_przepisu;uwagi\n"
        f"007;Lusterko kl. IV;R46;{version};Rev.6\n",
        encoding="utf-8",
    )
    assert build_index(path) == {
        "versions": {},
        "unverified": [{"id": "007", "device": "MIRROR_IV", "status": "UNVERIFIED"}],
    }
