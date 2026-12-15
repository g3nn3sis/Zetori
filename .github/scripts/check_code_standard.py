import re
import subprocess
import sys
from pathlib import Path

LICENSE_HEADER = [
    "// Copyright (c) 2026 Zetori contributors",
    "// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available",
    "// Unauthorized use, modification, or distribution is prohibited. See LICENSE.",
]
EXCLUDED_ROOTS = ("External/",)
CHECKER = Path(__file__).resolve().parent / "CodeStandard"
ROOT = Path(__file__).resolve().parents[2]


def source_files(root=ROOT):
    root = Path(root)
    output = subprocess.run(
        ["git", "ls-files", "--cached", "--others", "--exclude-standard", "-z", "--", "*.cs"],
        cwd=root, capture_output=True, encoding="utf-8", check=True
    ).stdout
    return sorted({
        path for path in output.split("\0")
        if path and not path.startswith(EXCLUDED_ROOTS) and (root / path).is_file()
    })


def source_problems(paths, cwd=None):
    subprocess.run(["dotnet", "build", CHECKER, "-c", "Release", "-v:q"], check=True)
    result = subprocess.run(
        ["dotnet", CHECKER / "bin/Release/net10.0/CodeStandard.dll"],
        input="\n".join(paths),
        stdout=subprocess.PIPE,
        encoding="utf-8",
        cwd=cwd or ROOT,
        check=True,
    )
    return result.stdout.splitlines()


def read_lines(path):
    text = Path(path).read_bytes().decode("utf-8-sig").replace("\r\n", "\n")
    return text, text.split("\n")


def header_problems(lines):
    if lines[: len(LICENSE_HEADER)] != LICENSE_HEADER:
        return ["missing or altered license header"]
    return []


def whitespace_problems(text, lines):
    problems = []
    for number, line in enumerate(lines, start=1):
        if line != line.rstrip(" \t"):
            problems.append(f"line {number}: trailing whitespace")
        if "\t" in line[: len(line) - len(line.lstrip())]:
            problems.append(f"line {number}: tab indentation")
    for number in range(1, len(lines) - 1):
        if lines[number] == "" and lines[number - 1] == "":
            problems.append(f"line {number + 1}: more than one blank line")
    if not text.endswith("\n"):
        problems.append("no newline at end of file")
    elif text.endswith("\n\n"):
        problems.append("more than one newline at end of file")
    return problems


def version_problems():
    props = (ROOT / "Directory.Build.props").read_text(encoding="utf-8-sig")
    plugin_info = (ROOT / "Base/PluginInfo.cs").read_text(encoding="utf-8-sig")
    props_version = re.search(r"<Version>([^<]+)</Version>", props)
    plugin_version = re.search(r'Version\s*=\s*"([^"]+)"', plugin_info)
    if not props_version or not plugin_version:
        return ["could not read the version from Directory.Build.props or Base/PluginInfo.cs"]
    if props_version.group(1) != plugin_version.group(1):
        return [
            f"PluginInfo.Version ({plugin_version.group(1)}) does not match "
            f"<Version> {props_version.group(1)} in Directory.Build.props"
        ]
    return []


def main():
    failures = []
    paths = source_files()
    for path in paths:
        text, lines = read_lines(ROOT / path)
        for problem in header_problems(lines) + whitespace_problems(text, lines):
            failures.append(f"{path}: {problem}")
    failures.extend(source_problems(paths))
    failures.extend(version_problems())
    for failure in failures:
        print(f"::error::{failure}")
    if failures:
        print(f"{len(failures)} code standard problem(s) found.")
        return 1
    print("Code standard checks passed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
