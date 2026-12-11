using HarmonyLib;
using UserSettings.ServerSpecific;

namespace XpSystem.Patches;

[HarmonyPatch(typeof(ServerSpecificSettingsSync), nameof(ServerSpecificSettingsSync.SendToPlayer), [typeof(ReferenceHub), typeof(ServerSpecificSettingBase[]), typeof(int?)])]
internal static class SendToPlayerOrderPatch
{
    private static void Prefix(ref ServerSpecificSettingBase[] __1)
    {
        XpInfoMenu.MoveToFront(ref __1);
    }
}
