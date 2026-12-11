using BlackFlowSpire.Integration;
using BlackFlowSpire.Ui;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HollowPlant : BlackFlowSpireEnemyModel
{
    private const string WaitMoveId = "REVEALED_WAIT_MOVE";
    private BlackFlowSpireDisguiseTarget? _configuredTarget;
    private bool _revealed;

    private BlackFlowSpireDisguiseTarget DisguiseTarget => _configuredTarget ?? ModelDb.Monster<R11AssaultArmor>();
    private MonsterModel Appearance => _revealed ? ModelDb.Monster<Inklet>() : DisguiseTarget;
    private static readonly MonsterAssetProfile BodyVisuals = ContentAssetProfiles.Monster("inklet");

    internal string? ConfiguredDisguiseId => _configuredTarget?.Id.ToString();

    public override string SourceEnemyId => "enemy_2133_shdopl_b";
    public override LocString Title => _revealed
        ? BlackFlowSpireLocalization.CreateLocString("ENEMIES.HOLLOW_PLANT.name") : DisguiseTarget.Title;
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override MonsterAssetProfile AssetProfile => _revealed ? BodyVisuals : DisguiseTarget.AssetProfile;
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Append(BodyVisuals.VisualsScenePath!).Distinct();

    internal void ConfigureDisguise(BlackFlowSpireDisguiseTarget? target)
    {
        AssertMutable();
        _configuredTarget = target;
    }

    public override CreatureAnimator GenerateAnimator(MegaSprite controller) => Appearance.GenerateAnimator(controller);
    public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton) => Appearance.SetupSkins(spine, skeleton);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState(WaitMoveId, _ => Task.CompletedTask, new SleepIntent());
        wait.FollowUpState = wait;
        var moves = DisguiseTarget.BuildDisguiseMoves(this);
        wait.RegisterStates(moves.States);
        return moves;
    }

    public override Task AfterAddedToRoom()
    {
        BlackFlowSpireDisguiseVisuals.MarkDisguise(Creature.GetCreatureNode());
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState) =>
        _revealed ? Task.CompletedTask : DisguiseTarget.UpdateDisguiseMoves(this, combatState);

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        !_revealed && target == Creature && amount >= 1m ? 0m : amount;

    public override Task AfterModifyingHpLostAfterOsty()
    {
        if (_revealed || MoveStateMachine?.States.GetValueOrDefault(WaitMoveId) is not MoveState wait)
            return Task.CompletedTask;

        // The game calls this only when applying damage changed by this model. Previews only read the modifier.
        _revealed = true;
        SetMoveImmediate(wait, forceTransition: true);
        BlackFlowSpireDisguiseVisuals.Reveal(Creature.GetCreatureNode(), Appearance);
        return Task.CompletedTask;
    }
}
