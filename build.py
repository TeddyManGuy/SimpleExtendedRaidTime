"""Builds the ExtendedRaidTime mod and installs it into your SPT folder.

Usage:
    python build.py "C:\\SPT"
or run it with no folder and it will ask you for one.
"""

import shutil
import subprocess
import sys
from pathlib import Path

MOD_NAME = "ExtendedRaidTime"
PROJECT_FOLDER = Path(__file__).resolve().parent


def stop(message):
    """Print a message and end the script."""
    print("\nSTOPPED:", message)
    sys.exit(1)


def get_game_folder():
    """Get the SPT folder from the command line, or ask for it."""
    if len(sys.argv) > 1:
        text = sys.argv[1]
    else:
        text = input("Path to your SPT folder (the one that contains BepInEx): ")
    return Path(text.strip().strip('"')).resolve()


def check_game_folder(game):
    """Make sure everything the build needs is in the SPT folder."""
    if not (game / "BepInEx" / "core" / "BepInEx.Unity.IL2CPP.dll").exists():
        stop(f"{game} doesn't look like an SPT 5.0 folder.")
    if not (game / "BepInEx" / "plugins" / "sptushonka" / "SPTushonka.Reflection.dll").exists():
        stop("SPT's own plugins are missing from BepInEx/plugins/sptushonka.")
    if not (game / "BepInEx" / "interop" / "Assembly-CSharp.dll").exists():
        stop("BepInEx/interop is empty. Start SPT once, get to the main menu, close it, then try again.")


def check_dotnet():
    """Make sure the .NET 10 SDK (or newer) is installed."""
    help_text = "Install the .NET 10 SDK (not just the Runtime) from https://dotnet.microsoft.com/download"
    if shutil.which("dotnet") is None:
        stop(help_text)
    result = subprocess.run(["dotnet", "--list-sdks"], capture_output=True, text=True)
    # Each line looks like: 10.0.116 [C:\Program Files\dotnet\sdk]
    versions = [int(line.split(".")[0]) for line in result.stdout.splitlines() if line[:1].isdigit()]
    if not versions or max(versions) < 10:
        stop(help_text)


def main():
    game = get_game_folder()
    check_game_folder(game)
    check_dotnet()

    print("Building...")
    output = PROJECT_FOLDER / "output"
    result = subprocess.run([
        "dotnet", "build", str(PROJECT_FOLDER / f"{MOD_NAME}.csproj"),
        "-c", "Release", "-o", str(output), f"-p:GameDir={game}",
    ])
    if result.returncode != 0:
        stop("The build failed. The lines above that say 'error' explain why.")

    destination = game / "BepInEx" / "plugins" / MOD_NAME
    destination.mkdir(parents=True, exist_ok=True)
    try:
        shutil.copy2(output / f"{MOD_NAME}.dll", destination)
    except PermissionError:
        stop("Couldn't copy the mod. Close the game and try again.")

    print(f"\nDone! Installed to {destination}")


if __name__ == "__main__":
    main()
