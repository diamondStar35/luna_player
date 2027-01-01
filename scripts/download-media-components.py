#!/usr/bin/env python3
"""Download Luna's pinned native media package into third-party."""

import os
from pathlib import Path
import shutil
import subprocess
import tempfile
from urllib.request import urlretrieve


RELEASE = "2027-01-01-26d96d4092-2c62e4fb9a"
PACKAGE = "mpv-dev-gpl-shared-x86_64-v2-20270101-git-7c970cd2fc.7z"
DESTINATION = Path(__file__).resolve().parents[1] / "third-party"


def main():
    seven_zip = shutil.which("7z") or str(
        Path(os.environ.get("ProgramFiles", "C:/Program Files")) / "7-Zip/7z.exe"
    )
    # The shared mpv SDK package also contains ffmpeg.exe and the FFmpeg DLLs.
    with tempfile.TemporaryDirectory(prefix="luna-media-") as temporary:
        workspace = Path(temporary)
        archive = workspace / PACKAGE
        print(f"Downloading {PACKAGE}", flush=True)
        urlretrieve(
            f"https://github.com/diamondStar35/mpv-winbuild/releases/download/{RELEASE}/{PACKAGE}",
            archive,
        )
        extracted = workspace / "extracted"
        subprocess.run([seven_zip, "x", "-y", f"-o{extracted}", str(archive)], check=True)
        shutil.copytree(extracted, DESTINATION, dirs_exist_ok=True)

    for name in ("libmpv-2.dll", "libmpv2.dll"):
        library = DESTINATION / name
        if library.is_file():
            library.replace(DESTINATION / "mpv.dll")
            break
    print(f"Installed native media components from release {RELEASE}.")


if __name__ == "__main__":
    main()
