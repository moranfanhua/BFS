using System.Reflection.Emit;
using BlackFlowSpire.Map.Collectibles;
using BlackFlowSpire.Persistence;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Integration;

[HarmonyPatch(typeof(Hook), "ModifyDamageInternal")]
internal static class BlackFlowSpireDamageMultiplierPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source)
    {
        var instructions = source.ToList();
        var hasFlag = AccessTools.Method(typeof(Enum), nameof(Enum.HasFlag));
        var capCheck = new CodeMatcher(instructions).MatchStartForward(
            new CodeMatch(instruction => instruction.IsLdarg(8)),
            new CodeMatch(OpCodes.Box, typeof(ModifyDamageHookType)),
            new CodeMatch(instruction => instruction.LoadsConstant((long)ModifyDamageHookType.Cap)),
            new CodeMatch(OpCodes.Box, typeof(ModifyDamageHookType)),
            new CodeMatch(instruction => instruction.Calls(hasFlag)));
        if (!capCheck.IsValid || instructions.Count < 2
            || !instructions[0].IsLdarg(4) || instructions[1].opcode != OpCodes.Stloc_0)
        {
            Entry.Logger.Warn("[BlackFlowSpire] Could not locate the damage multiplier phase. Using native damage calculation.");
            return instructions;
        }

        // Local 0 is the accumulated damage. Apply this multiplier after the native
        // modifiers, then let the native cap phase and block process that result.
        var loadRunState = new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(capCheck.Instruction);
        return capCheck.Insert(
            loadRunState,
            new CodeInstruction(OpCodes.Ldarg_1),
            new CodeInstruction(OpCodes.Ldarg_2),
            new CodeInstruction(OpCodes.Ldarg_3),
            new CodeInstruction(OpCodes.Ldloc_0),
            CodeInstruction.LoadArgument(8),
            CodeInstruction.Call(typeof(BlackFlowSpireDamageMultiplierPatch), nameof(Apply)),
            new CodeInstruction(OpCodes.Stloc_0)).InstructionEnumeration();
    }

    private static decimal Apply(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer,
        decimal damage, ModifyDamageHookType phases)
    {
        if ((phases & ModifyDamageHookType.Multiplicative) == 0 || combatState == null || dealer == null
            || runState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)) return damage;
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        var allyAttack = BlackFlowSpireCollectibleRules.AllyAttack(collectibles);
        var allyDefense = BlackFlowSpireCollectibleRules.AllyDefense(collectibles);
        if (dealer.IsPlayer)
            allyAttack *= BlackFlowSpireCombatHealthRuntime.PlayerAttack(combatState)
                * BlackFlowSpireCombatHealthRuntime.CanineAttack(combatState, dealer);
        if (collectibles.Has(207))
        {
            if (BlackFlowSpireEmployCombatRuntime.HasDeployment(combatState, dealer))
                allyAttack *= BlackFlowSpireEmployCombatRuntime.CompanionBonus;
            if (target != null && BlackFlowSpireEmployCombatRuntime.HasDeployment(combatState, target))
                allyDefense *= BlackFlowSpireEmployCombatRuntime.CompanionBonus;
        }
        if (collectibles.Has(130) && dealer.Side == CombatSide.Player && IsLowLife(dealer))
            allyAttack *= 1m + 0.25m * combatState.Allies.Count(IsLowLife);
        if (collectibles.Has(131) && target is { Side: CombatSide.Player } && IsHighLife(target))
            allyDefense *= 1m + 0.1m * combatState.Allies.Count(IsHighLife);
        if (dealer.Side == CombatSide.Player && dealer.Block > 0 && collectibles.Has(121)) allyAttack *= 1.4m;
        return BlackFlowSpireGenerationService.GetDamageMultipliers(run).Apply(dealer.Side, damage, allyDefense,
            BlackFlowSpireCollectibleRules.EnemyDefense(collectibles), allyAttack);
    }

    private static bool IsLowLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L <= ally.MaxHp;
    private static bool IsHighLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L > ally.MaxHp;
}
