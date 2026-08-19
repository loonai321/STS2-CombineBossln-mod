using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Scaffolding.Content;
using STS2RitsuLib.Scaffolding.Godot;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 第三层（Glory）Boss：究级混合怪（代码名 CombineBossln）。
/// 拥有三个阶段（血量递增），击败当前阶段后进入下一阶段并复活，
/// 行为机制参考 Boss 实验体（TEST_SUBJECT）、永世沙漏（AEONGLASS）、
/// 女王（QUEEN）等，并携带爪牙火炬头聚合体（TORCH_HEAD_AMALGAM）。
/// </summary>
public sealed class CombineBossln : ModMonsterTemplate
{
    // ===== 阶段血量（初始难度 → 进阶 ToughEnemies）=====
    public int Phase1Hp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 212, 188);
    public int Phase2Hp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 436, 388);
    public int Phase3Hp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 660, 588);

    // ===== 伤害（初始难度 → 进阶 DeadlyEnemies）=====
    private int HungerBiteDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 36, 30);      // 阶段1 撕咬 30
    private int EyeLaserDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 14, 12);        // 激光每击 12
    private int BurningDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);         // 燃烧每击 10
    private int Phase3BiteDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);      // 阶段3 撕咬每击 10
    private int Phase3LaserDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 52, 45);     // 阶段3 激光 45

    private const int LaserBlock = 33;                 // 眼部激光获得的格挡
    private const int Phase1LaserHits = 4;
    private const int Phase1BurnHits = 2;
    private const int Phase3BiteHits = 3;
    private const int Phase3BurnBaseHits = 4;
    private const int Phase2RepeatBaseHits = 3;        // 阶段2 行为 (3+N) 次的基础次数
    private const int Phase3BurnShuffleBurns = 5;      // 阶段3 燃烧洗入的灼伤数

    // ===== 阶段初始 Buff 层数 =====
    private const int Phase1Enrage = 3;
    private const int Phase1WitheringPresence = 10;
    private const int Phase2WitheringPresence = 8;
    private const int Phase3WitheringPresence = 8;

    // ===== 阶段转移 / 行为计数 =====
    // ===== 门扉开场（仿 DoormakerMod：先以“门扉???”无敌形态出现，第一回合后揭示本体）=====
    private decimal _originalHp;
    private bool _isPortalOpen;
    private string _currentVisualFile = "door_maker_placeholder_1.png";

    private int _respawns;
    private bool _isReviving;
    private int _biteUseCount;
    private int _laserUseCount;
    private int _burnUseCount;
    private int _witherUpgradeCount;
    private int _additionalStrength;
    private MoveState? _deadState;

    // ===== 回合额外效果 =====
    private int _nextScheduledEffectRound = 1;
    // (已移除第一回合硬化外壳)

    // ===== 基础属性 =====
    public override LocString Title => _isPortalOpen
        ? new LocString(BossContent.LocTableId, "combine_boss_ln.name")
        : new LocString(BossContent.LocTableId, "combine_boss_door.name");

    public override int MinInitialHp => Phase1Hp;

    public override int MaxInitialHp => Phase1Hp;

    public override bool HasDeathSfx => false;

    public override bool ShouldDisappearFromDoom => Respawns >= 2;

    private int Respawns
    {
        get => _respawns;
        set
        {
            AssertMutable();
            _respawns = value;
        }
    }

    private bool IsReviving
    {
        get => _isReviving;
        set
        {
            AssertMutable();
            _isReviving = value;
        }
    }

    private int BiteUseCount { get => _biteUseCount; set { AssertMutable(); _biteUseCount = value; } }
    private int LaserUseCount { get => _laserUseCount; set { AssertMutable(); _laserUseCount = value; } }
    private int BurnUseCount { get => _burnUseCount; set { AssertMutable(); _burnUseCount = value; } }

    private int WitherUpgradeCount
    {
        get => _witherUpgradeCount;
        set
        {
            AssertMutable();
            _witherUpgradeCount = value;
        }
    }

    private int AdditionalStrength
    {
        get => _additionalStrength;
        set
        {
            AssertMutable();
            _additionalStrength = value;
        }
    }

    private int IncreasingIntensityTotalStrength => 3 + AdditionalStrength;

    private MoveState DeadState
    {
        get => _deadState!;
        set
        {
            AssertMutable();
            _deadState = value;
        }
    }

    // ===== 入场 =====
    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        _originalHp = Creature.MaxHp;
        await PowerCmd.Apply<CombineBossAdaptablePower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
        await ApplyPhaseBuffs();
        await CreatureCmd.SetMaxAndCurrentHp(Creature, 999999999m);
        Creature.HpDisplay = (HpDisplay)2;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        // 若有可转换阶段，死亡由 CombineBossAdaptablePower 接管进入复活流程。
        return Task.CompletedTask;
    }

    /// <summary>阶段死亡的触发入口（由 CombineBossAdaptablePower 调用）。</summary>
    public async Task TriggerDeadState()
    {
        IsReviving = true;
        await CreatureCmd.TriggerAnim(Creature, "DeadTrigger", 0f);
        SetMoveImmediate(DeadState, forceTransition: true);
    }

    // ===== 移动状态机 =====
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var states = new List<MonsterState>();

        DeadState = new MoveState("COMBINE_RESURRECT_MOVE", ResurrectMove, new HealIntent(), new BuffIntent())
        {
            MustPerformOnceBeforeTransitioning = true
        };

        // 门扉开场：只有刚进入战斗的第一个行为会执行，随后进入阶段1循环
        MoveState doorOpen = new MoveState("COMBINE_DOOR_OPEN_MOVE", DoorOpenMove, new SummonIntent());

        // 阶段1（初始）
        MoveState p1Bite = new MoveState("HUNGER_BITE_MOVE", HungerBiteMove, new SingleAttackIntent(HungerBiteDamage), new DebuffIntent());
        MoveState p1Laser = new MoveState("EYE_LASER_MOVE", EyeLaserMove, new MultiAttackIntent(EyeLaserDamage, Phase1LaserHits), new DefendIntent());
        MoveState p1Burn = new MoveState("BURNING_MOVE", BurningMove, new MultiAttackIntent(BurningDamage, Phase1BurnHits), new StatusIntent(1), new BuffIntent(), new DefendIntent());

        doorOpen.FollowUpState = p1Bite;

        // 阶段2
        MoveState p2Bite = new MoveState("HUNGER_BITE_PLUS_MOVE", HungerBitePlusMove, new MultiAttackIntent(BurningDamage, () => Phase2RepeatBaseHits + BiteUseCount), new DebuffIntent());
        MoveState p2Laser = new MoveState("EYE_LASER_PLUS_MOVE", EyeLaserPlusMove, new MultiAttackIntent(BurningDamage, () => Phase2RepeatBaseHits + LaserUseCount), new DefendIntent());
        MoveState p2Burn = new MoveState("BURNING_PLUS_MOVE", BurningPlusMove, new MultiAttackIntent(BurningDamage, () => Phase2RepeatBaseHits + BurnUseCount), new StatusIntent(1), new BuffIntent(), new DefendIntent());

        // 阶段3
        MoveState p3Bite = new MoveState("HUNGER_BITE_PLUSPRO_MOVE", HungerBitePlusProMove, new MultiAttackIntent(Phase3BiteDamage, Phase3BiteHits), new DebuffIntent());
        MoveState p3Laser = new MoveState("EYE_LASER_PLUSPRO_MOVE", EyeLaserPlusProMove, new SingleAttackIntent(Phase3LaserDamage), new DefendIntent());
        MoveState p3Burn = new MoveState("BURNING_PLUSPRO_MOVE", BurningPlusProMove, new MultiAttackIntent(BurningDamage, () => Phase3BurnBaseHits + BurnUseCount), new StatusIntent(1), new BuffIntent(), new DefendIntent());

        // 各阶段内部循环：撕咬 → 激光 → 燃烧 → 撕咬 …
        p1Bite.FollowUpState = p1Laser;
        p1Laser.FollowUpState = p1Burn;
        p1Burn.FollowUpState = p1Bite;
        p2Bite.FollowUpState = p2Laser;
        p2Laser.FollowUpState = p2Burn;
        p2Burn.FollowUpState = p2Bite;
        p3Bite.FollowUpState = p3Laser;
        p3Laser.FollowUpState = p3Burn;
        p3Burn.FollowUpState = p3Bite;

        // 复活后按当前阶段分支到对应阶段的行为
        ConditionalBranchState phaseBranch = new ConditionalBranchState("COMBINE_PHASE_BRANCH");
        DeadState.FollowUpState = phaseBranch;
        phaseBranch.AddState(p2Bite, () => Respawns == 1);
        phaseBranch.AddState(p3Bite, () => Respawns >= 2);

        states.Add(DeadState);
        states.Add(doorOpen);
        states.Add(p1Bite);
        states.Add(p1Laser);
        states.Add(p1Burn);
        states.Add(p2Bite);
        states.Add(p2Laser);
        states.Add(p2Burn);
        states.Add(p3Bite);
        states.Add(p3Laser);
        states.Add(p3Burn);
        states.Add(phaseBranch);
        return new MonsterMoveStateMachine(states, doorOpen);
    }

    // ===== 门扉开场行为：第一回合揭示本体并恢复正常血量 =====
    private async Task DoorOpenMove(IReadOnlyList<Creature> targets)
    {
        UpdateVisual("door_maker_placeholder_1.png");
        _isPortalOpen = true;
        await CreatureCmd.SetMaxAndCurrentHp(Creature, _originalHp);
        Creature.HpDisplay = (HpDisplay)0;
        // 门扉结束后直接预切到下一行为：饥饿撕咬
        await PrepareVisualAndBuffForMove("HUNGER_BITE_MOVE");
    }

    // ===== 阶段 Buff =====
    private async Task ApplyPhaseBuffs()
    {
        var ctx = new ThrowingPlayerChoiceContext();
        switch (Respawns)
        {
            case 0:
                await PowerCmd.Apply<EnragePower>(ctx, Creature, Phase1Enrage, Creature, null);
                await ApplyWitheringPresence(Phase1WitheringPresence);
                break;
            case 1:
                await RemovePowerIfPresent<EnragePower>();
                await ApplyWitheringPresence(Phase2WitheringPresence);
                await PowerCmd.Apply<PainfulStabsPower>(ctx, Creature, 1m, Creature, null);
                break;
            default:
                await RemovePowerIfPresent<PainfulStabsPower>();
                await ApplyWitheringPresence(Phase3WitheringPresence);
                await PowerCmd.Apply<NemesisPower>(ctx, Creature, 1m, Creature, null);
                break;
        }
    }

    private async Task ApplyWitheringPresence(int amount)
    {
        await RemovePowerIfPresent<WitheringPresencePower>();
        foreach (Creature opponent in CombatState.GetOpponentsOf(Creature))
        {
            WitheringPresencePower power = (WitheringPresencePower)ModelDb.Power<WitheringPresencePower>().ToMutable();
            power.Target = opponent;
            await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), power, Creature, amount, Creature, null);
        }
    }

    private async Task RemovePowerIfPresent<TPower>() where TPower : PowerModel
    {
        if (Creature.HasPower<TPower>())
        {
            await PowerCmd.Remove<TPower>(Creature);
        }
    }

    // ===== 复活（阶段转换）=====
    private async Task ResurrectMove(IReadOnlyList<Creature> targets)
    {
        Respawns++;
        await CreatureCmd.TriggerAnim(Creature, "RespawnTrigger", 0f);
        await Cmd.Wait(1.2f);
        if (Creature.GetPower<CombineBossAdaptablePower>() is { } adaptable)
        {
            adaptable.DoRevive();
        }
        IsReviving = false;
        switch (Respawns)
        {
            case 1:
                await Revive(Phase2Hp);
                await ApplyPhaseBuffs();
                break;
            case 2:
                await Revive(Phase3Hp);
                await ApplyPhaseBuffs();
                await PowerCmd.Remove<CombineBossAdaptablePower>(Creature); // 第三阶段不再复活
                break;
        }
        // 复活后预切到新阶段的第一行为
        await PrepareVisualAndBuffForMove(Respawns == 1 ? "HUNGER_BITE_PLUS_MOVE" : "HUNGER_BITE_PLUSPRO_MOVE");
    }

    private async Task Revive(int baseRespawnHp)
    {
        AssertMutable();
        decimal scaledHp = Creature.ScaleHpForMultiplayer(baseRespawnHp, CombatState.Encounter, CombatState.Players.Count, CombatState.RunState.CurrentActIndex);
        await CreatureCmd.SetMaxHp(Creature, scaledHp);
        await CreatureCmd.Heal(Creature, scaledHp);
    }

    // ===== 临时行为 Buff 管理（行为结束时消失，施加在 Boss 自己身上）=====
    private IEnumerable<Creature> Opponents(IReadOnlyList<Creature> targets)
    {
        return targets.Where(t => t != null && t.IsPlayer);
    }

    private async Task RemoveTransientBuffs(IReadOnlyList<Creature> targets, bool keepCurrentMoveBuff = true)
    {
        string? moveId = keepCurrentMoveBuff ? NextMove?.Id : null;
        bool keepHunger = moveId is "HUNGER_BITE_MOVE" or "HUNGER_BITE_PLUS_MOVE" or "HUNGER_BITE_PLUSPRO_MOVE";
        bool keepScrutiny = moveId is "EYE_LASER_MOVE" or "EYE_LASER_PLUS_MOVE" or "EYE_LASER_PLUSPRO_MOVE";
        bool keepGrasp = moveId is "BURNING_MOVE" or "BURNING_PLUS_MOVE" or "BURNING_PLUSPRO_MOVE";
        // 饥饿/细看/紧握 是加在 Boss 自己身上的 buff（效果作用于玩家）
        if (!keepHunger && Creature.HasPower<HungerPower>())
        {
            await PowerCmd.Remove(Creature.GetPower<HungerPower>());
        }
        if (!keepScrutiny && Creature.HasPower<ScrutinyPower>())
        {
            await PowerCmd.Remove(Creature.GetPower<ScrutinyPower>());
        }
        if (!keepGrasp && Creature.HasPower<GraspPower>())
        {
            await PowerCmd.Remove(Creature.GetPower<GraspPower>());
        }
    }

    // 在敌方回合开始时，根据“将要打出”的行为给 Boss 上对应的临时正面 buff
    private async Task PrepareVisualAndBuffForMove(string moveId)
    {
        var opponents = CombatState.GetOpponentsOf(Creature);
        await RemoveTransientBuffs(opponents, keepCurrentMoveBuff: false);
        switch (moveId)
        {
            case "HUNGER_BITE_MOVE":
            case "HUNGER_BITE_PLUS_MOVE":
            case "HUNGER_BITE_PLUSPRO_MOVE":
                await ApplyHunger(opponents);
                UpdateVisual(moveId switch
                {
                    "HUNGER_BITE_MOVE" => "11.png",
                    "HUNGER_BITE_PLUS_MOVE" => "21.png",
                    _ => "31.png",
                });
                break;
            case "EYE_LASER_MOVE":
            case "EYE_LASER_PLUS_MOVE":
            case "EYE_LASER_PLUSPRO_MOVE":
                await ApplyScrutiny(opponents);
                UpdateVisual(moveId switch
                {
                    "EYE_LASER_MOVE" => "12.png",
                    "EYE_LASER_PLUS_MOVE" => "22.png",
                    _ => "32.png",
                });
                break;
            case "BURNING_MOVE":
            case "BURNING_PLUS_MOVE":
            case "BURNING_PLUSPRO_MOVE":
                await ApplyGrasp(opponents);
                UpdateVisual(moveId switch
                {
                    "BURNING_MOVE" => "13.png",
                    "BURNING_PLUS_MOVE" => "23.png",
                    _ => "33.png",
                });
                break;
        }
    }

    private async Task ApplyHunger(IReadOnlyList<Creature> targets)
    {
        // 饥饿 buff 施加给 CombineBoss 自己（效果是让玩家打出的攻击/技能牌被消耗）
        await PowerCmd.Apply<HungerPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task ApplyScrutiny(IReadOnlyList<Creature> targets)
    {
        // 细看 buff 施加给 CombineBoss 自己（效果是阻止玩家正常抽牌）
        await PowerCmd.Apply<ScrutinyPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    private async Task ApplyGrasp(IReadOnlyList<Creature> targets)
    {
        // 紧握 buff 施加给 CombineBoss 自己
        await PowerCmd.Apply<GraspPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
    }

    // ===== 凋萎升级（同 Aeonglass 的 IncreasingIntensity）=====
    private async Task IncreaseWitherIntensity(IReadOnlyList<Creature> targets)
    {
        foreach (Creature target in targets)
        {
            if (target.Player?.PlayerCombatState == null)
            {
                continue;
            }
            foreach (CardModel card in target.Player.PlayerCombatState.AllCards)
            {
                if (card is Wither wither)
                {
                    wither.FakeUpgrade();
                }
            }
        }
        WitherUpgradeCount++;
        await CardPileCmd.AddToCombatAndPreview<Wither>(targets, PileType.Discard, 1, null);
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, IncreasingIntensityTotalStrength, Creature, null);
        AdditionalStrength++;
    }

    // ===== 火炬头聚合体：死亡则召唤，否则加力量 =====
    private async Task HandleAmalgam(int strengthAmount)
    {
        Creature? amalgam = CombatState.Enemies.FirstOrDefault(c => c != null && c.Monster is TorchHeadAmalgam && c.IsAlive);
        if (amalgam == null)
        {
            await CreatureCmd.Add<TorchHeadAmalgam>(CombatState, "amalgam");
        }
        else
        {
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), amalgam, strengthAmount, Creature, null);
        }
    }

    // ===== 阶段1 行为 =====
    private async Task HungerBiteMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyHunger(targets);
        await DamageCmd.Attack(HungerBiteDamage).FromMonster(this).WithAttackerAnim("Attack", 0.4f).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await PrepareVisualAndBuffForMove("EYE_LASER_MOVE");
    }

    private async Task EyeLaserMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyScrutiny(targets);
        await DamageCmd.Attack(EyeLaserDamage).WithHitCount(Phase1LaserHits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await CreatureCmd.GainBlock(Creature, LaserBlock, ValueProp.Move, null);
        await PrepareVisualAndBuffForMove("BURNING_MOVE");
    }

    private async Task BurningMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyGrasp(targets);
        await DamageCmd.Attack(BurningDamage).WithHitCount(Phase1BurnHits).FromMonster(this)
            .WithAttackerAnim("Cast", 0.6f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await IncreaseWitherIntensity(targets);
        await HandleAmalgam(1);
        await PowerCmd.Apply<PlatingPower>(new ThrowingPlayerChoiceContext(), Creature, 5m, Creature, null);
        await PrepareVisualAndBuffForMove("HUNGER_BITE_MOVE");
    }

    // ===== 阶段2 行为 =====
    private async Task HungerBitePlusMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyHunger(targets);
        int hits = Phase2RepeatBaseHits + BiteUseCount;
        await DamageCmd.Attack(BurningDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.4f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        BiteUseCount++;
        await PrepareVisualAndBuffForMove("EYE_LASER_PLUS_MOVE");
    }

    private async Task EyeLaserPlusMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyScrutiny(targets);
        int hits = Phase2RepeatBaseHits + LaserUseCount;
        await DamageCmd.Attack(BurningDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await CreatureCmd.GainBlock(Creature, LaserBlock, ValueProp.Move, null);
        LaserUseCount++;
        await PrepareVisualAndBuffForMove("BURNING_PLUS_MOVE");
    }

    private async Task BurningPlusMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyGrasp(targets);
        int hits = Phase2RepeatBaseHits + BurnUseCount;
        await DamageCmd.Attack(BurningDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Cast", 0.6f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await IncreaseWitherIntensity(targets);
        await HandleAmalgam(2);
        await PowerCmd.Apply<PlatingPower>(new ThrowingPlayerChoiceContext(), Creature, 10m, Creature, null);
        BurnUseCount++;
        await PrepareVisualAndBuffForMove("HUNGER_BITE_PLUS_MOVE");
    }

    // ===== 阶段3 行为 =====
    private async Task HungerBitePlusProMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyHunger(targets);
        await DamageCmd.Attack(Phase3BiteDamage).WithHitCount(Phase3BiteHits).FromMonster(this)
            .WithAttackerAnim("Attack", 0.4f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await PrepareVisualAndBuffForMove("EYE_LASER_PLUSPRO_MOVE");
    }

    private async Task EyeLaserPlusProMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyScrutiny(targets);
        await DamageCmd.Attack(Phase3LaserDamage).FromMonster(this)
            .WithAttackerAnim("Attack", 0.5f).WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        await CreatureCmd.GainBlock(Creature, LaserBlock, ValueProp.Move, null);
        await PrepareVisualAndBuffForMove("BURNING_PLUSPRO_MOVE");
    }

    private async Task BurningPlusProMove(IReadOnlyList<Creature> targets)
    {
        await RemoveTransientBuffs(targets);
        await ApplyGrasp(targets);
        int hits = Phase3BurnBaseHits + BurnUseCount;
        await DamageCmd.Attack(BurningDamage).WithHitCount(hits).FromMonster(this)
            .WithAttackerAnim("Cast", 0.6f).OnlyPlayAnimOnce().WithHitFx("vfx/vfx_attack_blunt").Execute(null);
        // 洗入 5 张灼伤
        await CardPileCmd.AddToCombatAndPreview<Burn>(targets, PileType.Discard, Phase3BurnShuffleBurns, null);
        // 固定获得 3 点力量
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Creature, 3m, Creature, null);
        await IncreaseWitherIntensity(targets);
        await HandleAmalgam(3);
        await PowerCmd.Apply<PlatingPower>(new ThrowingPlayerChoiceContext(), Creature, 15m, Creature, null);
        BurnUseCount++;
        await PrepareVisualAndBuffForMove("HUNGER_BITE_PLUSPRO_MOVE");
    }

    // ===== 指定回合额外效果（与阶段无关；被眩晕/无法行动时延迟至下回合）=====
    private bool CanActThisTurn()
    {
        if (!Creature.IsAlive || IsReviving)
        {
            return false;
        }
        // 被击晕时 NextMove 会是 STUNNED 状态
        return NextMove?.Id != MonsterModel.stunnedMoveId;
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Enemy)
        {
            return;
        }
        if (!participants.Contains(Creature))
        {
            return;
        }
        if (!CanActThisTurn())
        {
            return; // 无法发动 → 延迟到下一回合再尝试
        }
        // 临时 buff/立绘改为在上一行为结束时预先切换到下一行为
        if (combatState.RoundNumber < _nextScheduledEffectRound)
        {
            return;
        }

        var opponents = CombatState.GetOpponentsOf(Creature);
        switch (_nextScheduledEffectRound)
        {
            case 1:
                // 已按需求移除第一回合硬化外壳
                // 不再记录硬化外壳
                break;
            case 2:
                await PowerCmd.Apply<ChainsOfBindingPower>(choiceContext, opponents, 3m, Creature, null);
                break;
            case 3:
                await PowerCmd.Apply<FrailPower>(choiceContext, opponents, 99m, Creature, null);
                await PowerCmd.Apply<WeakPower>(choiceContext, opponents, 99m, Creature, null);
                await PowerCmd.Apply<VulnerablePower>(choiceContext, opponents, 99m, Creature, null);
                break;
        }
        _nextScheduledEffectRound++;
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        await Task.CompletedTask;
        if (side != CombatSide.Enemy)
        {
            return;
        }
        // 已移除：第一回合硬化外壳
        {
            return;
        }
        // _hardenedShellApplied = false;
        // if (Creature.HasPower<HardenedShellPower>())
        {
            // await PowerCmd.Remove<HardenedShellPower>(Creature);
        }
    }

    // ===== 新生成的凋萎卡牌对齐当前升级等级 =====
    public override Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
    {
        if (card is Wither wither)
        {
            for (int i = 0; i < WitherUpgradeCount; i++)
            {
                wither.FakeUpgrade();
            }
        }
        return Task.CompletedTask;
    }

    // ===== 形象：使用沙漏.png 立绘（Sprite2D 非 Spine）=====
    // 通过 RitsuLib 的 MonsterCreatureVisualsRuntimeFactoryPatch 补丁被调用。
    // 若补丁未生效，游戏会 fallback 到默认 VisualsPath。
    protected override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        return BuildCreatureVisuals();
    }

    private string GetVisualPath(string fileName)
    {
        return $"res://CombineBosslnmod/images/{fileName}";
    }

    private Texture2D? LoadVisualTexture(string fileName)
    {
        string resPath = GetVisualPath(fileName);
        if (ResourceLoader.Exists(resPath))
        {
            return ResourceLoader.Load<Texture2D>(resPath);
        }

        // 开发期兜底：直接从素材输出目录加载（仅本机有效；正式发布应把图片放进 res://）
        string absPath = $"D:/Desktop/project/sts2mod/symod/Combinebosspicture/out/{fileName}";
        try
        {
            if (System.IO.File.Exists(absPath))
            {
                var image = new Image();
                if (image.Load(absPath) == Error.Ok)
                {
                    return ImageTexture.CreateFromImage(image);
                }
            }
        }
        catch
        {
            // 忽略外部路径加载失败
        }
        return null;
    }

    private float GetVisualScaleMultiplier(string fileName)
    {
        return fileName == "door_maker_placeholder_1.png" ? 1f : BossContent.VisualScale;
    }

    private void UpdateVisual(string fileName)
    {
        _currentVisualFile = fileName;
        Texture2D? texture = LoadVisualTexture(fileName);
        if (texture == null)
        {
            return;
        }

        try
        {
            NCombatRoom? room = NCombatRoom.Instance;
            NCreature? node = room?.GetCreatureNode(Creature);
            Sprite2D? sprite = node?.Visuals?.GetNodeOrNull<Sprite2D>("Visuals");
            if (sprite != null)
            {
                sprite.Texture = texture;
                Vector2 size = texture.GetSize();
                float targetHeight = 497f * GetVisualScaleMultiplier(fileName);
                float scale = targetHeight / size.Y;
                Vector2 scaled = size * scale;
                sprite.Scale = new Vector2(scale, scale);
                sprite.Position = new Vector2(0f, -scaled.Y * 0.5f);

                Control? bounds = node?.Visuals?.GetNodeOrNull<Control>("Bounds");
                if (bounds != null)
                {
                    bounds.Position = new Vector2(-scaled.X * 0.5f, -scaled.Y);
                    bounds.Size = scaled;
                }

                Marker2D? center = node?.Visuals?.GetNodeOrNull<Marker2D>("CenterPos");
                if (center != null)
                {
                    center.Position = new Vector2(0f, -scaled.Y * 0.48f);
                }

                Marker2D? intent = node?.Visuals?.GetNodeOrNull<Marker2D>("IntentPos");
                if (intent != null)
                {
                    intent.Position = new Vector2(0f, -scaled.Y * 1.11f);
                }
            }
        }
        catch
        {
            // 立绘热切换失败不影响战斗逻辑
        }
    }

    /// <summary>
    /// 构建沙漏立绘（非 Spine Sprite2D）。供 RitsuLib 补丁与本模组自带的
    /// CreateVisuals 补丁共用，确保立绘一定能显示。
    /// </summary>
    public NCreatureVisuals? BuildCreatureVisuals()
    {
        string imagePath = GetVisualPath(_currentVisualFile);
        string diag = $"BuildCreatureVisuals called. path={imagePath}";
        bool exists = ResourceLoader.Exists(imagePath);
        diag += $" exists={exists}";
        Entry.Logger.Info($"[CombineBossln] BuildCreatureVisuals: path={imagePath} exists={exists}");
        Texture2D? texture = LoadVisualTexture(_currentVisualFile) ?? ResourceLoader.Load<Texture2D>("res://CombineBosslnmod/images/combine_boss_ln.png");
        diag += $" loaded={(texture != null)}";
        if (texture == null)
        {
            diag += " FAILED to load";
            Entry.Logger.Error($"[CombineBossln] Failed to load texture: {imagePath}");
            BossContent.WriteDiag(diag);
            return null;
        }
        diag += $" size={texture.GetSize()}";
        Entry.Logger.Info($"[CombineBossln] Texture loaded: {texture.GetSize()}");

        Vector2 size = texture.GetSize();
        if (size.X <= 0 || size.Y <= 0)
        {
            BossContent.WriteDiag(diag + " invalid size");
            return null;
        }

        // 参照原版 Boss 女王（Queen）的立绘尺寸与槽位：
        //   Bounds: 宽约 316、高约 497；CenterPos ≈ (-6, -238)；IntentPos ≈ (0, -551)
        // 沙漏.png (1111x1477) 按高度 497 等比缩放，得到约 373 x 497。
        float targetHeight = 497f * GetVisualScaleMultiplier(_currentVisualFile);
        float scale = targetHeight / size.Y;
        Vector2 scaled = size * scale;

        // 手动构建 NCreatureVisuals（避免 RitsuLib CreateFromResource 的主线程要求）
        var visuals = new NCreatureVisuals();

        var bounds = new Control();
        visuals.AddUniqueChild(bounds, "Bounds");
        bounds.Position = new Vector2(-scaled.X * 0.5f, -scaled.Y);
        bounds.Size = scaled;

        var sprite = new Sprite2D();
        visuals.AddUniqueChild(sprite, "Visuals");
        sprite.Texture = texture;
        sprite.Scale = new Vector2(scale, scale);
        sprite.Position = new Vector2(0f, -scaled.Y * 0.5f);

        var center = new Marker2D();
        visuals.AddUniqueChild(center, "CenterPos");
        center.Position = new Vector2(0f, -scaled.Y * 0.48f);

        var intent = new Marker2D();
        visuals.AddUniqueChild(intent, "IntentPos");
        intent.Position = new Vector2(0f, -scaled.Y * 1.11f);

        diag += $" BUILT OK bounds={bounds.Size} scale={scale}";
        BossContent.WriteDiag(diag);
        Entry.Logger.Info($"[CombineBossln] NCreatureVisuals built: bounds={bounds.Size} sprite={sprite.Position}");
        return visuals;
    }

    // ===== 资源预加载 =====
    public override IEnumerable<string> AssetPaths
    {
        get
        {
            string defaultVisuals = SceneHelper.GetScenePath("creature_visuals/" + Id.Entry.ToLowerInvariant());
            var list = new List<string>();
            foreach (string path in base.AssetPaths)
            {
                if (!string.Equals(path, defaultVisuals, StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(path);
                }
            }
            // 立绘图片（combine_boss_ln.png，即 411.png）
            list.Add("res://CombineBosslnmod/images/combine_boss_ln.png");
            // 随行为切换的门扉/阶段立绘
            list.Add("res://CombineBosslnmod/images/door_maker_placeholder_1.png");
            list.Add("res://CombineBosslnmod/images/11.png");
            list.Add("res://CombineBosslnmod/images/12.png");
            list.Add("res://CombineBosslnmod/images/13.png");
            list.Add("res://CombineBosslnmod/images/21.png");
            list.Add("res://CombineBosslnmod/images/22.png");
            list.Add("res://CombineBosslnmod/images/23.png");
            list.Add("res://CombineBosslnmod/images/31.png");
            list.Add("res://CombineBosslnmod/images/32.png");
            list.Add("res://CombineBosslnmod/images/33.png");
            // Buff 图标：细看 / 饥饿 / 紧握（图集小图标 + 独立大图标）
            // 游戏按 PowerModel.Id.Entry.ToLowerInvariant() 查找：
            //   小图标 res://images/atlases/power_atlas.sprites/{id}.tres
            //   大图标 res://images/powers/{id}.png
            list.Add("res://images/atlases/power_atlas.sprites/combine_bosslnmod_power_scrutiny_power.tres");
            list.Add("res://images/atlases/power_atlas.sprites/combine_bosslnmod_power_hunger_power.tres");
            list.Add("res://images/atlases/power_atlas.sprites/combine_bosslnmod_power_grasp_power.tres");
            list.Add("res://images/atlases/doormaker_power_atlas.png");
            list.Add("res://images/powers/combine_bosslnmod_power_scrutiny_power.png");
            list.Add("res://images/powers/combine_bosslnmod_power_hunger_power.png");
            list.Add("res://images/powers/combine_bosslnmod_power_grasp_power.png");
            // 适应（CombineBossAdaptablePower）：图标使用 buff.png（256x256）
            list.Add("res://images/atlases/power_atlas.sprites/combine_bosslnmod_power_combine_boss_adaptable_power.tres");
            list.Add("res://images/powers/combine_bosslnmod_power_combine_boss_adaptable_power.png");
            // 携带小怪：预加载火炬头聚合体资源
            list.AddRange(ModelDb.Monster<TorchHeadAmalgam>().AssetPaths);
            return list;
        }
    }
}
