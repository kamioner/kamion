"""B-234: preserve physical order under a change of coordinate convention."""
import pytest

from tools.worldgen.qa import dk8_service_section as section


@pytest.mark.parametrize("direction", [-1, 1])
def test_axis_reversal_is_not_a_swap(direction):
    def check(screen, service, tree):
        return section.classify(0, direction * screen, direction * service, direction * tree,
                                observer=-direction, target=direction * 40)

    assert check(6, 12, 32) == "OK"
    assert check(12, 6, 32) == "SWAPPED"
    assert check(6, 32, 12) == "SWAPPED"
    assert check(6, 12, 12) == "UNVERIFIED"
    assert check(-6, -12, -32) == "WRONG_SIDE"


def test_ambiguous_intersection():
    n = section.NORTH
    with pytest.raises(ValueError, match="UNVERIFIED"):
        section.crossing([(777400, n-1), (777410, n+1), (777420, n-1)])


def test_local_section(tmp_path, monkeypatch):
    tif = section.Path(section.read(section.REGION / "ortho.json")["file"])
    if not all(p.exists() for p in (tif, tif.parent / "world/instances_1_3.json",
                                    section.Path("Data/raw/osm/podlaskie-261108.osm.pbf"))):
        pytest.skip("B-234 local GIS inputs unavailable")
    monkeypatch.setattr(section, "OUT", tmp_path)
    section.main()
    result = section.read(tmp_path / "section.json")
    assert result["status"] == "OK"
    assert result["photo_pose"] == "UNVERIFIED"
    assert result["west_from_main_m"][:3] == pytest.approx([0, 6.196, 11.670], abs=.001)
    assert (tmp_path / "plan.png").is_file()
