"""Build a ready-to-upload zip of the mod (Nexus Mods main file / GitHub Release asset).

    python tools/package.py [--no-build] [--out DIR]

1. Builds the DLL (dotnet build -c Release in src/RegabondMod; the output lands in FFT.Regabonds.Rebalance/).
2. Stages the mod folder in DIR/stage/FFT.Regabonds.Rebalance: every file git tracks there, plus the build output
   (FFT.Regabonds.Rebalance.dll, .deps.json, .runtimeconfig.json when present).
   Left out: Logs\\ (enable.txt is tracked for test runs: it is skipped), Config.json (each player's own settings), the dev switches in Tests\\ (only README.txt and
   hpcap.off.txt are tracked), and the files made from game files (snowy ground textures bg/textures/0*/, face part
   files face/textureparts/), which are not in git: the mod makes them from the player's own game files at the
   first encounter or battle (GameFiles.cs) and uses them from the next launch.
3. Zips it as DIR/RegaBalance-<ModVersion>.zip with the mod folder at the top, the layout Reloaded-II takes by drag and
   drop (or extract into Reloaded-II\\Mods).

Nothing is uploaded or released. DIR defaults to dist/ in the repo (git-ignored).
"""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MOD = "FFT.Regabonds.Rebalance"
BUILD_OUTPUT = [f"{MOD}.dll", f"{MOD}.deps.json", f"{MOD}.runtimeconfig.json"]
# must never ship, even if one ends up tracked by mistake
NEVER = ("/Logs/", "/Config.json", "/bg/textures/0", "/face/textureparts/")
TESTS_KEEP = {"README.txt", "hpcap.off.txt"}


def git(*args):
    return subprocess.run(["git", *args], cwd=ROOT, check=True, capture_output=True, text=True, encoding="utf-8").stdout


def sha(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--no-build", action="store_true", help="use the DLL already in the mod folder")
    ap.add_argument("--out", default=os.path.join(ROOT, "dist"))
    a = ap.parse_args()

    dirty = [l for l in git("status", "--porcelain", "--", MOD, "src").splitlines() if l.strip()]
    if dirty:
        print(f"warning: {len(dirty)} uncommitted change(s) in the mod or source; the zip holds the working copy:")
        for l in dirty[:10]:
            print("   ", l)

    if not a.no_build:
        r = subprocess.run(["dotnet", "build", "-c", "Release", "-nologo", "-v", "q"], cwd=os.path.join(ROOT, "src", "RegabondMod"))
        if r.returncode:
            sys.exit("build failed")

    cfg = json.load(open(os.path.join(ROOT, MOD, "ModConfig.json"), encoding="utf-8-sig"))
    version = cfg["ModVersion"]

    files = [p for p in git("ls-files", "-z", "--", MOD).split("\0") if p]
    files = [p for p in files if os.path.isfile(os.path.join(ROOT, p))]  # tracked but deleted in the working copy
    # Logs\enable.txt is tracked for test runs (it turns the battle logs on); players start with logging off
    skipped = [p for p in files if p.startswith(f"{MOD}/Logs/")]
    files = [p for p in files if p not in skipped]
    for p in skipped:
        print(f"left out (test logging): {p}")
    files += [f"{MOD}/{n}" for n in BUILD_OUTPUT if os.path.isfile(os.path.join(ROOT, MOD, n))]
    if f"{MOD}/{MOD}.dll" not in files:
        sys.exit("the DLL is missing: build first")
    bad = [p for p in files if any(n in "/" + p for n in NEVER)
           or (p.startswith(f"{MOD}/Tests/") and p.split("/")[-1] not in TESTS_KEEP)]
    if bad:
        sys.exit("refusing to package files that must not ship:\n  " + "\n  ".join(bad))

    stage = os.path.join(a.out, "stage")
    shutil.rmtree(stage, ignore_errors=True)
    for p in files:
        dst = os.path.join(stage, p)
        os.makedirs(os.path.dirname(dst), exist_ok=True)
        shutil.copy2(os.path.join(ROOT, p), dst)

    zpath = os.path.join(a.out, f"RegaBalance-{version}.zip")
    if os.path.exists(zpath):
        os.remove(zpath)
    with zipfile.ZipFile(zpath, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for p in sorted(files):
            z.write(os.path.join(stage, p), p)

    size = sum(os.path.getsize(os.path.join(stage, p)) for p in files)
    print(f"{zpath}: {len(files)} files, {size / 1e6:.1f} MB unpacked, {os.path.getsize(zpath) / 1e6:.1f} MB zipped")
    print(f"version {version}; DLL sha256 {sha(os.path.join(stage, MOD, MOD + '.dll'))[:16]}")
    print("not included: Logs, Config.json, Tests switches; snowy ground textures and face part files (the mod makes them on first run)")


if __name__ == "__main__":
    main()
