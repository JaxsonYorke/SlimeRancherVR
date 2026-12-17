using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace SlimeRancherVR
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        private void Awake()
        {
            Log = Logger;
            Log.LogInfo($"{PluginInfo.Name} {PluginInfo.Version} loaded. Unity {Application.unityVersion}");

            Experiments.XrProbe.Init(Config);
            Experiments.XrProbe.Report("Awake");
            Experiments.XrProbe.MaybeLoad();


            // Applies every [HarmonyPatch] class in this assembly (see Patches/ExamplePatch.cs).
            new Harmony(PluginInfo.Guid).PatchAll();

            SceneManager.sceneLoaded += (scene, mode) =>
            {
                Log.LogInfo($"Scene loaded: {scene.name}");
                if (scene.name == "MainMenu") Experiments.XrProbe.Report("MainMenu");
            };
        }
    }

    internal static class PluginInfo
    {
        public const string Guid = "com.jaxson.slimerancher.vr";
        public const string Name = "SlimeRancherVR";
        public const string Version = "0.1.0";
    }
}
