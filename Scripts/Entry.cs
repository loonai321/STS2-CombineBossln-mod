using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using STS2RitsuLib;
using STS2RitsuLib.Interop;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;

namespace CombineBosslnmod.Scripts;

// 必须要加的属性，用于注册 Mod。字符串和初始化函数命名一致。
[ModInitializer(nameof(Init))]
public class Entry
{
    // 你的 modid
    public const string ModId = BossContent.ModId;
    public static readonly MegaCrit.Sts2.Core.Logging.Logger Logger = RitsuLibFramework.CreateLogger(ModId);

    // 初始化函数
    public static void Init()
    {
        // 使得 tscn 可以加载自定义脚本
        var assembly = Assembly.GetExecutingAssembly();
        RitsuLibFramework.EnsureGodotScriptsRegistered(assembly, Logger);
        // 自动注册内容（类型发现管线）
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, assembly);
        BossContent.LoadVisualScale();

        // 诊断：确认立绘图片资源在 res:// 下是否可加载（写入日志便于排查）
        try
        {
            string imgPath = "res://CombineBosslnmod/images/hourglass.png";
            bool exists = ResourceLoader.Exists(imgPath);
            Logger.Info($"[CombineBossln] Diagnostic: {imgPath} exists={exists}");
            BossContent.WriteDiag($"Entry.Init: {imgPath} exists={exists}");
            if (exists)
            {
                var tex = ResourceLoader.Load<Texture2D>(imgPath);
                Logger.Info($"[CombineBossln] Diagnostic: texture loaded={(tex != null)}");
                BossContent.WriteDiag($"Entry.Init: texture loaded={(tex != null)}");
            }
        }
        catch (System.Exception ex)
        {
            Logger.Error($"[CombineBossln] Diagnostic exception: {ex}");
            BossContent.WriteDiag($"Entry.Init exception: {ex}");
        }


#pragma warning disable CS0168 // 旧诊断代码已注释，保留空 catch 避免改动结构
        try
        {
            // var monster = ModelDb.Monster<CombineBossln>();
            // bool isFactory = monster is STS2RitsuLib.Scaffolding.Content.IModCreatureVisualsFactory;
            // Logger.Info($"[CombineBossln] Diagnostic: CombineBossln is IModCreatureVisualsFactory={isFactory}");
            // BossContent.WriteDiag($"Entry.Init: CombineBossln is IModCreatureVisualsFactory={isFactory}");
        }
        catch (System.Exception ex)
        {
            // Logger.Error($"[CombineBossln] Monster diagnostic exception: {ex}");
            // BossContent.WriteDiag($"Entry.Init monster diag exception: {ex}");
        }
#pragma warning restore CS0168

        // 注册一个虚拟本地化表，用于 Boss 名称 / 遭遇名称
        var loc = RitsuLibFramework.CreateModLocalization(
            ModId,
            "content",
            resourceFolders: ["CombineBosslnmod.Localization"]);
        RitsuLibFramework.RegisterI18NLocTableBridge(ModId, loc);
        BossContent.LocTableId = RitsuLibFramework.GetI18NLocTableId(ModId);

        // 遭遇名称不是虚属性，用 Harmony 补丁拦截
        var harmony = new Harmony("sts2.loonai.CombineBosslnmod");
        harmony.PatchAll();

        // 注册内容：第三层（Glory）Boss
        RitsuLibFramework.CreateContentPack(ModId)
            .Monster<CombineBossln>()
            .Power<CombineBossAdaptablePower>()
            .Power<ScrutinyPower>()
            .Power<HungerPower>()
            .Power<GraspPower>()
            .Affliction<Devoured>()
            .Affliction<Weighted>()
            .ActEncounter<Glory, Boss>()
            .Apply();

        // 注册到 RitsuLib 的模组设置界面（设置 → Mods → CombineBosslnmod）
        RegisterModSettings();

        Logger.Info("CombineBosslnmod initialized - Act 3 boss '实验体门扉型女王沙漏' (CombineBossln) registered!");
    }

    private static void RegisterModSettings()
    {
        RitsuLibFramework.RegisterModSettings(
            ModId,
            page => page
                .WithTitle(ModSettingsText.Literal("实验体门扉型女王沙漏"))
                .WithModDisplayName(ModSettingsText.Literal("CombineBosslnmod"))
                .WithDescription(ModSettingsText.Literal("添加第三层 Boss「实验体门扉型女王沙漏」（CombineBossln）的三阶段挑战。"))
                .AddSection("about", section => section
                    .WithTitle(ModSettingsText.Literal("模组介绍"))
                    .AddParagraph("desc", ModSettingsText.Literal(
                        "本模组添加了第三层（Glory）Boss「实验体门扉型女王沙漏」（代码名 CombineBossln）。" +
                        "Boss 拥有三个阶段：阶段1（188 生命）、阶段2（388 生命）、阶段3（588 生命），" +
                        "每阶段被击败后都会以更高血量复活，并携带爪牙火炬头聚合体。" +
                        "Boss 会概率刷新在第三层的任意 Boss 地图，站位与大小参照原版女王与火炬头。")))
                .AddSection("visuals", section => section
                    .WithTitle(ModSettingsText.Literal("立绘设置"))
                    .AddString(
                        "visualScale",
                        ModSettingsText.Literal("非门扉立绘大小倍率"),
                        ModSettingsBindings.Callback<string>(
                            ModId,
                            "visual_scale",
                            () => BossContent.VisualScaleText,
                            value => BossContent.SetVisualScaleFromString(value),
                            BossContent.SaveVisualScale,
                            SaveScope.Global),
                        placeholder: ModSettingsText.Literal(BossContent.DefaultVisualScale.ToString("0.##")),
                        maxLength: 8,
                        description: ModSettingsText.Literal($"默认 {BossContent.DefaultVisualScale:0.##}，范围 {BossContent.MinVisualScale:0.##} ~ {BossContent.MaxVisualScale:0.##}，输入后自动保存"))));
    }
}