using HarmonyLib;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// <see cref="EncounterModel.Title"/> 不是虚属性，无法在子类中覆写，
/// 因此通过 Harmony 拦截该 getter，为我们的 Boss 遭遇返回本地化名称。
/// </summary>
[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.Title), MethodType.Getter)]
internal static class EncounterTitlePatch
{
    private static bool Prefix(EncounterModel __instance, ref LocString __result)
    {
        if (__instance is CombineBosslnEncounter)
        {
            __result = new LocString(BossContent.LocTableId, "combine_boss_ln_encounter.title");
            return false;
        }
        return true;
    }
}
