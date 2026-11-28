using FilterByExample.Presentation;
using HarmonyLib;
using Verse;

namespace FilterByExample.Patches
{
    [HarmonyPatch(typeof(Game), nameof(Game.UpdatePlay))]
    internal static class StorageHighlightLifecyclePatch
    {
        private static void Postfix()
        {
            HighlightState.Update();
        }
    }
}
