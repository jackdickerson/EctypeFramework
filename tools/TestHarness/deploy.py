"""Builds the framework's dev tools build and the test harness, and installs both for
setup 1 of TEST-SCRIPT.md.

    python tools/TestHarness/deploy.py [--game-dir <Void Crew folder>] [--no-build]

Steps:
  1. Refuses while Void Crew is running (the game holds its plugin DLLs open).
  2. Moves VoidManager.dll from BepInEx/disabled back to BepInEx/plugins. Setup 1 runs with
     VoidManager, and the dev tools build will not compile without it in plugins.
  3. Builds the framework with -p:DevTools=true, then the harness against it.
  4. Checks the framework DLL carries the dev tools marker (AssemblyMetadata EctypeDevTools),
     so a release build is never installed by mistake.
  5. Copies EctypeFramework.dll and EctypeTestHarness.dll into BepInEx/plugins.
  6. Sets [Debug] VerboseLogging = true in BepInEx/config/jack.voidcrew.ectype.cfg.

The game folder is --game-dir, else VOID_CREW_DIR, else the Steam library that holds
steamapps/common/Void Crew.
"""

import argparse
import os
import re
import shutil
import subprocess
import sys

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
HARNESS = os.path.join(REPO, "tools", "TestHarness")
FRAMEWORK_DLL = os.path.join(REPO, "bin", "Release", "EctypeFramework.dll")
HARNESS_DLL = os.path.join(HARNESS, "bin", "Release", "EctypeTestHarness.dll")
DEV_MARKER = b"EctypeDevTools"


def fail(message):
    print("FAILED: " + message)
    sys.exit(1)


def steam_libraries():
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, r"Software\Valve\Steam") as key:
            steam = winreg.QueryValueEx(key, "SteamPath")[0]
    except OSError:
        steam = r"C:\Program Files (x86)\Steam"
    libraries = [os.path.normpath(steam)]
    vdf = os.path.join(steam, "steamapps", "libraryfolders.vdf")
    if os.path.isfile(vdf):
        with open(vdf, encoding="utf-8", errors="replace") as f:
            for path in re.findall(r'"path"\s+"([^"]+)"', f.read()):
                libraries.append(os.path.normpath(path.replace("\\\\", "\\")))
    return libraries


def find_game_dir(explicit):
    candidates = [explicit] if explicit else []
    if os.environ.get("VOID_CREW_DIR"):
        candidates.append(os.environ["VOID_CREW_DIR"])
    candidates += [os.path.join(lib, "steamapps", "common", "Void Crew") for lib in steam_libraries()]
    for c in candidates:
        if c and os.path.isfile(os.path.join(c, "Void Crew.exe")):
            return c
    fail("Void Crew not found; pass --game-dir. Looked in: " + "; ".join(c for c in candidates if c))


def game_running():
    out = subprocess.run(["tasklist", "/FI", "IMAGENAME eq Void Crew.exe", "/NH"],
                         capture_output=True, text=True).stdout
    return "Void Crew.exe" in out


def restore_voidmanager(bepinex):
    plugins = os.path.join(bepinex, "plugins")
    if (os.path.isfile(os.path.join(plugins, "VoidManager.dll")) or
            os.path.isfile(os.path.join(plugins, "VoidManager", "VoidManager.dll"))):
        print("VoidManager: already in plugins")
        return
    parked = os.path.join(bepinex, "disabled", "VoidManager.dll")
    if not os.path.isfile(parked):
        fail("VoidManager.dll is in neither plugins nor disabled; install VoidManager first")
    shutil.move(parked, os.path.join(plugins, "VoidManager.dll"))
    print("VoidManager: moved from disabled to plugins")


def build(cwd, *extra):
    cmd = ["dotnet", "build", "-c", "Release", "-nologo", "-v", "q"] + list(extra)
    print("build: " + " ".join(cmd) + "  (in " + os.path.relpath(cwd, REPO) + ")")
    if subprocess.run(cmd, cwd=cwd).returncode != 0:
        fail("build failed in " + cwd)


def set_verbose(config):
    if not os.path.isfile(config):
        fail(config + " not found; launch the game once with the framework installed to create it")
    with open(config, encoding="utf-8", newline="") as f:
        text = f.read()
    # Only the VerboseLogging key under [Debug], up to the next section header.
    pattern = re.compile(r"(^\[Debug\][^\[]*?^VerboseLogging\s*=\s*)(\w+)", re.M | re.S)
    match = pattern.search(text)
    if not match:
        fail("[Debug] VerboseLogging not found in " + config)
    if match.group(2).lower() == "true":
        print("VerboseLogging: already true")
        return
    with open(config, "w", encoding="utf-8", newline="") as f:
        f.write(text[:match.start(2)] + "true" + text[match.end(2):])
    print("VerboseLogging: false -> true")


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--game-dir", help="the Void Crew folder (holds Void Crew.exe)")
    parser.add_argument("--no-build", action="store_true", help="install the DLLs already built")
    args = parser.parse_args()

    game = find_game_dir(args.game_dir)
    bepinex = os.path.join(game, "BepInEx")
    plugins = os.path.join(bepinex, "plugins")
    print("game: " + game)
    if game_running():
        fail("Void Crew is running; quit it first")

    restore_voidmanager(bepinex)

    if not args.no_build:
        build(REPO, "-p:DevTools=true", "-p:VoidCrewDir=" + game)
        build(HARNESS, "-p:VoidCrewDir=" + game)

    for dll in (FRAMEWORK_DLL, HARNESS_DLL):
        if not os.path.isfile(dll):
            fail(dll + " not built")
    with open(FRAMEWORK_DLL, "rb") as f:
        if DEV_MARKER not in f.read():
            fail(FRAMEWORK_DLL + " is a release build; build it with -p:DevTools=true")

    for dll in (FRAMEWORK_DLL, HARNESS_DLL):
        shutil.copy2(dll, plugins)
        print("installed: " + os.path.basename(dll))

    set_verbose(os.path.join(bepinex, "config", "jack.voidcrew.ectype.cfg"))
    print("DONE. Launch the game; the log should read 'Joined Lobby' and '(dev tools build)'.")


if __name__ == "__main__":
    main()
