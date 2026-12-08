using System.Text.Json;
using BlackFlowSpire.Integration;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Incidents;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Generation;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Topia;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Persistence;

public static partial class BlackFlowSpireGenerationService
{
    internal static bool PrepareIncident(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (BlackFlowSpireTeam.IsGuest || progress.IncidentProgress != null || !BlackFlowSpireIncidentRules.IsPending(map, progress))
            return false;
        _slot!.Modify(state, data => progress.IncidentProgress = BlackFlowSpireIncidentRules.Draw(map, progress, data.SeenIncidents));
        return true;
    }

    internal static bool TryTriggerXiaoBajieSurprise(RunState state, BlackFlowSpireMap map, BlackFlowSpireExplorationProgress progress)
    {
        if (BlackFlowSpireTeam.IsGuest) return false;
        var triggered = false;
        _slot!.Modify(state, data =>
            triggered = BlackFlowSpireIncidentRules.TryTriggerXiaoBajieSurprise(map, progress, data.SeenIncidents));
        return triggered;
    }

    internal static BlackFlowSpireMoveResult? ApplyIncidentChoice(RunState state, BlackFlowSpireMap map,
        BlackFlowSpireExplorationProgress progress, BlackFlowSpireIncidentProgress incident, IncidentChoice choice,
        BlackFlowSpireNode? destination, StableRandom random, (ulong PlayerId, JsonElement Card)[] recruits)
    {
        BlackFlowSpireMoveResult? movement = null;
        _slot!.Modify(state, data =>
        {
            var reward = choice.Reward;
            data.TargetLife -= choice.TargetLifeCost(data.TargetLife);
            progress.ActionPointsRemaining -= choice.ActionPointCost;
            if (choice.ProcessedPartCost > 0)
            {
                var partIds = data.Engine.Parts.Select(part => part.Id).Order().ToList();
                random.Shuffle(partIds);
                foreach (var id in partIds.Take(choice.ProcessedPartCost)) data.Engine.Discard(id);
            }
            if (choice.CollectibleCost > 0 && data.Engine.Collectibles.FindOwned(choice.CollectibleCost) is { } spent)
                data.Engine.Collectibles.OwnedIds.Remove(spent.Id);
            IncreaseTargetLife(data, reward.MaxLife, reward.Life ?? reward.MaxLife);
            data.TargetShield = checked(data.TargetShield + reward.Shield);
            progress.ActionPointsRemaining = checked(progress.ActionPointsRemaining + reward.ActionPoints);
            data.RestHandSizeBonus = checked(data.RestHandSizeBonus + reward.HandSize);
            if (reward.Hope > 0) GrantTeamHope(state, data, reward.Hope);
            data.Engine.Collectibles.PendingGold += reward.Gold;
            GrantIncidentPart(data.Engine, reward.Part, random);
            if (reward.Collectibles > 0)
            {
                var pool = BlackFlowSpireIncidentRules.CollectiblePool(data.Engine);
                random.Shuffle(pool);
                foreach (var item in pool.Take(reward.Collectibles)) GrantCollectible(state, data, map, item);
            }
            if (reward.FixedCollectible > 0 && BlackFlowSpireCollectibleCatalog.Find(reward.FixedCollectible) is { } collectible)
                GrantCollectible(state, data, map, collectible);
            foreach (var (playerId, card) in recruits) AddEmployedCard(data, playerId, card);

            if (choice.NextStages.Length > 0)
            {
                progress.IncidentProgress = incident with
                {
                    Stage = choice.NextStages[random.Next(choice.NextStages.Length)],
                    SelectedChoices = [.. incident.SelectedChoices, choice.Id]
                };
            }
            else BlackFlowSpireIncidentRules.Complete(map, progress);

            if (choice.Destination == IncidentDestination.None || destination == null) return;
            BlackFlowSpireFog.RevealFrom(map, destination.Id, 0, data.Engine);
            if (choice.Destination != IncidentDestination.Enter) return;

            var distance = map.FindShortestPath(map.PositionNodeId, destination.Id).Count - 1;
            map.PositionNodeId = destination.Id;
            destination.Visited = true;
            progress.PendingNodeId = destination.Id;
            progress.StepsTaken++;
            BlackFlowSpireNaturalRules.DistanceMoved(data.Engine, distance);
            BlackFlowSpireFog.RevealNearby(map, data.Engine);
            BlackFlowSpireTopiaRules.RecordAffectedNodeTransit(map, destination.Id, progress);
            BlackFlowSpireResidentRules.AdvanceAfterMove(map);
            movement = new BlackFlowSpireMoveResult(destination.Id, BlackFlowSpireTravelRules.RequiresRoom(destination, map),
                progress.ActionPointsRemaining)
            {
                NaturalPaymentIds = BlackFlowSpireNaturalRules.JourneyFinished(map, data.Engine)
            };
        });
        return movement;
    }

    private static void GrantIncidentPart(BlackFlowSpireEngineInventory engine, IncidentPart part, StableRandom random)
    {
        switch (part)
        {
            case IncidentPart.Processed:
                engine.Add(BlackFlowSpireProcessedParts.All[random.Next(BlackFlowSpireProcessedParts.All.Count)].Kind);
                break;
            case IncidentPart.Concept:
                engine.AddConcept(BlackFlowSpireConceptParts.All[random.Next(BlackFlowSpireConceptParts.All.Count)].Kind);
                break;
            case IncidentPart.Natural:
                engine.AddNatural(BlackFlowSpireNaturalParts.All[random.Next(BlackFlowSpireNaturalParts.All.Count)].Kind);
                break;
            case IncidentPart.CageController:
                engine.AddNatural(BlackFlowSpireNaturalPartKind.CageController);
                break;
            case IncidentPart.PreciousProcessed:
                engine.Add(BlackFlowSpireFloorExitRules.PreciousReward(random));
                break;
        }
    }
}
