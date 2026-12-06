#!/usr/bin/env python3
"""Sprawdza zakres, wejścia reimportu i sceny Windows #12. Nie uruchamia Unity."""
from __future__ import annotations

import argparse
import csv
import importlib
import json
import math
import ntpath
import re
import struct
import sys
from pathlib import Path

cbs = importlib.import_module("check-build-scenes")
ROOT = Path(__file__).resolve().parents[1]
# Musi odpowiadać RegionBuildList.FileSchema w Unity.
BUILD_REGIONS_SCHEMA = "truck-sim-pl/build-regions/1"
GLB_HEADER = struct.Struct("<4sIII4s")  # nagłówki kontenera i pierwszej sekcji
GLB_SECTION_HEADER = struct.Struct("<I4s")
# Próg, od którego rzutowanie double na float w importerze daje nieskończoność.
FLOAT32_OVERFLOW = float.fromhex("0x1.ffffffp127")
# Convert.ToDouble używa InvariantCulture, z przecinkiem jako separatorem grup.
INVARIANT_NUMBER = re.compile(r"[+-]?(?:[0-9][0-9,]*(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][+-]?[0-9]+)?")
GLTF_COMPONENT_BYTES = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}
GLTF_ELEMENT_SHAPES = {
    "SCALAR": (1, 1), "VEC2": (2, 1), "VEC3": (3, 1), "VEC4": (4, 1),
    "MAT2": (2, 2), "MAT3": (3, 3), "MAT4": (4, 4),
}
# Required by BUILD-12 even if the build's EditorBuildSettings omitted them.
BOOT_SCENE = "Assets/_Project/Core/Scenes/Boot.unity"
STARTUP_SCENES = (
    BOOT_SCENE,
    "Assets/_Project/World/Scenes/DrivingLab.unity",
)


def tiles(path: str) -> list[str]:
    with (ROOT / path).open(encoding="utf-8-sig", newline="") as stream:
        return [row["tile"] for row in csv.DictReader(stream)]


def region_file(stage: int) -> str:
    return f"Data/build_regions.d67-etap{stage}.json"


def tokens(stage: int) -> list[str]:
    path = region_file(stage)
    data = json.loads((ROOT / path).read_text(encoding="utf-8-sig"))
    schema = data.get("schema") if isinstance(data, dict) else None
    if schema != BUILD_REGIONS_SCHEMA:
        raise ValueError(f"{path}: schema={schema!r}, oczekiwano {BUILD_REGIONS_SCHEMA!r}")
    return data["regions"]


def scope(stage: int) -> dict:
    # Unity łączy -Regions przed -RegionsFile. W etapie 2 taki układ
    # zachowuje kolejność bazową, etap 1, etap 2.
    prefix = tokens(1) if stage == 2 else []
    spec = ",".join(prefix + tokens(stage))
    expected = tiles("artifacts/regen-wave-18-s25/queue-full.csv")
    for number in range(1, stage + 1):
        expected += tiles(f"Data/Plans/d67-etap{number}/queue.csv")
    if len(set(expected)) != len(expected):
        raise ValueError("Powtarzający się kafel w inwentarzu #12.")
    cat = cbs.pw.REGION_CATALOG
    catalog = json.loads(cat.read_text(encoding="utf-8-sig"))
    errors = []
    actual = cbs.pw.resolve_regions(catalog, spec, errors)
    if set(expected) != set(actual):
        errors.append(f"Brak w zakresie: {', '.join(sorted(set(expected) - set(actual))) or '—'}")
        errors.append(f"Poza zakresem: {', '.join(sorted(set(actual) - set(expected))) or '—'}")
    return {"stage": stage, "regionsFile": region_file(stage), "regionsArgument": ",".join(prefix),
            "expectedCount": len(expected), "regionIds": actual, "spec": spec, "errors": errors}


def finite_number(value: object) -> bool:
    return type(value) in (int, float) and -math.inf < value < math.inf


def check_route(path: Path) -> None:
    raw = path.read_text(encoding="utf-8-sig")
    if not raw:
        raise ValueError("pusty plik")
    try:
        route = json.loads(raw)
    except json.JSONDecodeError as exc:
        raise ValueError(f"wadliwy JSON (wiersz {exc.lineno}, kolumna {exc.colno})") from exc
    points = route.get("points_en") if isinstance(route, dict) else None
    if not isinstance(points, list) or len(points) < 2:
        raise ValueError("points_en: oczekiwano co najmniej dwóch punktów")
    for index, point in enumerate(points):
        if not isinstance(point, list) or len(point) != 2 or not all(map(finite_number, point)):
            raise ValueError(f"points_en[{index}]: oczekiwano dwóch skończonych współrzędnych")
    if all(point == points[0] for point in points[1:]):
        raise ValueError("points_en: wszystkie punkty mają te same współrzędne")
    limits = route.get("maxspeed_kmh")
    if not isinstance(limits, list):
        raise ValueError("maxspeed_kmh: oczekiwano listy ograniczeń")
    # Pusta lista oznacza brak limitów. Każda niepusta lista odpowiada punktom 1:1.
    if limits and len(limits) != len(points):
        raise ValueError(
            f"niezgodna liczba limitów i punktów: maxspeed_kmh={len(limits)}, points_en={len(points)}"
        )
    for index, value in enumerate(limits):
        if value is not None and not finite_number(value):
            raise ValueError(f"maxspeed_kmh[{index}]: oczekiwano skończonej liczby lub null")


def reject_json_constant(value: str) -> None:
    raise ValueError(f"niedozwolona stała {value}")


def is_finite_instance_coordinate(value: object) -> bool:
    # MiniJson.Get zwraca null także dla brakującego pola. Num sprowadza null do 0, a bool do 0 lub 1.
    if value is None or isinstance(value, bool):
        return True
    if isinstance(value, str):
        value = value.rstrip("\0").strip(" \t\r\n\v\f")
        if not INVARIANT_NUMBER.fullmatch(value):
            return False
        value = float(value.replace(",", ""))
    return type(value) in (int, float) and -FLOAT32_OVERFLOW < value < FLOAT32_OVERFLOW


def check_instances(path: Path) -> None:
    raw = path.read_text(encoding="utf-8-sig")
    if not raw:
        raise ValueError("pusty plik")
    try:
        document = json.loads(raw, parse_constant=reject_json_constant)
    except json.JSONDecodeError as exc:
        raise ValueError(f"wadliwy JSON (wiersz {exc.lineno}, kolumna {exc.colno})") from exc
    except RecursionError as exc:
        raise ValueError("zbyt głęboko zagnieżdżony JSON") from exc
    if not isinstance(document, dict) or not isinstance(document.get("instances"), list):
        raise ValueError("instances: oczekiwano listy w obiekcie JSON")
    for index, record in enumerate(document["instances"]):
        if not isinstance(record, dict):
            raise ValueError(f"instances[{index}]: oczekiwano obiektu JSON")
        prototype = record.get("p")
        if not isinstance(prototype, str) or not prototype.strip():
            raise ValueError(f"instances[{index}].p: oczekiwano niepustego identyfikatora prototypu")
        for field in ("e", "n", "z", "yaw"):
            if not is_finite_instance_coordinate(record.get(field)):
                raise ValueError(f"instances[{index}].{field}: oczekiwano skończonej liczby po konwersji do float")


def check_glb_accessor_view_indices(accessors: object, view_count: int) -> None:
    if not isinstance(accessors, list):
        return
    for index, accessor in enumerate(accessors):
        if not isinstance(accessor, dict) or "bufferView" not in accessor:
            continue
        view_index = accessor["bufferView"]
        if type(view_index) is not int or not 0 <= view_index < view_count:
            raise ValueError(
                f"accessors[{index}].bufferView={view_index!r}: "
                f"oczekiwano całkowitego indeksu w tablicy bufferViews (liczba widoków: {view_count})"
            )


def check_glb_accessor_ranges(accessors: object, views: list) -> None:
    if not isinstance(accessors, list):
        return
    for index, accessor in enumerate(accessors):
        if not isinstance(accessor, dict) or "bufferView" not in accessor:
            continue
        view_index = accessor["bufferView"]
        view = views[view_index]
        if not isinstance(view, dict) or type(view.get("buffer")) is not int or view["buffer"] != 0:
            continue

        component_type = accessor.get("componentType")
        element_type = accessor.get("type")
        if (type(component_type) is not int or component_type not in GLTF_COMPONENT_BYTES
                or not isinstance(element_type, str) or element_type not in GLTF_ELEMENT_SHAPES):
            raise ValueError(
                f"accessors[{index}] / bufferViews[{view_index}]: "
                f"nieznany rozmiar elementu dla componentType={component_type!r}, type={element_type!r}"
            )
        rows, columns = GLTF_ELEMENT_SHAPES[element_type]
        column_size = rows * GLTF_COMPONENT_BYTES[component_type]
        # Kolumny macierzy zaczynają się na granicy 4 B. Ostatnia może nie mieć dopełnienia.
        column_stride = (column_size + 3) & ~3 if columns > 1 else column_size
        element_size = (columns - 1) * column_stride + column_size
        stride = view.get("byteStride", columns * column_stride)
        count = accessor.get("count")
        accessor_offset = accessor.get("byteOffset", 0)
        if (type(count) is not int or count <= 0 or type(stride) is not int or stride <= 0
                or type(accessor_offset) is not int or accessor_offset < 0):
            raise ValueError(
                f"accessors[{index}] / bufferViews[{view_index}]: "
                f"nieprawidłowy count={count!r}, byteOffset={accessor_offset!r} "
                f"lub byteStride={stride!r}"
            )
        if stride < element_size:
            raise ValueError(
                f"accessors[{index}] / bufferViews[{view_index}]: "
                f"byteStride={stride} B jest mniejszy niż rozmiar elementu {element_size} B"
            )

        view_start = view.get("byteOffset", 0)
        view_end = view_start + view["byteLength"]
        start = view_start + accessor_offset
        end = start + (count - 1) * stride + element_size
        if end > view_end:
            raise ValueError(
                f"accessors[{index}]: zakres [{start}, {end}) B "
                f"poza bufferViews[{view_index}] [{view_start}, {view_end}) B"
            )


def check_glb_node_transforms(nodes: object) -> None:
    if not isinstance(nodes, list):
        return
    # GlbReader sprawdza transformacje także w węzłach bez mesh i poza sceną.
    for index, node in enumerate(nodes):
        if not isinstance(node, dict):
            continue
        for field in ("translation", "rotation", "scale", "matrix"):
            if node.get(field) is not None:
                raise ValueError(f"nodes[{index}].{field}: GlbReader nie obsługuje transformacji węzłów")


def check_glb_primitives(document: dict, accessor_count: int) -> None:
    nodes = document.get("nodes")
    meshes = document.get("meshes")
    if not isinstance(nodes, list):
        return
    if not isinstance(meshes, list):
        meshes = []

    # GlbReader iteruje po całej tablicy nodes, niezależnie od sceny.
    checked_meshes = set()
    for node_index, node in enumerate(nodes):
        mesh_index = node.get("mesh") if isinstance(node, dict) else None
        if mesh_index is None:
            continue
        if type(mesh_index) is not int or not 0 <= mesh_index < len(meshes):
            raise ValueError(
                f"nodes[{node_index}].mesh={mesh_index!r}: "
                f"oczekiwano całkowitego indeksu w tablicy meshes (liczba siatek: {len(meshes)})"
            )
        if mesh_index in checked_meshes:
            continue
        checked_meshes.add(mesh_index)
        mesh = meshes[mesh_index]
        primitives = mesh.get("primitives") if isinstance(mesh, dict) else None
        if not isinstance(primitives, list):
            continue
        for index, primitive in enumerate(primitives):
            primitive_path = f"meshes[{mesh_index}].primitives[{index}]"
            mode = primitive.get("mode") if isinstance(primitive, dict) else None
            if mode is not None and (type(mode) is not int or mode != 4):
                raise ValueError(
                    f"{primitive_path}.mode={mode!r}: "
                    "oczekiwano całkowitego 4 (TRIANGLES), null lub braku pola"
                )
            attributes = primitive.get("attributes") if isinstance(primitive, dict) else None
            position = attributes.get("POSITION") if isinstance(attributes, dict) else None
            indices = primitive.get("indices") if isinstance(primitive, dict) else None
            for field, reference in (("attributes.POSITION", position), ("indices", indices)):
                if type(reference) is not int or not 0 <= reference < accessor_count:
                    raise ValueError(
                        f"{primitive_path}.{field}={reference!r}: "
                        f"oczekiwano całkowitego indeksu w tablicy accessors (liczba akcesorów: {accessor_count})"
                    )


def check_glb_header(path: Path) -> None:
    # Odczyt ograniczony do nagłówków i JSON-u, bez buforowania kolejnej sekcji.
    with path.open("rb", buffering=0) as stream:
        header = stream.read(GLB_HEADER.size)
        size = stream.seek(0, 2)
        if not header:
            raise ValueError("pusty plik")
        if len(header) < GLB_HEADER.size:
            raise ValueError("ucięty nagłówek GLB lub pierwszej sekcji")
        magic, version, declared_size, json_size, kind = GLB_HEADER.unpack(header)
        if magic != b"glTF" or version != 2:
            raise ValueError("oczekiwano nagłówka GLB 2.0")
        if declared_size != size:
            raise ValueError(f"długość GLB z nagłówka: {declared_size} B, rozmiar pliku: {size} B")
        if kind != b"JSON" or not json_size or json_size % 4 or json_size > size - GLB_HEADER.size:
            raise ValueError("nieprawidłowa pierwsza sekcja JSON w GLB")
        stream.seek(GLB_HEADER.size)
        payload = stream.read(json_size)
        if len(payload) != json_size:
            raise ValueError("ucięta sekcja JSON w GLB")
        try:
            document = json.loads(payload.decode("utf-8"), parse_constant=reject_json_constant)
        except UnicodeDecodeError as exc:
            raise ValueError(f"wadliwy UTF-8 w sekcji JSON GLB (bajt {exc.start})") from exc
        except json.JSONDecodeError as exc:
            raise ValueError(f"wadliwy JSON w GLB (wiersz {exc.lineno}, kolumna {exc.colno})") from exc
        except ValueError as exc:
            raise ValueError(f"wadliwy JSON w GLB: {exc}") from exc
        except RecursionError as exc:
            raise ValueError("zbyt głęboko zagnieżdżony JSON w GLB") from exc
        if not isinstance(document, dict):
            raise ValueError("oczekiwano obiektu JSON w GLB")

        json_end = stream.tell()
        offset = json_end
        bin_size = None
        while offset < size:
            header = stream.read(min(GLB_SECTION_HEADER.size, size - offset))
            if len(header) != GLB_SECTION_HEADER.size:
                raise ValueError(f"ucięty nagłówek sekcji GLB (bajt {offset})")
            section_size, section_type = GLB_SECTION_HEADER.unpack(header)
            available = size - offset - GLB_SECTION_HEADER.size
            if section_size > available:
                raise ValueError(
                    f"sekcja GLB {section_type!r} (bajt {offset}): "
                    f"zadeklarowano {section_size} B, dostępne {available} B"
                )
            # GLB umieszcza sekcję BIN bezpośrednio po JSON-ie.
            if offset == json_end and section_type == b"BIN\x00":
                bin_size = section_size
            offset = stream.seek(section_size, 1)

        accessors = document.get("accessors")
        views = document.get("bufferViews")
        check_glb_node_transforms(document.get("nodes"))
        check_glb_accessor_view_indices(accessors, len(views) if isinstance(views, list) else 0)
        check_glb_primitives(document, len(accessors) if isinstance(accessors, list) else 0)

        buffers = document.get("buffers")
        if not isinstance(buffers, list) or not buffers:
            return
        first_buffer = buffers[0]
        if not isinstance(first_buffer, dict) or "uri" in first_buffer:
            return
        byte_length = first_buffer.get("byteLength")
        if type(byte_length) is not int or byte_length <= 0:
            raise ValueError(
                f"buffers[0].byteLength={byte_length!r}: oczekiwano dodatniej liczby całkowitej"
            )
        if bin_size is None:
            raise ValueError(f"buffers[0].byteLength={byte_length} B: brak sekcji BIN po JSON")
        if not byte_length <= bin_size <= byte_length + 3:
            raise ValueError(
                f"buffers[0].byteLength={byte_length} B, BIN={bin_size} B "
                "(dopuszczalne wyrównanie BIN: 0–3 B)"
            )

        if not isinstance(views, list):
            return
        for index, view in enumerate(views):
            if not isinstance(view, dict):
                continue
            buffer_index = view.get("buffer")
            if type(buffer_index) is not int or buffer_index != 0:
                continue
            view_offset = view.get("byteOffset", 0)
            view_length = view.get("byteLength")
            if type(view_offset) is not int or view_offset < 0:
                raise ValueError(
                    f"bufferViews[{index}].byteOffset={view_offset!r}: "
                    "oczekiwano nieujemnej liczby całkowitej"
                )
            if type(view_length) is not int or view_length <= 0:
                raise ValueError(
                    f"bufferViews[{index}].byteLength={view_length!r}: "
                    "oczekiwano dodatniej liczby całkowitej"
                )
            view_end = view_offset + view_length
            if view_end > byte_length:
                raise ValueError(
                    f"bufferViews[{index}]: zakres [{view_offset}, {view_end}) B "
                    f"poza osadzonym buforem buffers[0].byteLength={byte_length} B"
                )
        check_glb_accessor_ranges(accessors, views)


def reimport_input_error(path: str, validate, *, context: str = "") -> str | None:
    try:
        validate(ROOT / path)
    except FileNotFoundError:
        return f"Brak wejścia importu: {context}{path}"
    except (OSError, ValueError) as exc:
        return f"Nieprawidłowe wejście importu: {context}{path}: {exc}"
    return None


def reimport_chunk_errors(tile: str) -> list[str]:
    manifest_path = f"Data/Regions/{tile}/generated/world_manifest.json"
    world_dir = f"Data/raw/derived/{tile}/world"
    try:
        manifest = json.loads((ROOT / manifest_path).read_text(encoding="utf-8-sig"))
    except FileNotFoundError:
        return [f"Brak manifestu importu kafla {tile}: {manifest_path}"]
    except (OSError, ValueError, RecursionError) as exc:
        return [f"Nieprawidłowy manifest importu kafla {tile}: {manifest_path}: {exc}"]

    chunks = manifest.get("chunks") if isinstance(manifest, dict) else None
    if not isinstance(chunks, list) or not chunks:
        return [f"Nieprawidłowy manifest importu kafla {tile}: {manifest_path}: "
                "chunks musi być niepustą listą"]

    errors = []
    first_by_id: dict[str, tuple[int, str]] = {}
    for index, chunk in enumerate(chunks):
        id_field = f"chunks[{index}].id"
        chunk_id = chunk.get("id") if isinstance(chunk, dict) else None
        if not isinstance(chunk_id, str) or not chunk_id.strip():
            errors.append(f"Nieprawidłowy manifest importu kafla {tile}: {manifest_path}: "
                          f"{id_field} musi być niepustym tekstem")
            continue
        # ID staje się częścią nazw assetów siatek i kolizji, bez rozróżniania wielkości liter.
        first_index, first_id = first_by_id.setdefault(chunk_id.casefold(), (index, chunk_id))
        if first_index != index:
            errors.append(f"Nieprawidłowy manifest importu kafla {tile}: {manifest_path}: "
                          f"kolizja ID chunka: chunks[{first_index}].id={first_id!r} i "
                          f"{id_field}={chunk_id!r} wskazują te same nazwy assetów")
        low = chunk.get("low")
        instances = chunk.get("instances")
        for label, field, file, validate in (
            ("High", "file", chunk.get("file"), check_glb_header),
            ("Low", "low.file", low.get("file") if isinstance(low, dict) else None, check_glb_header),
            ("instancje", "instances.file", instances.get("file") if isinstance(instances, dict) else None,
             check_instances),
        ):
            context = f"kafel {tile}, chunk {chunk_id}, {label}: "
            # RegionImporter używa Path.GetFileName i otwiera plik w katalogu world.
            name = ntpath.basename(file) if isinstance(file, str) else ""
            if not name.strip() or name in (".", "..") or "\x00" in name:
                errors.append(f"Nieprawidłowy manifest importu: {context}{manifest_path}: "
                              f"chunks[{index}].{field} musi wskazywać nazwę pliku")
                continue
            error = reimport_input_error(f"{world_dir}/{name}", validate, context=context)
            if error:
                errors.append(error)
    return errors


def reimport_errors(region_ids: list[str]) -> list[str]:
    errors = []
    for tile in region_ids:
        error = reimport_input_error(f"Data/Regions/{tile}/route_start.json", check_route)
        if error:
            errors.append(error)
        errors.extend(reimport_chunk_errors(tile))
    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=int, choices=(1, 2), default=1)
    parser.add_argument("--mode", choices=("scope", "reimport", "scenes"), default="scope")
    parser.add_argument("--log", type=Path, help="Log playera z build-windows.ps1 (tryb scenes)")
    args = parser.parse_args()
    if args.log and args.mode != "scenes":
        parser.error("--log wymaga --mode scenes")
    try:
        plan = scope(args.stage)
        if not plan["errors"] and args.mode == "reimport":
            plan["errors"].extend(reimport_errors(plan["regionIds"]))
        if not plan["errors"] and args.mode == "scenes":
            log = args.log.read_text(encoding="utf-8-sig", errors="replace") if args.log else None
            result = cbs.check(plan["spec"], ROOT / "game", cbs.pw.REGION_CATALOG, ROOT / "Data/Regions",
                               require_tiles=True, require_high=True, log_text=log,
                               strict_region_log=True, required_log_scenes=STARTUP_SCENES,
                               required_first_log_scene=BOOT_SCENE, required_startup_scenes=STARTUP_SCENES)
            plan["counts"] = result["counts"]
            plan["errors"].extend(result["failures"])
            if log is not None:
                plan["log"] = result["log"]
        if plan["errors"]:
            print("\n".join(plan["errors"]), file=sys.stderr)
            return 1
        print(json.dumps(plan, ensure_ascii=True, indent=2))
        return 0
    except (OSError, ValueError, KeyError) as exc:
        print(exc, file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
