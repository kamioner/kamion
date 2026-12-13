import csv

import pytest

from tools.refs.wave13_lampy import validate


def manifest(tmp_path, *rows):
    path = tmp_path / "manifest.csv"
    with path.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.writer(stream, delimiter=";")
        writer.writerow(["id", "kategoria", "wartość", "opis_co_widać"])
        writer.writerows(rows)
    return path


@pytest.mark.parametrize("column", ["wartość", "opis_co_widać"])
@pytest.mark.parametrize("photo,claim", [
    ("P16-201", "zespół 7-komorowy pionowy"),
    ("P16-204", "od zewnątrz: kierunkowskaz, pozycyjne/stop, cofania"),
    ("P16-206", "4 sekcje; GŁADKI  klosz"),
    ("P16-216", "2 zespoły 3-komorowe"),
    ("P16-223", "mały prostokąt, bezbarwny klosz"),
])
def test_one_stale_field(tmp_path, column, photo, claim):
    fields = {"wartość": "brak danych", "opis_co_widać": "UNVERIFIED"}
    fields[column] = claim
    path = manifest(tmp_path, (photo, "zdjęcie", *fields.values()))
    issue, = validate(path)
    assert issue.startswith(f"{photo} / {column}:")


def test_corrected_photos_and_regulation(tmp_path):
    path = manifest(
        tmp_path,
        ("P16-206", "zdjęcie", "klosz z optyką; nie gładki", "klosz nie jest gładki"),
        ("P16-201", "zdjęcie", "koncept", "lampy L"),
        ("P16-218", "zdjęcie", "mały prostokąt", "nad tablicą centralnie"),
        ("P16-206", "przepis", "gładki klosz", "gładki klosz"),
    )
    assert validate(path) == []


def test_custom_errata_scoped_to_photo(tmp_path):
    path = manifest(tmp_path, *[
        (photo, "zdjęcie", "stara teza", "stara teza")
        for photo in ("P16-201", "P16-202")
    ])
    assert validate(path, {"P16-202": ["inna teza", "stara teza"]}) == [
        "P16-202 / wartość: stara teza",
        "P16-202 / opis_co_widać: stara teza",
    ]


def test_missing_column(tmp_path):
    path = tmp_path / "manifest.csv"
    path.write_text("id;kategoria;wartość\n", encoding="utf-8")
    with pytest.raises(ValueError, match="opis_co_widać"):
        validate(path)
