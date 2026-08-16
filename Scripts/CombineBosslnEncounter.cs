using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;
using STS2RitsuLib.Scaffolding.Content;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 第三层（Glory）的 Boss 遭遇：CombineBoss（实验体门扉型女王沙漏）作为 Boss，
/// 并携带爪牙火炬头聚合体（TORCH_HEAD_AMALGAM）一同出场。
/// 站位与相机设置参照原版 Boss 女王（QueenBoss）：amalgam 在前、Boss 在后。
/// </summary>
public sealed class CombineBosslnEncounter : ModEncounterTemplate
{
    public override RoomType RoomType => RoomType.Boss;

    public override IReadOnlyList<string> Slots => ["amalgam", "combine_boss_ln"];

    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<CombineBossln>(), ModelDb.Monster<TorchHeadAmalgam>()];

    // 地图节点图标：使用 error.png（位于 images/combine_boss_map.png）。
    // 覆盖 BossNodePath 为基础路径（无扩展名），MapNodeAssetPaths 会自动补
    // combine_boss_map.png 和 combine_boss_map_outline.png。
    public override string BossNodePath => "res://CombineBosslnmod/images/combine_boss_map";

    public override MegaCrit.Sts2.Core.Bindings.MegaSpine.MegaSkeletonDataResource? BossNodeSpineResource => null;

    // 自定义遭遇战斗场景：用 Marker2D 定义怪物站位（参照女王 QueenBoss）
    // RunHistoryIconPath/Outline 修复地图刷新 Boss 时的黑屏（游戏会预加载 run_history 图标，
    // 若缺失会导致资源加载失败/卡死）。图标使用从门扉Mod提取的 Boss 图标。
    public override EncounterAssetProfile AssetProfile => new EncounterAssetProfile(
        EncounterScenePath: "res://CombineBosslnmod/visuals/combine_bossln_encounter.tscn",
        MapNodeAssetPaths: ["res://CombineBosslnmod/images/combine_boss_map.png", "res://CombineBosslnmod/images/combine_boss_map_outline.png"],
        RunHistoryIconPath: "res://CombineBosslnmod/images/combine_boss_history.png",
        RunHistoryIconOutlinePath: "res://CombineBosslnmod/images/combine_boss_history_outline.png");

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        return
        [
            (ModelDb.Monster<TorchHeadAmalgam>().ToMutable(), "amalgam"),
            (ModelDb.Monster<CombineBossln>().ToMutable(), "combine_boss_ln"),
        ];
    }

    // 参照原版 QueenBoss 的相机设置，保证与女王/火炬头的画面站位一致
    public override float GetCameraScaling()
    {
        return 0.9f;
    }

    public override Vector2 GetCameraOffset()
    {
        return Vector2.Down * 60f;
    }
}
