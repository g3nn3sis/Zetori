import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def main():
    try:
        for executable in ("git", "dotnet"):
            if shutil.which(executable) is None:
                raise RuntimeError(f"Required executable is missing from PATH: {executable}")
        hook = ROOT / ".githooks/pre-commit"
        if not hook.is_file():
            raise RuntimeError(f"Missing hook: {hook}")
        result = subprocess.run(
            ["git", "config", "--get", "core.hooksPath"], cwd=ROOT,
            capture_output=True, encoding="utf-8"
        )
        if result.returncode not in (0, 1):
            raise RuntimeError(result.stderr.strip())
        configured = result.stdout.strip()
        if configured and configured != ".githooks":
            raise RuntimeError(f"Existing core.hooksPath is {configured}; refusing to replace it.")
        if not configured:
            default = subprocess.run(
                ["git", "rev-parse", "--git-path", "hooks"], cwd=ROOT,
                capture_output=True, encoding="utf-8", check=True
            ).stdout.strip()
            directory = Path(default)
            if not directory.is_absolute():
                directory = ROOT / directory
            active = [path.name for path in directory.glob("*") if path.is_file() and not path.name.endswith(".sample")]
            if active:
                raise RuntimeError(f"Existing Git hooks found: {', '.join(active)}; refusing to replace them.")
        hook.chmod(hook.stat().st_mode | 0o111)
        subprocess.run(["git", "config", "--local", "zetori.python", Path(sys.executable).as_posix()], cwd=ROOT, check=True)
        subprocess.run(["git", "config", "--local", "core.hooksPath", ".githooks"], cwd=ROOT, check=True)
    except (OSError, RuntimeError, subprocess.CalledProcessError) as error:
        print(f"Hook installation failed: {error}", file=sys.stderr)
        return 1
    print("Installed staged verification pre-commit hook for this clone.")
    print("To uninstall: git config --local --unset core.hooksPath")
    return 0


if __name__ == "__main__":
    sys.exit(main())
