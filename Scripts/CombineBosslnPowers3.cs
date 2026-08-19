using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 阶段转换能力（类似 Boss 实验体 TEST_SUBJECT 的 AdaptablePower）。
/// 持有者死亡时若还有阶段可转换，则阻止战斗结束并触发复活流程。
/// </summary>
public sealed class CombineBossAdaptablePower : PowerModel
{
    private class Data
    {
        public bool isReviving;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    private bool IsReviving => GetInternalData<Data>().isReviving;

    protected override object InitInternalData()
    {
        return new Data();
    }

    public void DoRevive()
    {
        GetInternalData<Data>().isReviving = false;
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (!wasRemovalPrevented && creature == Owner && creature.Monster is CombineBossln combineBoss)
        {
            GetInternalData<Data>().isReviving = true;
            await combineBoss.TriggerDeadState();
        }
    }

    public override bool ShouldAllowHitting(Creature creature)
    {
        if (creature != Owner)
        {
            return true;
        }
        return !IsReviving;
    }

    public override bool ShouldStopCombatFromEnding()
    {
        return true;
    }

    public override bool ShouldCreatureBeRemovedFromCombatAfterDeath(Creature creature)
    {
        if (creature != Owner)
        {
            return true;
        }
        return false;
    }

    public override bool ShouldPowerBeRemovedAfterOwnerDeath()
    {
        return false;
    }
}

/// <summary>
/// 细看（Scrutiny）：阻止玩家回合开始后的正常抽牌；回合开始前结算的下回合抽牌（fromHandDraw）不受影响。
/// 参考：门扉Mod（DoormakerMod）同名 buff。
/// 注意：Owner 是 Boss（敌人），其 Player 属性为 null，因此不能按 Owner.Player 判断抽牌方；
/// 直接采用 DoormakerMod 原始实现——非 fromHandDraw 的抽牌一律阻止。
/// </summary>
public sealed class ScrutinyPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    public override bool ShouldDraw(Player player, bool fromHandDraw)
    {
        if (fromHandDraw)
        {
            return true;
        }
        Flash();
        return false;
    }
}

/// <summary>
/// 饥饿（Hunger）：玩家当前及之后进入战斗的攻击牌 / 技能牌被附上【吞噬】affliction，
/// 为卡牌添加【消耗】关键字——打出攻击/技能牌时将其消耗。
/// 参考：门扉Mod（DoormakerMod）同名 buff。
/// </summary>
public sealed class HungerPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.FromAffliction<Devoured>(Amount);

    private static bool IsConsumedType(CardType type)
    {
        return type == CardType.Attack || type == CardType.Skill;
    }

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        foreach (Creature creature in Owner!.CombatState!.Allies.ToList())
        {
            if (!creature.IsPlayer)
            {
                continue;
            }
            List<CardModel> cards = creature.Player!.PlayerCombatState!.AllCards
                .Where(c => IsConsumedType(c.Type))
                .ToList();
            foreach (CardModel card in cards)
            {
                await Afflict(card);
            }
        }
    }

    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if (card.Affliction == null && IsConsumedType(card.Type))
        {
            await Afflict(card);
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.CombatState == null)
        {
            return Task.CompletedTask;
        }
        foreach (Creature item in oldOwner.CombatState.Allies.ToList())
        {
            if (!item.IsPlayer)
            {
                continue;
            }
            List<CardModel> list = item.Player!.PlayerCombatState!.AllCards
                .Where(c => c.Affliction is Devoured)
                .ToList();
            foreach (CardModel item2 in list)
            {
                if (item2.Affliction is Devoured { AppliedExhaust: true })
                {
                    CardCmd.RemoveKeyword(item2, CardKeyword.Exhaust);
                }
                CardCmd.ClearAffliction(item2);
            }
        }
        return Task.CompletedTask;
    }

    private async Task Afflict(CardModel card)
    {
        if (card.Affliction != null)
        {
            return;
        }
        Devoured? devoured = await CardCmd.Afflict<Devoured>(card, Amount);
        if (devoured != null && !card.Keywords.Contains(CardKeyword.Exhaust))
        {
            CardCmd.ApplyKeyword(card, CardKeyword.Exhaust);
            devoured.AppliedExhaust = true;
        }
    }
}

/// <summary>
/// 紧握（Grasp）：玩家所有卡牌被附上【沉重】affliction，打出时失去对应能量。
/// 参考：门扉Mod（DoormakerMod）同名 buff。
/// </summary>
public sealed class GraspPower : PowerModel
{
    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips =>
        new MegaCrit.Sts2.Core.HoverTips.IHoverTip[] { MegaCrit.Sts2.Core.HoverTips.HoverTipFactory.ForEnergy(this) };

    public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        foreach (Creature creature in Owner!.CombatState!.Allies.ToList())
        {
            if (!creature.IsPlayer)
            {
                continue;
            }
            List<CardModel> cards = creature.Player!.PlayerCombatState!.AllCards.ToList();
            foreach (CardModel card in cards)
            {
                await Afflict(card);
            }
        }
    }

    public override async Task AfterCardEnteredCombat(CardModel card)
    {
        if (card.Affliction == null)
        {
            await Afflict(card);
        }
    }

    public override Task AfterRemoved(Creature oldOwner)
    {
        if (oldOwner.CombatState == null)
        {
            return Task.CompletedTask;
        }
        foreach (Creature item in oldOwner.CombatState.Allies.ToList())
        {
            if (!item.IsPlayer)
            {
                continue;
            }
            List<CardModel> list = item.Player!.PlayerCombatState!.AllCards
                .Where(c => c.Affliction is Weighted)
                .ToList();
            foreach (CardModel item2 in list)
            {
                CardCmd.ClearAffliction(item2);
            }
        }
        return Task.CompletedTask;
    }

    private async Task Afflict(CardModel card)
    {
        if (card.Affliction == null)
        {
            await CardCmd.Afflict<Weighted>(card, Amount);
        }
    }
}
