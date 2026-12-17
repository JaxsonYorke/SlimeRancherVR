"""
Turns on Unity's built-in OpenVR device in the *modding copy* of Slime Rancher.

Why: the retail game was built with no VR devices (BuildSettings.enabledVRDevices = []), so XRSettings.supportedDevices
is [None] and VR can't be started. The engine (Unity 2019.4) still contains the legacy VR code, so we
  1. add "OpenVR" to enabledVRDevices in SlimeRancher_Data/globalgamemanagers, and
  2. copy openvr_api.dll (from the game's own VRPlayground build) into SlimeRancher_Data/Plugins/x86_64.

Needs: pip install UnityPy   (use a venv; run with `python -I` since this parses game files)
Usage: python -I tools/enable_vr.py <GameDir>
Safe to re-run: always patches from globalgamemanagers.orig (created on first run).
"""
import os, shutil, sys
import UnityPy

DEVICES = ["OpenVR"]   # Don't add "Oculus": it needs a newer OVRPlugin.dll than the VRPlayground's 2018 one.

def main(game_dir):
    data = os.path.join(game_dir, "SlimeRancher_Data")
    ggm = os.path.join(data, "globalgamemanagers")
    orig = ggm + ".orig"
    if not os.path.exists(orig):
        shutil.copy2(ggm, orig)
        print("backed up ->", orig)

    env = UnityPy.load(orig)
    patched = False
    for obj in env.objects:
        if obj.type.name == "BuildSettings":
            tree = obj.read_typetree()
            print("enabledVRDevices:", tree["enabledVRDevices"], "->", DEVICES)
            tree["enabledVRDevices"] = DEVICES
            obj.save_typetree(tree)
            patched = True
    if not patched:
        sys.exit("BuildSettings object not found")
    with open(ggm, "wb") as f:
        f.write(env.file.save())

    plugins = os.path.join(data, "Plugins", "x86_64")
    src = os.path.join(game_dir, "VRPlayground", "SlimeRancher_Data", "Plugins", "openvr_api.dll")
    shutil.copy2(src, os.path.join(plugins, "openvr_api.dll"))
    print("patched", ggm, "and copied openvr_api.dll")

if __name__ == "__main__":
    main(sys.argv[1])
