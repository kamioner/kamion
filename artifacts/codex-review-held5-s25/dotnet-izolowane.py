"""Compile and test shared C# against each branch's pinned sources."""
from pathlib import Path
import runpy
import subprocess
from tempfile import TemporaryDirectory

HERE = Path(__file__).resolve().parent
archive = runpy.run_path(str(HERE / "pytest-izolowane.py"))["archive"]
refs = {branch: sha for branch, sha, _ in
        (line.split() for line in (HERE / "refs.txt").read_text().splitlines()[2:])}
project = "game/Assets/_Project/"
checks = [
    ("241", "nav", "FullyQualifiedName~NavRoutingTests|FullyQualifiedName~NavTruckLimitsTests",
     ["Core/Navigation", "UI/Navigation/NavTrip.cs"]),
    ("244", "physics", "FullyQualifiedName~SplitBrakeTests",
     ["Vehicle/Physics", "Vehicle/Runtime/SurfaceTable.cs", "Input", "Core/Settings/UserJson.cs"]),
]
exit_codes = []
for branch, runner, cases, paths in checks:
    print(f"=== B-{branch} {runner}-runner ===", flush=True)
    with TemporaryDirectory(dir=HERE) as name:
        root = Path(name)
        path = f"tools/{runner}-runner"
        data = ["tests/physics/scenarios"] if runner == "physics" else [
            project + "UI/Resources/CabDisplay/Nav",
        ]
        archive(root, refs[f"codex-b{branch}-s25"], ["CLAUDE.md", path, *[project + p for p in paths], *data])
        exit_codes.append(subprocess.run(
            ["dotnet", "test", f"{path}/Tests/Tests.csproj", "-p:NuGetAudit=false",
             "--filter", cases, "--verbosity", "minimal"], cwd=root,
        ).returncode)
raise SystemExit(any(exit_codes))
