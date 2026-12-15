import importlib.util
import json
import os
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import verify

spec = importlib.util.spec_from_file_location("install_hooks", Path(__file__).with_name("install-hooks.py"))
install_hooks = importlib.util.module_from_spec(spec)
spec.loader.exec_module(install_hooks)


class VerificationTests(unittest.TestCase):
    def test_installed_hook_uses_pinned_python_and_propagates_verification_failure(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / ".githooks").mkdir()
            (root / "Tools").mkdir()
            hook = Path(__file__).resolve().parents[1] / ".githooks/pre-commit"
            (root / ".githooks/pre-commit").write_bytes(hook.read_bytes())
            (root / "Tools/verify.py").write_text(
                "import json, sys\n"
                "from pathlib import Path\n"
                "Path('hook_result.json').write_text(json.dumps([sys.executable, sys.argv[1:]]))\n"
                "sys.exit(int(Path('hook_exit').read_text()))\n",
                encoding="utf-8"
            )
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            with patch.object(install_hooks, "ROOT", root):
                self.assertEqual(install_hooks.main(), 0)
                self.assertEqual(install_hooks.main(), 0)
            for exit_code in (0, 7):
                (root / "hook_exit").write_text(str(exit_code), encoding="utf-8")
                result = subprocess.run(["git", "hook", "run", "pre-commit"], cwd=root)
                self.assertEqual(result.returncode, exit_code)
                executable, arguments = json.loads((root / "hook_result.json").read_text(encoding="utf-8"))
                self.assertEqual(Path(executable).resolve(), Path(sys.executable).resolve())
                self.assertEqual(arguments, ["--staged"])

    def test_snapshot_checks_index_without_working_tree_edits_or_untracked_files(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory) / "repo"
            snapshot = Path(directory) / "snapshot"
            root.mkdir()
            snapshot.mkdir()
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            (root / "Staged.cs").write_text("staged\n", encoding="utf-8")
            subprocess.run(["git", "add", "Staged.cs"], cwd=root, check=True)
            (root / "Staged.cs").write_text("unstaged\n", encoding="utf-8")
            (root / "Untracked.cs").write_text("untracked\n", encoding="utf-8")
            env = verify.staged_snapshot(root, snapshot)
            self.assertEqual((snapshot / "Staged.cs").read_text(encoding="utf-8"), "staged\n")
            self.assertFalse((snapshot / "Untracked.cs").exists())
            self.assertEqual((root / "Staged.cs").read_text(encoding="utf-8"), "unstaged\n")
            result = subprocess.run(["git", "ls-files"], cwd=snapshot, env=env, capture_output=True, text=True, check=True)
            self.assertEqual(result.stdout.strip(), "Staged.cs")

    def test_verification_stops_after_first_failed_check(self):
        with patch.object(verify, "run", side_effect=subprocess.CalledProcessError(1, "dotnet")) as runner:
            with self.assertRaises(subprocess.CalledProcessError):
                verify.verification(Path("unused"))
        self.assertEqual(runner.call_count, 1)

    def test_snapshot_environment_removes_original_repository_overrides(self):
        result = subprocess.CompletedProcess([], 0, stdout="GIT_DIR\nGIT_WORK_TREE\nGIT_INDEX_FILE\n")
        with patch.dict(os.environ, {"GIT_DIR": "original", "GIT_INDEX_FILE": "original-index"}):
            with patch.object(verify.subprocess, "run", return_value=result):
                env = verify.snapshot_environment(Path("unused"))
        self.assertNotIn("GIT_DIR", env)
        self.assertNotIn("GIT_INDEX_FILE", env)

    def test_installer_preserves_existing_hook_configuration(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / ".githooks").mkdir()
            (root / ".githooks/pre-commit").write_text("", encoding="utf-8")
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            subprocess.run(["git", "config", "--local", "core.hooksPath", "custom-hooks"], cwd=root, check=True)
            with patch.object(install_hooks, "ROOT", root):
                self.assertEqual(install_hooks.main(), 1)
            result = subprocess.run(["git", "config", "--get", "core.hooksPath"], cwd=root, capture_output=True, text=True, check=True)
            self.assertEqual(result.stdout.strip(), "custom-hooks")

    def test_installer_preserves_existing_default_hook(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / ".githooks").mkdir()
            (root / ".githooks/pre-commit").write_text("", encoding="utf-8")
            subprocess.run(["git", "init", "-q"], cwd=root, check=True)
            (root / ".git/hooks/pre-commit").write_text("existing", encoding="utf-8")
            with patch.object(install_hooks, "ROOT", root):
                self.assertEqual(install_hooks.main(), 1)
            self.assertEqual((root / ".git/hooks/pre-commit").read_text(encoding="utf-8"), "existing")


if __name__ == "__main__":
    unittest.main()
