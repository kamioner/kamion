"""Offline KTL2 interop. Set KTL_ARCHIVE for the three historical generator-1 files."""
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
from zlib import crc32

import pytest

from tools.worldgen.ktl import schema

WORLD = Path(__file__).resolve().parents[2] / "game/Assets/_Project/World/Runtime"
LIB = hashlib.sha256(b"ktl-library-1").digest()


@pytest.fixture(scope="module")
def runner(tmp_path_factory):
    work = tmp_path_factory.mktemp("ktl")
    for src in (WORLD / "Streaming/KtlReader.cs", WORLD / "MiniJson.cs", WORLD / "Streaming/KtlPackage.cs",
                WORLD / "Streaming/KtlCatalog.cs", WORLD / "Procedural/KtlProvider.cs",
                Path(__file__).with_name("Offline.cs")):
        shutil.copy(src, work)
    stream = (WORLD / "Streaming/WorldStreamer.cs").read_text(encoding="utf-8")
    assert "BuildKtlPlacementRoot" not in stream
    (work / "Frame.cs").write_text(stream[stream.rindex("namespace Game.World.Streaming"):], encoding="utf-8")
    # Compile the actual launch gate and failure paths with minimal Unity doubles.
    body = stream[stream.index("        static bool? s_KtlLaunch"):stream.index("        void OnDestroy()")]
    body = body[:body.index("            var root = go.GetComponent<WorldRegionRoot>")]
    (work / "Stream.cs").write_text(
        "using UnityEngine; using Game.World.Streaming; partial class Probe {\n" + body + "Activated++; } }", encoding="utf-8")
    (work / "Probe.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType>
    <ImplicitUsings>enable</ImplicitUsings><UseAppHost>false</UseAppHost>
    <UseSharedCompilation>false</UseSharedCompilation>
  </PropertyGroup>
</Project>""")
    for config in ("Player", "Editor", "Experiment"):
        args = ["-p:DefineConstants=UNITY_EDITOR"] if config == "Editor" else []
        if config == "Experiment":
            args = ["-p:DefineConstants=UNITY_STANDALONE_WIN%3BKAMION_EXPERIMENTAL_KTL"]
        elif config == "Player":
            args = ["-p:DefineConstants=UNITY_STANDALONE_WIN"]
        subprocess.run(["dotnet", "build", "-c", config, *args], cwd=work, check=True)
    return work


def run(work, *args, config="Editor"):
    subprocess.run(["dotnet", work / f"bin/{config}/net10.0/Probe.dll", *args],
                   cwd=work, check=True, timeout=30)


def compare(work, blob, generator):
    header, sections = schema.decode(blob)
    assert (header.generator_version, header.library_version, header.library_sha256) == (generator, 1, LIB)
    rebuilt = schema.encode(header, [schema.Section(t, *v) for t, v in sections.items()])
    assert rebuilt == blob
    (work / "tile").write_bytes(blob)
    run(work, str(generator), LIB.hex())
    assert (work / "sections").read_bytes() == b"".join(
        schema.ENTRY.pack(t, v, 0, 0, len(raw), n, 0) + raw for t, (v, n, raw) in sections.items()
    )


def test_current(runner):
    header = schema.Header(2, 1, -3, 4, 5, -6, 7, bytes(32), bytes(32), LIB)
    with pytest.raises(ValueError):
        schema.encode(header, [])
    blob = schema.encode(header, [schema.Section(7, 1, 0, b""),
                                  schema.Section(1, 1, 1, b"road" * 1000)])
    assert schema.ENTRY.size == 28
    compare(runner, blob, 2)
    run(runner, "player", config="Player")
    run(runner, "player", "-ktl", "1", config="Player")
    # Correct CRC with impossible LZ4 match distance.
    bad = bytearray(blob)
    start, size = schema.ENTRY.unpack_from(blob, 152)[2:4]
    bad[start:start + size] = bytes(size)
    bad[176:180] = crc32(bad[start:start + size]).to_bytes(4, "little")
    (runner / "lz4").write_bytes(bad)
    run(runner, "guards", LIB.hex())


@pytest.mark.skipif(not os.getenv("KTL_ARCHIVE"), reason="external archive")
def test_archive(runner):
    files = sorted(Path(os.environ["KTL_ARCHIVE"]).glob("*.ktl"))[:3]
    assert len(files) == 3
    for path in files:
        blob = path.read_bytes()
        compare(runner, blob, 1)
        print(path.name, len(blob), "bytes", len(schema.decode(blob)[1]), "sections OK")

def test_win64_launch(runner):
    header = schema.Header(2, 1, -3, 4, 5, -6, 7, bytes(32), bytes(32), LIB)
    blob = schema.encode(header, [schema.Section(1, 1, 1, b"road" * 1000)])
    row = dict(tile="test", generator=2, bytes=len(blob), sha256=hashlib.sha256(blob).hexdigest())
    manifest = dict(schema=2, generator=2, library=1, library_sha256=LIB.hex(), tiles={"test": row})
    package = runner / "package"
    package.mkdir()
    (package / "test.ktl").write_bytes(blob)
    path = package / "manifest.json"

    def launch(expected, *args):
        run(runner, expected, "-ktlDir", "package", *args, config="Experiment")

    launch("off", "-ktl", "1")
    path.write_text("{")
    launch("off", "-ktl", "1")
    for bad in [dict(generator=1), dict(schema=1), dict(library=2), dict(library_sha256="0" * 64),
                dict(tiles={}), dict(tiles={"other": row})]:
        path.write_text(json.dumps(manifest | bad))
        launch("off", "-ktl", "1")
    path.write_text(json.dumps(manifest | dict(tiles={"test": row | dict(sha256="0" * 64)})))
    launch("bad", "-ktl", "1")
    path.write_text(json.dumps(manifest))
    launch("off")
    launch("off", "-ktl", "0")
    run(runner, "player", "-ktlDir", "package", "-ktl", "1", config="Player")
    launch("on", "-ktl", "1")
