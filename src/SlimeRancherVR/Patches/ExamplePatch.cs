using HarmonyLib;

namespace SlimeRancherVR.Patches
{
    // Example Harmony patch: runs after the game's SceneContext.Start().
    // Delete or replace this once you have real patches. Find methods to patch by reading
    // Assembly-CSharp.dll in ILSpy.
    [HarmonyPatch(typeof(SceneContext), "Start")]
    internal static class SceneContext_Start_Patch
    {
        private static void Postfix()
        {
            Plugin.Log.LogInfo("SceneContext.Start finished - the ranch is loading.");
        }
    }
}
