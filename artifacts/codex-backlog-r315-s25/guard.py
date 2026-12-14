import os
import sys
from pathlib import Path
import pytest

root = Path.cwd().resolve()
raw = (root / "Data/raw").resolve()
shared = [p.resolve() for p in raw.iterdir() if p.is_junction()]
print("junctions", len(shared))
def guard(event, args):
    if event == "open":
        if not args[2] & (os.O_WRONLY | os.O_RDWR | os.O_CREAT | os.O_TRUNC):
            return
    elif event not in ("os.remove", "os.rename", "os.mkdir", "os.rmdir", "os.utime"):
        return
    for name in args[:2 if event == "os.rename" else 1]:
        if isinstance(name, (bytes, str)):
            p = Path(os.fsdecode(name)).resolve()
            if (p.is_relative_to(root / "Data/Regions") and "generated" in p.parts) or any(p.is_relative_to(base) for base in shared) or p.is_relative_to(raw):
                print("BLOCK", event, p, file=sys.__stderr__)
                raise PermissionError(p)

sys.addaudithook(guard)
sys.path.insert(0, str(root))
sys.exit(pytest.main(["-q", *sys.argv[1:]]))
