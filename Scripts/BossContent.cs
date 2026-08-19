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

    // ===== 非门扉立绘大小倍率（可在 RitsuLib 设置界面调整，自动保存）=====
    public const float DefaultVisualScale = 1.2f;
    public const float MinVisualScale = 0.5f;
    public const float MaxVisualScale = 2.0f;

    public static float VisualScale = DefaultVisualScale;

    public static string VisualScaleText => VisualScale.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    public static void SetVisualScaleFromString(string? value)
    {
        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsed))
        {
            VisualScale = Math.Clamp(parsed, MinVisualScale, MaxVisualScale);
        }
        SaveVisualScale();
    }

    public static void SaveVisualScale()
    {
        try
        {
            System.IO.File.WriteAllText(ProjectSettings.GlobalizePath("user://combine_bossln_visual_scale.txt"), VisualScaleText);
        }
        catch
        {
            // 保存失败不影响游戏
        }
    }

    public static void LoadVisualScale()
    {
        try
        {
            string path = ProjectSettings.GlobalizePath("user://combine_bossln_visual_scale.txt");
            if (System.IO.File.Exists(path))
            {
                SetVisualScaleFromString(System.IO.File.ReadAllText(path));
            }
        }
        catch
        {
            // 读取失败使用默认值
        }
    }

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
