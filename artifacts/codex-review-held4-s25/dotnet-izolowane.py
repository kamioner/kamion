import io
import os
import subprocess
import tarfile
from pathlib import Path
from tempfile import TemporaryDirectory

artifacts = Path("artifacts/codex-review-held4-s25").resolve()
game = "game/Assets/_Project/"
projects = {
    191: ("tools/controls-runner/Tests", "WheelCalibrationTests",
          ["Input", "Camera/MirrorWindowLayout.cs", "Vehicle/Runtime/MirrorRefreshSchedule.cs",
           "Vehicle/Runtime/MirrorInsetBudget.cs"]),
    192: ("tools/controls-runner/RebindTests", "RebindPromptTests", ["Input/DrivingActionCatalog.cs"]),
    193: ("tools/nav-runner", "NavStreetNameTests",
          ["Core", "UI/Navigation", "UI/Resources/CabDisplay/Nav"]),
}
os.environ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
failed = []
for number, (runner, suite, assets) in projects.items():
    print(f"=== B-{number}", flush=True)
    with TemporaryDirectory(dir=artifacts) as tmp:
        tmp = Path(tmp)
        tracked = [runner, *[game + p for p in assets]]
        tar = subprocess.check_output(["git", "archive", f"codex-b{number}-s25", "--", *tracked])
        with tarfile.open(fileobj=io.BytesIO(tar)) as archive:
            archive.extractall(tmp, filter="data")
        project_dir = tmp / runner / "Tests" if number == 193 else tmp / runner
        (project,) = project_dir.glob("*.csproj")
        result = subprocess.run(["dotnet", "test", str(project), "-c", "Release", "--filter",
                                 f"FullyQualifiedName~{suite}", "-p:NuGetAudit=false", "-v", "quiet"])
        if result.returncode:
            failed.append(number)
print(f"Failed branches: {failed}")
raise SystemExit(bool(failed))
