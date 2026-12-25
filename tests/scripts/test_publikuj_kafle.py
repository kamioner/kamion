"""Run directly with uv run --no-project python -B tests/scripts/test_publikuj_kafle.py."""
import contextlib
import hashlib
import io
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "scripts/cli-jobs"))
import publikuj_kafle as pub


def put(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(data)
    return hashlib.sha256(data).hexdigest()


def snapshot(root):
    return {p.relative_to(root): p.read_bytes() for p in root.rglob("*") if p.is_file()}


class Publish(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        home = Path(temp.name)
        self.root, self.bundle, self.log = home/"root", home/"bundle", home/"journal"
        rows = []
        for i in range(31):
            t = f"t{i}"
            row = dict(tile=t, state="BLOCK" if not i else "PASS", reason="qa",
                       before={}, after={}, nav_before={}, nav_after={})
            for j, key in enumerate([f"Data/Regions/{t}/generated/world_manifest.json",
                                     f"Data/raw/derived/{t}/new", pub.NAV+t+"_route.bytes",
                                     f"Data/Regions/{t}/route_start.json"]):
                prefix = "nav_" if j >= 2 else ""
                if j != 1:
                    row[prefix+"before"][key] = put(self.root/key, b"old")
                row[prefix+"after"][key] = put(self.bundle/"trial"/key, b"new")
            rows.append(row)
        self.rows = rows
        self.pin = put(self.bundle/"manifest.json", json.dumps(rows).encode())
        put(self.root/"Data/raw/derived/t0/extra", b"keep")
        self.before = snapshot(self.root)
        self.common = ["--root", str(self.root), "--journal", str(self.log)]
        self.publish = ["--bundle", str(self.bundle), "--accept", "t0", "--reason", "test"]
        for mock in (patch.object(pub, "PIN", self.pin), patch.object(pub, "idle")):
            mock.start()
            self.addCleanup(mock.stop)

    def invoke(self, *args):
        with patch.object(sys, "argv", ["test", *self.common, *args]), contextlib.redirect_stdout(io.StringIO()) as out:
            pub.main()
        return out.getvalue()

    def kill(self, partial=False):
        code = """
import os, sys
sys.path.insert(0, sys.argv.pop(1))
import publikuj_kafle as p
p.PIN=sys.argv.pop(1)
partial=sys.argv.pop(1)=="True"
p.idle=lambda:None
original=p.install
count=0
def stop(*args):
    global count
    if partial and count==62:
        args[1].with_name("."+args[4]+".tmp").write_bytes(b"unfinished")
        os._exit(47)
    original(*args)
    if 'backup' not in args[1].parts:
        count+=1
        if count==62 and not partial: os._exit(47)
p.install=stop
p.main()
"""
        proc = subprocess.run([sys.executable, "-B", "-c", code, sys.path[0], self.pin, str(partial),
                               *self.common, *self.publish, "--go"], capture_output=True)
        self.assertEqual(proc.returncode, 47, proc.stderr)
        self.assertEqual(list(snapshot(self.root).values()).count(b"new"), 62)

    def test_partial_rollback(self):
        self.kill(partial=True)
        self.invoke("--rollback", "--go")
        self.assertEqual(snapshot(self.root), self.before)
        self.assertEqual(list(snapshot(self.log/"partial").values()), [b"unfinished"])

    def test_kill_rollback(self):
        self.kill()
        self.invoke("--rollback", "--go")
        self.assertEqual(snapshot(self.root), self.before)

    def test_kill_resume(self):
        self.kill()
        self.invoke("--resume", "--go")
        self.assertEqual(list(snapshot(self.root).values()).count(b"new"), 124)

    def test_full(self):
        self.assertIn("EXTRA", self.invoke(*self.publish))
        self.assertFalse(self.log.exists())
        self.invoke(*self.publish, "--go")
        self.assertEqual(list(snapshot(self.root).values()).count(b"new"), 124)
        self.assertEqual(len(snapshot(self.log/"backup")), 93)
        self.assertEqual(pub.read(self.log/"plan.json")["reason"], "test")
        self.invoke("--rollback", "--go")
        self.assertEqual(snapshot(self.root), self.before)

    def test_space(self):
        with patch.object(pub.shutil, "disk_usage") as disk:
            disk.return_value.free = 0
            with self.assertRaisesRegex(ValueError, "Brak miejsca"):
                self.invoke(*self.publish, "--go")
        self.assertFalse(self.log.exists())

    def test_bad_backup(self):
        self.invoke(*self.publish, "--go")
        before = snapshot(self.root)
        put(self.log/"backup"/next(iter(self.rows[-1]["nav_before"])), b"bad")
        with self.assertRaisesRegex(ValueError, "SHA"):
            self.invoke("--rollback", "--go")
        self.assertEqual(snapshot(self.root), before)

    def test_bad_target(self):
        put(self.root/next(iter(self.rows[-1]["nav_before"])), b"bad")
        with self.assertRaisesRegex(ValueError, "SHA celu"):
            self.invoke(*self.publish, "--go")
        self.assertFalse(self.log.exists())

    def test_sha(self):
        put(self.bundle/"trial"/next(iter(self.rows[-1]["nav_after"])), b"bad")
        with self.assertRaisesRegex(ValueError, "SHA"):
            self.invoke(*self.publish, "--go")
        self.assertFalse(self.log.exists())

    def test_series(self):
        self.rows[1]["source"] = "second"
        put(self.bundle/"manifest.json", json.dumps(self.rows).encode())
        with self.assertRaisesRegex(ValueError, "Obca seria"):
            self.invoke(*self.publish, "--go")

    def test_link(self):
        link = self.root/"Data/raw/derived/t1/link"
        subprocess.run(["pwsh", "-NoProfile", "-Command",
                        "New-Item -ItemType Junction -Path $env:LINK -Target $env:DEST -ErrorAction Stop | Out-Null"],
                       env=dict(pub.os.environ, LINK=str(link), DEST=str(self.bundle)), check=True)
        with self.assertRaisesRegex(ValueError, "Link"):
            self.invoke(*self.publish, "--go")

    def test_replace(self):
        other = self.bundle.parent/"other"
        row = self.rows[2]
        for group in ("after", "nav_after"):
            for key in row[group]:
                row[group][key] = put(other/"trial"/key, b"replacement")
        put(other/"manifest.json", json.dumps(row).encode())
        self.invoke(*self.publish, "--replace", f"t2={other}", "--go")
        self.assertEqual(list(snapshot(self.root).values()).count(b"replacement"), 4)

    def test_block(self):
        with self.assertRaisesRegex(ValueError, "BLOCK"):
            self.invoke(*self.publish[:2], "--go")
        self.assertFalse(self.log.exists())


if __name__ == "__main__":
    unittest.main(verbosity=2)
