using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ChronicleFramework.AgentHost;

/// <summary>
/// One bounded Arena income leg. The Town menu is the only door into an Arena Mission and the tournament
/// profile refuses every state that is not already inside one, so this leg walks the party to a Town, opens
/// its original menu, presses the town_arena option, and hands the match to the existing tournament profile.
/// It never claims a win, a prize or a Renown gain: only the tournament profile's Native result does that.
/// </summary>
internal static class AgentHostArenaIncomeLoop
{
    private const int MaxSteps = 40;
    private const int MaxElapsedSeconds = 600;

    internal static async Task<JsonObject> RunAsync(
        JsonElement request,
        IAgentHostCampaignNativeClient stateClient,
        IAgentHostTownTradeNativeClient travelClient,
        IAgentHostArenaEntryNativeClient entryClient,
        IAgentHostTournamentNativeClient tournamentClient,
        IAgentHostDecisionProvider provider,
        DecisionRunLedger ledger,
        CancellationToken cancellationToken)
    {
        using var elapsed = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        elapsed.CancelAfter(TimeSpan.FromSeconds(MaxElapsedSeconds));
        var trace = ledger.Trace;
        var movingFor = 0;

        for (var step = 1; step <= MaxSteps; step++)
        {
            elapsed.Token.ThrowIfCancellationRequested();
            JsonObject state;
            using (var observation = await stateClient.ReadStateAsync(elapsed.Token))
                state = observation.RootElement.TryGetProperty("state", out var stateElement) && stateElement.ValueKind == JsonValueKind.Object
                    ? JsonNode.Parse(stateElement.GetRawText())?.AsObject() ?? new JsonObject()
                    : new JsonObject();

            var context = state["context"] as JsonObject;
            var party = state["party"] as JsonObject;
            var location = state["location"] as JsonObject;
            var gameState = ReadString(context, "gameState");
            var menuId = ReadString(context, "menuId");
            var settlementId = ReadString(location, "currentSettlementId");

            if (ReadBoolean(context, "inquiryOpen") || ReadBoolean(context, "escapeMenuOpen") ||
                ReadBoolean(context, "encounterActive") || ReadBoolean(context?["captivity"] as JsonObject, "isCaptive"))
                return Failure("arena-income-blocked-by-native-state", "A Native inquiry, escape menu, encounter or captivity owns the current screen.");

            if (gameState == "MissionState")
            {
                if (ReadBoolean(context?["tournament"] as JsonObject, "available") != true)
                {
                    // Some other Mission owns the screen; leaving it is the other legs' business.
                    return Failure("arena-income-unexpected-mission", "A Mission is active but it is not an available Arena tournament.");
                }
                var tournamentRequest = JsonNode.Parse(request.GetRawText())?.AsObject() ?? new JsonObject();
                var tournament = await AgentHostTournamentLoop.RunAsync(
                    JsonSerializer.SerializeToElement(tournamentRequest), stateClient, tournamentClient, provider, ledger, elapsed.Token);
                trace.Add(new JsonObject { ["stage"] = "arena-income-tournament-result", ["status"] = ReadString(tournament, "status") });
                return tournament;
            }

            if (menuId == "town")
            {
                var options = (state["availableMenuOptions"] as JsonArray ?? new JsonArray()).OfType<JsonObject>()
                    .Select(option => ReadString(option, "id"))
                    .Where(id => !string.IsNullOrWhiteSpace(id))
                    .Select(id => id!)
                    .ToArray();
                if (!options.Contains("town_arena"))
                {
                    // Walk out of a Town whose menu has no Arena so the next step can pick another one.
                    var leave = options.FirstOrDefault(id => id.EndsWith("leave", StringComparison.Ordinal));
                    if (leave is null)
                        return Failure("arena-income-town-menu-has-no-arena", "The current Town menu offers no Arena entry and no Native leave option.");
                    await entryClient.ExecuteArenaEntryActionAsync("menuSelect",
                        new JsonObject { ["MenuId"] = "town", ["OptionId"] = leave }, elapsed.Token);
                    trace.Add(new JsonObject { ["stage"] = "arena-income-left-town-without-arena", ["settlementId"] = settlementId });
                    continue;
                }
                trace.Add(new JsonObject { ["stage"] = "arena-income-town-arena-pressed", ["settlementId"] = settlementId, ["step"] = step });
                await entryClient.ExecuteArenaEntryActionAsync("menuSelect",
                    new JsonObject { ["MenuId"] = "town", ["OptionId"] = "town_arena" }, elapsed.Token);
                continue;
            }

            if (gameState != "MapState")
                return Failure("arena-income-no-supported-screen", "The current Native screen is neither the Campaign map nor a Town menu nor an Arena tournament.");

            if (!string.IsNullOrWhiteSpace(settlementId))
            {
                // Standing in a settlement without a menu: a Native move to that same settlement opens its menu.
                await travelClient.ExecuteTownTradeActionAsync("move",
                    new JsonObject { ["settlementId"] = settlementId }, elapsed.Token);
                trace.Add(new JsonObject { ["stage"] = "arena-income-opened-standing-settlement", ["settlementId"] = settlementId, ["step"] = step });
                await Task.Delay(1500, elapsed.Token);
                continue;
            }

            if (movingFor > 0 && ReadBoolean(party, "isMoving"))
            {
                await Task.Delay(1500, elapsed.Token);
                continue;
            }
            if (movingFor >= 4)
                return Failure("arena-income-travel-did-not-arrive", "Four successive moves never put the party inside a Town menu.");

            using var targets = await travelClient.ExecuteTownTradeActionAsync("mapSettlementTargets", new JsonObject(), elapsed.Token);
            var target = (JsonNode.Parse(targets.RootElement.GetRawText())?.AsObject()?["data"]?["mapSettlementTargets"] as JsonArray ?? new JsonArray())
                .OfType<JsonObject>()
                .Where(candidate => ReadString(candidate, "type") == "town" &&
                    !ReadBoolean(candidate, "hostile") && !ReadBoolean(candidate, "underSiege") &&
                    !string.IsNullOrWhiteSpace(ReadString(candidate, "id")))
                .OrderBy(candidate => ReadDouble(candidate, "distance", double.MaxValue))
                .FirstOrDefault();
            var targetId = ReadString(target, "id");
            if (targetId is null)
                return Failure("arena-income-no-safe-town-visible", "No safe Town is currently visible to travel to for an Arena.");
            await travelClient.ExecuteTownTradeActionAsync("move", new JsonObject { ["settlementId"] = targetId }, elapsed.Token);
            movingFor++;
            trace.Add(new JsonObject { ["stage"] = "arena-income-travel-to-town", ["settlementId"] = targetId, ["step"] = step });
            await Task.Delay(1500, elapsed.Token);
        }

        return Failure("arena-income-step-budget-exhausted", "The bounded Arena leg used its whole step budget without reaching a tournament.");

        JsonObject Failure(string code, string message)
        {
            trace.Add(new JsonObject { ["stage"] = "arena-income-unavailable", ["reason"] = code, ["message"] = message });
            return new JsonObject
            {
                ["status"] = "failed",
                ["resultKind"] = "arena-income",
                ["actionsExecuted"] = 0,
                ["triggeredBy"] = "host-library",
                ["failure"] = message,
                ["failureCode"] = code,
                ["termination"] = new JsonObject { ["reason"] = code, ["completedByProvider"] = false, ["goalVerified"] = false }
            };
        }
    }

    private static string? ReadString(JsonObject? source, string property) =>
        source?[property] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    private static bool ReadBoolean(JsonObject? source, string property) =>
        source?[property] is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;

    private static double ReadDouble(JsonObject? source, string property, double fallback) =>
        source?[property] is JsonValue value && value.TryGetValue<double>(out var number) ? number : fallback;
}
