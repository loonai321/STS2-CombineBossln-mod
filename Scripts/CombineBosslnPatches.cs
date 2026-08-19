using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 本模组补丁。
/// 说明：原"进阶10固定第二个 Boss"补丁会导致进入第三层地图时黑屏卡死，已移除。
/// CombineBoss 现在通过 ActEncounter 注册进入第三层（Glory）的 Boss 池，按概率刷新。
/// </summary>
internal static class CombineBosslnPatches
{
}

/// <summary>
/// 直接拦截 MonsterModel.CreateVisuals()，为 CombineBossln 提供沙漏立绘。
/// 这样不依赖 RitsuLib 的运行时工厂补丁是否生效，确保立绘一定能显示。
/// </summary>
[HarmonyPatch(typeof(MonsterModel), nameof(MonsterModel.CreateVisuals))]
internal static class CombineBosslnCreateVisualsPatch
{
    private static bool Prefix(MonsterModel __instance, ref NCreatureVisuals __result)
    {
        if (__instance is not CombineBossln)
        {
            return true; // 不是我们的 Boss，走原逻辑
        }

        // 记录诊断：确认补丁被调用
        BossContent.WriteDiag($"CreateVisualsPatch.Prefix called for {__instance.GetType().Name}");

        NCreatureVisuals? visuals = ((CombineBossln)__instance).BuildCreatureVisuals();
        if (visuals == null)
        {
            BossContent.WriteDiag("CreateVisualsPatch: BuildCreatureVisuals returned null");
            return true; // 构建失败，走默认逻辑
        }

        BossContent.WriteDiag("CreateVisualsPatch: visuals built OK");
        __result = visuals;
        return false; // 使用我们创建的立绘
    }
}
