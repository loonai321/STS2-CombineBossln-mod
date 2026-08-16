using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace CombineBosslnmod.Scripts;

/// <summary>
/// 吞噬（Devoured）：附在攻击/技能牌上，为其添加【消耗】关键字。
/// 参考：门扉Mod（DoormakerMod）同名 affliction。
/// </summary>
public sealed class Devoured : AfflictionModel
{
    private bool _appliedExhaust;

    public bool AppliedExhaust
    {
        get => _appliedExhaust;
        set
        {
            AssertMutable();
            _appliedExhaust = value;
        }
    }

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        new IHoverTip[] { HoverTipFactory.FromKeyword(CardKeyword.Exhaust) };

    public override bool CanAfflictCardType(CardType cardType)
    {
        return cardType == CardType.Attack || cardType == CardType.Skill;
    }
}

/// <summary>
/// 沉重（Weighted）：附在卡牌上，打出时失去对应能量。
/// 参考：门扉Mod（DoormakerMod）同名 affliction。
/// </summary>
public sealed class Weighted : AfflictionModel
{
    public override bool HasExtraCardText => true;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        new IHoverTip[] { HoverTipFactory.ForEnergy(Card) };

    public override async Task OnPlay(PlayerChoiceContext choiceContext, Creature? target)
    {
        await PlayerCmd.LoseEnergy(Amount, Card.Owner);
    }
}
