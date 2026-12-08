using System.Reflection;
using System.Reflection.Emit;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Ui;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Integration;

[HarmonyPatch(typeof(Hook), "ModifyDamageInternal")]
internal static class BlackFlowSpireDamageMultiplierPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> source, MethodBase original)
    {
        var instructions = source.ToList();
        if (!MatchesExpectedSignature(original))
        {
            BlackFlowSpireBugPopup.Report("Hook.ModifyDamageInternal signature changed.");
            return instructions;
        }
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
            BlackFlowSpireBugPopup.Report("Could not locate the damage multiplier phase in Hook.ModifyDamageInternal.");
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

    private static bool MatchesExpectedSignature(MethodBase original)
    {
        if (!original.IsStatic) return false;
        var parameters = original.GetParameters();
        var locals = original.GetMethodBody()?.LocalVariables;
        return parameters.Length >= 9
            && parameters[0].ParameterType == typeof(IRunState)
            && parameters[1].ParameterType == typeof(ICombatState)
            && parameters[2].ParameterType == typeof(Creature)
            && parameters[2].Name == "target"
            && parameters[3].ParameterType == typeof(Creature)
            && parameters[3].Name == "dealer"
            && parameters[4].ParameterType == typeof(decimal)
            && parameters[8].ParameterType == typeof(ModifyDamageHookType)
            && locals is { Count: > 0 }
            && locals[0].LocalType == typeof(decimal);
    }

    private static decimal Apply(IRunState runState, ICombatState? combatState, Creature? target, Creature? dealer,
        decimal damage, ModifyDamageHookType phases)
    {
        if ((phases & ModifyDamageHookType.Multiplicative) == 0 || combatState == null
            || runState is not RunState run || !BlackFlowSpireGenerationService.IsEnabled(run)) return damage;
        var map = BlackFlowSpireGenerationService.GetActiveMap(run);
        var (practopia, level) = BlackFlowSpireTopiaRules.GetCurrentPractopia(map);
        if (target is { Side: CombatSide.Player } && practopia != null)
            damage *= practopia.GetAllyDamageTakenMultiplier(level);
        if (dealer == null) return damage;
        var collectibles = BlackFlowSpireCollectibleService.GetInventory(run);
        var allyAttack = BlackFlowSpireCollectibleRules.AllyAttack(collectibles);
        var allyDefense = BlackFlowSpireCollectibleRules.AllyDefense(collectibles);
        if (dealer.IsPlayer)
            allyAttack *= BlackFlowSpireCombatHealthRuntime.PlayerAttack(combatState)
                * BlackFlowSpireCombatHealthRuntime.CanineAttack(combatState, dealer);
        var deploymentMultiplier = BlackFlowSpireCollectibleRules.EmployDeploymentMultiplier(collectibles);
        if (deploymentMultiplier != 1m)
        {
            if (BlackFlowSpireEmployCombatRuntime.HasDeployment(combatState, dealer))
                allyAttack *= deploymentMultiplier;
            if (target != null && BlackFlowSpireEmployCombatRuntime.HasDeployment(combatState, target))
                allyDefense *= deploymentMultiplier;
        }
        if (dealer.Side == CombatSide.Player)
        {
            if (practopia != null)
                allyAttack *= practopia.GetAllyAttackMultiplier(level) * BlackFlowSpireTopiaCombat.SandstormAttackMultiplier(
                    combatState, dealer, practopia.GetSandstormAttackPenalty(level, run.Players.Count == 1));
            if (map is { Utopias.Count: > 0 } && target is { Side: CombatSide.Enemy })
            {
                var frontline = combatState.Enemies.FirstOrDefault(enemy => enemy.IsAlive);
                allyAttack *= BlackFlowSpireTopiaRules.GetAllyDamageMultiplier(map, ReferenceEquals(target, frontline));
            }
            var lowLifeBonus = BlackFlowSpireCollectibleRules.LowLifeAllyAttackBonusPerAlly(collectibles);
            if (lowLifeBonus != 0m && IsLowLife(dealer))
                allyAttack *= 1m + lowLifeBonus * combatState.Allies.Count(IsLowLife);
        }
        if (target is { Side: CombatSide.Player })
        {
            var highLifeBonus = BlackFlowSpireCollectibleRules.HighLifeAllyDefenseBonusPerAlly(collectibles);
            if (highLifeBonus != 0m && IsHighLife(target))
                allyDefense *= 1m + highLifeBonus * combatState.Allies.Count(IsHighLife);
        }
        if (dealer.Side == CombatSide.Player && dealer.Block > 0)
            allyAttack *= 1m + BlackFlowSpireCollectibleRules.BlockedAllyAttackBonus(collectibles);
        if (dealer.Side == CombatSide.Enemy)
        {
            if (practopia != null) damage *= practopia.GetEnemyAttackMultiplier(level);
            if (map is { Utopias.Count: > 0 }) damage *= BlackFlowSpireTopiaCombat.EnemyStatMultiplier(run, map);
        }
        return BlackFlowSpireGenerationService.GetDamageMultipliers(run).Apply(dealer.Side, damage, allyDefense,
            BlackFlowSpireCollectibleRules.EnemyDefense(collectibles), allyAttack);
    }

    private static bool IsLowLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L <= ally.MaxHp;
    private static bool IsHighLife(Creature ally) => ally.IsAlive && ally.CurrentHp * 2L > ally.MaxHp;
}
