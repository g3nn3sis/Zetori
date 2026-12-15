import argparse
import os
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def run(command, root, env=None):
    print(f"Running: {' '.join(str(part) for part in command)}", flush=True)
    subprocess.run(command, cwd=root, env=env, check=True)


def verification(root, env=None):
    commands = [
        ["dotnet", "build", "Zetori.csproj", "-c", "Release"],
        ["dotnet", "test", "Tests/Zetori.Tests", "-c", "Release"],
        [sys.executable, "-B", "Tools/test_verification.py"],
        [sys.executable, "-B", ".github/scripts/check_agent_instructions.py"],
        [sys.executable, "-B", ".github/scripts/test_code_standard.py"],
        [sys.executable, "-B", ".github/scripts/check_code_standard.py"],
        ["dotnet", "format", "style", "Zetori.csproj", "--no-restore", "--diagnostics", "IDE0005",
         "--severity", "info", "--verify-no-changes"],
    ]
    for command in commands:
        run(command, root, env)


def snapshot_environment(root):
    names = subprocess.run(
        ["git", "rev-parse", "--local-env-vars"], cwd=root,
        capture_output=True, encoding="utf-8", check=True
    ).stdout.splitlines()
    return {key: value for key, value in os.environ.items() if key not in names}


def staged_snapshot(root, destination):
    prefix = destination.as_posix().rstrip("/") + "/"
    run(["git", "checkout-index", "--all", "--force", f"--prefix={prefix}"], root)
    env = snapshot_environment(root)
    run(["git", "init", "-q"], destination, env)
    run(["git", "add", "--all", "--force"], destination, env)
    return env


def main():
    parser = argparse.ArgumentParser(description="Run Zetori's required verification checks.")
    parser.add_argument("--staged", action="store_true", help="Verify an isolated copy of the Git index.")
    args = parser.parse_args()
    try:
        run(["git", "diff", "--cached", "--check"], ROOT)
        if args.staged:
            with tempfile.TemporaryDirectory(prefix="zetori-verify-") as directory:
                snapshot = Path(directory)
                env = staged_snapshot(ROOT, snapshot)
                verification(snapshot, env)
        else:
            run(["git", "diff", "--check"], ROOT)
            verification(ROOT)
    except (subprocess.CalledProcessError, OSError) as error:
        print(f"Verification failed: {error}", file=sys.stderr)
        return 1
    print("All verification checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
