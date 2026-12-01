"""Przygotuj niesygnowany szkic i lokalne dowody z migawki wydaniowej."""
import argparse
import hashlib
import io
import json
from importlib import import_module
from pathlib import Path
from zipfile import ZipFile

package = import_module("package-windows")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("build", type=Path)
    parser.add_argument("output", type=Path, help="nowy katalog dowodów")
    args = parser.parse_args()
    build = args.build.resolve()
    output = args.output.resolve()
    if output.is_relative_to(build) or output.exists():
        parser.error("wybierz nowy katalog poza buildem")
    try:
        plan = package.plan_package(build)
        archive, notices = package.navigation_offer(plan)
    except (OSError, ValueError, package.PackageError, package.postbuild.PostBuildError) as error:
        parser.exit(2, f"Kontrola buildu: {error}\n")
    digest = hashlib.sha256(archive).hexdigest()
    review = {
        "contentSha256": plan.recorded_id["contentSha256"],
        "odblZipSha256": digest,
        "mixedDataReviewed": False,
        "derivativeScopeReviewed": False,
        "freeUnrestrictedAccess": False,
    }
    with ZipFile(io.BytesIO(archive)) as offer:
        inventory = "\n".join(offer.namelist()) + "\n"
        manifest = offer.read("manifest.json")
    output.mkdir(parents=True)
    (output / package.ODBL_ZIP).write_bytes(archive)
    (output / "manifest.json").write_bytes(manifest)
    (output / "zawartosc.txt").write_text(inventory, encoding="utf-8")
    (output / "THIRD_PARTY_NOTICES.txt").write_bytes(package.extras(plan, notices)["THIRD_PARTY_NOTICES.txt"])
    (output / "odbl-review.draft.json").write_text(json.dumps(review, indent=2) + "\n", encoding="utf-8")
    print(f"{plan.name}: {digest} ({len(archive)} B)")


if __name__ == "__main__":
    main()
