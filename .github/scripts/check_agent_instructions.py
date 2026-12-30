import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
REQUIRED_CONTENT = {
    "AGENTS.md": ("CONTRIBUTING.md", "python Tools/verify.py"),
    "CLAUDE.md": ("@AGENTS.md", "@CONTRIBUTING.md"),
}


def main():
    failures = []
    for name, required in REQUIRED_CONTENT.items():
        path = ROOT / name
        if not path.is_file():
            failures.append(f"{name}: missing agent instruction entry point")
            continue
        content = path.read_text(encoding="utf-8-sig")
        for value in required:
            if value not in content:
                failures.append(f"{name}: missing shared instruction reference: {value}")
    for name in ("CONTRIBUTING.md", "Tools/verify.py", "Tools/install-hooks.py", ".githooks/pre-commit"):
        if not (ROOT / name).is_file():
            failures.append(f"{name}: missing shared rule or verification file")
    for failure in failures:
        print(f"::error::{failure}")
    if failures:
        return 1
    print("Agent instruction entry points passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
