using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Combat;

[RegisterPower]
public sealed class BlackFlowSpireOtherBondPower : ModPowerTemplate
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;
    public override LocString Title => BlackFlowSpireLocalization.CreateLocString("POWERS.OTHER_BOND.title");
    public override LocString Description => BlackFlowSpireLocalization.CreateLocString("POWERS.OTHER_BOND.description");
    public override string? CustomIconPath => BlackFlowSpireCollectibleCatalog.Find(123)?.IconPath;
    public override string? CustomBigIconPath => CustomIconPath;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) => target == Owner ? 2m : 1m;

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants) =>
        side == Owner.Side && participants.Contains(Owner) ? PowerCmd.Decrement(this) : Task.CompletedTask;
}
