using Godot;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 本模组的共享常量与本地化表 ID。
/// </summary>
public static class BossContent
{
    /// <summary>模组 ID（需与 <c>CombineBosslnmod.json</c> 中的 id 一致）。</summary>
    public const string ModId = "CombineBosslnmod";

    /// <summary>
    /// 由 RitsuLib 注册的虚拟本地化表 ID，在初始化函数中被赋值。
    /// </summary>
    public static string LocTableId { get; set; } = "encounters";

    /// <summary>
    /// 诊断日志：仅写入 user://，便于排查立绘等运行时问题（不再写入桌面）。
    /// </summary>
    public static void WriteDiag(string message)
    {
        string line = $"[{System.DateTime.Now:HH:mm:ss}] {message}{System.Environment.NewLine}";
        try
        {
            System.IO.File.AppendAllText(ProjectSettings.GlobalizePath("user://combine_bossln_diag.txt"), line);
        }
        catch
        {
            // 诊断日志失败不影响游戏
        }
    }
}
