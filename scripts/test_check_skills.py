# Tests the skills checker's version validation and synchronization in temporary
# repository copies. Verifies that checks detect version drift without writing,
# synchronization updates only dependent manifest versions and is idempotent,
# and a missing APM version is rejected before any manifests are changed.

import json
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path


ROOT = Path(__file__).resolve().parents[1]
MANIFESTS = (
    "plugin.json",
    ".claude-plugin/plugin.json",
    ".github/plugin/marketplace.json",
    ".claude-plugin/marketplace.json",
    "apm.yml",
)


class SkillsVersionTests(unittest.TestCase):
    def setUp(self):
        temporary = tempfile.TemporaryDirectory()
        self.addCleanup(temporary.cleanup)
        self.root = Path(temporary.name)
        for relative in (*MANIFESTS, "scripts/check_skills.py"):
            target = self.root / relative
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(ROOT / relative, target)
        shutil.copytree(ROOT / "skills", self.root / "skills")
        plugin_path = self.root / "plugin.json"
        plugin = json.loads(plugin_path.read_text(encoding="utf-8"))
        plugin["version"] = "1.2.3-rc.1"
        plugin_path.write_text(json.dumps(plugin, indent=2) + "\n", encoding="utf-8")

    def run_checker(self, *args):
        return subprocess.run(
            [sys.executable, str(self.root / "scripts/check_skills.py"), *args],
            cwd=ROOT, capture_output=True, text=True, check=False,
        )

    def snapshot(self):
        return {relative: (self.root / relative).read_bytes() for relative in MANIFESTS}

    def test_check_rejects_drift_without_writing(self):
        before = self.snapshot()
        result = self.run_checker()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("--sync-versions", result.stderr)
        self.assertEqual(self.snapshot(), before)

    def test_sync_updates_only_dependent_versions_and_is_idempotent(self):
        before = self.snapshot()
        result = self.run_checker("--sync-versions")
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertEqual((self.root / "plugin.json").read_bytes(), before["plugin.json"])
        for relative in MANIFESTS[1:-1]:
            expected = json.loads(before[relative])
            if relative.endswith("marketplace.json"):
                expected["plugins"][0]["version"] = "1.2.3-rc.1"
            else:
                expected["version"] = "1.2.3-rc.1"
            actual = json.loads((self.root / relative).read_text(encoding="utf-8"))
            self.assertEqual(actual, expected)
        old_apm = before["apm.yml"].decode("utf-8").splitlines()
        expected_apm = ["version: 1.2.3-rc.1" if line.startswith("version:") else line
                        for line in old_apm]
        self.assertEqual((self.root / "apm.yml").read_text(encoding="utf-8").splitlines(),
                         expected_apm)
        synced = self.snapshot()
        for args in ((), ("--sync-versions",)):
            result = self.run_checker(*args)
            self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
            self.assertEqual(self.snapshot(), synced)

    def test_sync_rejects_missing_apm_version_before_writing(self):
        path = self.root / "apm.yml"
        lines = path.read_text(encoding="utf-8").splitlines(keepends=True)
        path.write_text("".join(line for line in lines if not line.startswith("version:")),
                        encoding="utf-8")
        before = self.snapshot()
        result = self.run_checker("--sync-versions")
        self.assertNotEqual(result.returncode, 0)
        self.assertIn("expected exactly one top-level version field", result.stderr)
        self.assertEqual(self.snapshot(), before)


if __name__ == "__main__":
    unittest.main()
