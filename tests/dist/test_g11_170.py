"""B-170: the packaging date must not change the Windows release."""
from dataclasses import replace
from datetime import date
from zipfile import ZipFile

from test_package_windows import make_build, pw


def test_packaging_date_does_not_change_readme_or_zip(tmp_path):
    plan = pw.plan_package(make_build(tmp_path))

    def package(day):
        out = tmp_path / day.isoformat()
        extra = pw.extras(plan)
        extra[pw.README_NAME] = pw.render_readme(plan, today=day).encode("utf-8-sig")
        pw.write_package(plan, out, extra)
        archive = out / f"{plan.name}.zip"
        with ZipFile(archive) as release:
            readme = release.read(f"{plan.name}/{pw.README_NAME}")
        return readme, archive.read_bytes()

    first, first_zip = package(date(2025, 12, 31))
    second, second_zip = package(date(2026, 1, 1))
    assert {"README": first == second, "ZIP": first_zip == second_zip} == {"README": True, "ZIP": True}


def test_readme_shows_release_version(tmp_path):
    plan = pw.plan_package(make_build(tmp_path))
    assert f"wersja {plan.version}" in pw.render_readme(plan)
    assert "wersja 0.2.0" in pw.render_readme(replace(plan, version="0.2.0"))
