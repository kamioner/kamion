import pytest

from tools.refs.wave13_elewacje import balance


def test_errata_and_shared_frames(tmp_path):
    path = tmp_path / "manifest.csv"
    path.write_text(
        "id;zdjęcie_id;status\n"
        "M53-010;a;OK\nM53-035;b;OK-POŚREDNIE\n"
        "M53-011;a;OK\nM53-011;a;OK\nM53-012;a;OK-POŚREDNIE\n"
        "M53-029;c;OK-POŚREDNIE\nM53-030;d;ODRZUCONY\n"
        "M53-031;e;\nM53-032;f;UNVERIFIED\nM53-033;;OK\nM51-001;g;OK\n",
        encoding="utf-8-sig",
    )
    result = balance(path)
    assert set(result["errata_excluded"]) == {"M53-010", "M53-035"}
    assert result["accepted_ids"] == 3
    assert result["shared_frames"] == [["M53-011", "M53-012"]]
    assert result["unique_frames"] == 2
    assert result["missing"] == 28
    assert not result["reached"]


def test_explicit_decisions_only(tmp_path):
    path = tmp_path / "manifest.csv"
    path.write_text("id;zdjęcie_id\nM53-001;a\nM53-002;b\nM53-003;c\n", encoding="utf8")
    decisions = tmp_path / "decisions.csv"
    decisions.write_text("id;status\nM53-002;OK\nM53-001;ODRZUCONY\n", encoding="utf8")
    assert balance(path)["unique_frames"] == 0
    assert balance(path, decisions)["unique_frames"] == 1


@pytest.mark.parametrize("count,missing,reached", [(29, 1, False), (30, 0, True), (31, 0, True)])
def test_target(tmp_path, count, missing, reached):
    path = tmp_path / "manifest.csv"
    path.write_text(
        "id;zdjęcie_id;status\n"
        + "".join(f"M53-{100+i};frame-{i};OK\n" for i in range(count)),
        encoding="utf8",
    )
    result = balance(path)
    assert result["unique_frames"] == count
    assert result["missing"] == missing
    assert result["reached"] is reached
