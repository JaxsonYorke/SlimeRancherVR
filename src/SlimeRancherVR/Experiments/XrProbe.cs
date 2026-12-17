using System;
using BepInEx.Configuration;
using UnityEngine.XR;

namespace SlimeRancherVR.Experiments
{
    // Reports what Unity's built-in VR support looks like in this build, and optionally tries to load a device.
    internal static class XrProbe
    {
        private static ConfigEntry<string> _tryLoadDevice;

        public static void Init(ConfigFile config)
        {
            _tryLoadDevice = config.Bind("Experiments", "TryLoadDevice", "",
                "Name of a VR device to try loading at startup (e.g. OpenVR, Oculus). Empty = just report, don't load.");
        }

        public static void Report(string when)
        {
            var log = Plugin.Log;
            log.LogInfo($"[XrProbe:{when}] loadedDeviceName='{XRSettings.loadedDeviceName}' enabled={XRSettings.enabled} isDeviceActive={XRSettings.isDeviceActive}");
            try
            {
                var devices = XRSettings.supportedDevices;
                log.LogInfo($"[XrProbe:{when}] supportedDevices ({devices?.Length ?? -1}): [{string.Join(", ", devices ?? new string[0])}]");
            }
            catch (Exception e) { log.LogWarning($"[XrProbe:{when}] supportedDevices threw: {e.GetType().Name}: {e.Message}"); }
            try { log.LogInfo($"[XrProbe:{when}] XRDevice.isPresent={XRDevice.isPresent} model='{XRDevice.model}'"); }
            catch (Exception e) { log.LogWarning($"[XrProbe:{when}] XRDevice threw: {e.GetType().Name}: {e.Message}"); }
        }

        public static void MaybeLoad()
        {
            var name = _tryLoadDevice.Value;
            if (string.IsNullOrWhiteSpace(name)) return;
            Plugin.Log.LogInfo($"[XrProbe] Trying XRSettings.LoadDeviceByName('{name}')...");
            try
            {
                XRSettings.LoadDeviceByName(name);
                Plugin.Log.LogInfo("[XrProbe] LoadDeviceByName returned (device switch completes next frame). Re-check with the report.");
            }
            catch (Exception e) { Plugin.Log.LogError($"[XrProbe] LoadDeviceByName failed: {e}"); }
        }
    }
}
