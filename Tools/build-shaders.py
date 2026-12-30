"""Builds the bundles in Resources/Shaders from Tools/Shaders with the game's Unity version."""

import os
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PROJECT = ROOT / "Tools" / "Shaders"
TARGET = ROOT / "Resources" / "Shaders"
BUNDLES = ("zetori.shaders", "zetori-interface.shaders")
VERSION = (PROJECT / "ProjectSettings" / "ProjectVersion.txt").read_text().split(":")[1].split()[0]
EDITOR = Path(os.environ.get("ZETORI_UNITY", rf"C:\Program Files\Unity\Hub\Editor\{VERSION}\Editor\Unity.exe"))


def main():
    if not EDITOR.exists():
        sys.exit(f"Unity {VERSION} was not found at {EDITOR}. Set ZETORI_UNITY to its Unity.exe.")
    log = PROJECT / "Build" / "build.log"
    log.parent.mkdir(exist_ok=True)
    result = subprocess.run([str(EDITOR), "-batchmode", "-quit", "-projectPath", str(PROJECT), "-executeMethod", "Zetori.Tools.Shaders.Assets.Editor.BundleBuilder.Build", "-logFile", str(log)])
    lines = [line for line in log.read_text(errors="replace").splitlines() if line.startswith("ZETORI") or "Shader error" in line or "error CS" in line]
    print("\n".join(dict.fromkeys(lines)))
    if result.returncode != 0:
        sys.exit(f"The shader build failed. See {log}.")
    TARGET.mkdir(parents=True, exist_ok=True)
    for name in BUNDLES:
        shutil.copyfile(PROJECT / "Build" / name, TARGET / name)
        print(f"Wrote {(TARGET / name).relative_to(ROOT)}")


if __name__ == "__main__":
    main()
