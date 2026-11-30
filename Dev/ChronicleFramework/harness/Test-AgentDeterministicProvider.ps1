#Requires -Version 7.0
[CmdletBinding()]
param([int]$Port = 0, [string]$ReadyFile = '', [switch]$SelfTest)

# Deterministic, zero-credential OpenAI-compatible provider for the real Agent Host.
# It drives the real Host->Native loop with rule-based decisions (no LLM, no network egress).
$ErrorActionPreference = 'Stop'
if (-not $SelfTest -and $Port -lt 1) { throw 'A positive -Port is required unless -SelfTest is set.' }
$modelId = 'deterministic-eyc-provider'
function Get-Arg($obj, [string]$name) {
    if ($null -eq $obj) { return $null }
    $p = $obj.PSObject.Properties[$name]
    if ($null -eq $p) { return $null }
    return $p.Value
}
function Arg-Values($action, [string]$name) {
    $av = Get-Arg $action 'argumentValues'
    $v = Get-Arg $av $name
    if ($null -eq $v) { return @() }
    return @($v)
}
function Choose-ArgValue($action, [string]$name) {
    $values = @(Arg-Values $action $name)
    if ($values.Count -eq 0) { return $null }
    # Menu/choice values: prefer a safe exit/leave/back/done option over enter/start.
    if ($name -match 'OptionId|Choice|choice') {
        # Encounter menu: str_order_attack is the original Send Troops/BattleSimulation
        # route and the only way to advance the EYC Renown objective; prefer it over leave.
        # The encounter menu names the fight option 'attack' on some encounters and 'str_order_attack' on
        # others; both are the same Native Send Troops route, and missing one made the agent walk away from
        # every fight it could have won.
        $attack = @($values | Where-Object { [string]$_ -cmatch '^(str_order_attack|attack)$' })
        if ($attack.Count -gt 0 -and (Test-ShouldAttack $script:CurrentObs)) { return $attack[0] }
        # Companion hiring: the Wanderer greeting only reaches the hire offer through the current
        # business line, and the quoted price is only accepted through response_1. Every hire step
        # outranks the park-the-conversation leave line, which otherwise loops interact/leave forever.
        foreach ($want in @('^main_option_faction_hire$', '^player_companion_hire_response_1$', '^wanderer_meet_player_response2$', '^player_companion_hire_response_2$')) {
            $step = @($values | Where-Object { [string]$_ -cmatch $want })
            if ($step.Count -gt 0) { return $step[0] }
        }
        $safe = @($values | Where-Object { [string]$_ -match '(?i)leave|exit|back|done|finish|decline|reject|refuse|end|离开|结束|拒绝' })
        if ($safe.Count -gt 0) { return $safe[0] }
    }
    # Trade amounts are listed as [1, cap]; taking 1 turned every provisioning trip into a single
    # unit of food bought for a full day of travel (20261130-164701: gold drained 61 -> 0 while the
    # party starved down to 0.85 food). The cap is already bounded by stock, gold and the caller's
    # maxPurchaseUnits, so the largest listed value is the honest one.
    if ($name -match '^(Amount|amount)$') {
        # ConvertTo-Json renders a double as 20.0, which the Host's integer Amount contract rejects as
        # town-trade-model-action-invalid; cast back to an integer before it leaves the provider.
        $numbers = @($values | ForEach-Object { [double]$_ })
        return [int]($numbers | Measure-Object -Maximum | Select-Object -ExpandProperty Maximum)
    }
    return $values[0]
}
# A lone, wounded hero loses every 1v3 bandit fight and ends up captured, which resets the whole loop.
# Only take the Send Troops route when the party outnumbers the encountered bandits.
function Test-ShouldAttack($obs) {
    $state = Get-Arg $obs 'state'
    $party = Get-Arg $state 'party'
    $members = [double](Get-Arg $party 'members')
    $hero = [double](Get-Arg $party 'heroHitPoints')
    $ctx = Get-Arg $state 'context'
    $enemyId = [string](Get-Arg $ctx 'encounteredPartyId')
    $enemyMembers = 0.0
    foreach ($p in @(Get-Arg $state 'nearbyParties')) {
        if ([string](Get-Arg $p 'id') -ceq $enemyId) { $enemyMembers = [double](Get-Arg $p 'members') }
    }
    # The party that intercepted us need not be listed as nearby; the observation publishes its strength.
    if ($enemyMembers -le 0) { $enemyMembers = [double](Get-Arg $ctx 'encounteredPartyMembers') }
    if ($members -le 0) { return $false }
    if ($hero -lt 50 -and $enemyMembers -ge $members) { return $false }
    # Recruits lose even fights: a ten-man party that charged a similar host came back with one survivor
    # (TestResults/20261201-024033 / 042150). Demand a two-to-one edge before choosing the fight option.
    if ($enemyMembers -le 8 -and $members -ge $enemyMembers) { return $true }
    return ($members + 1) -ge (1.5 * $enemyMembers + 2)
}

function Build-Arguments($action, $obs = $null) {
    $script:CurrentObs = $obs
    $argsObj = [ordered]@{}
    foreach ($n in @(Get-Arg $action 'arguments')) {
        $v = Choose-ArgValue $action ([string]$n)
        if ($null -ne $v) { $argsObj[[string]$n] = $v }
    }
    # move needs a SettlementId; when the catalog does not narrow it, derive a safe
    # target from the current Native nearbySettlements observation (town > village,
    # non-hostile, not under siege).
    $argNames0 = @(Get-Arg $action 'arguments' | ForEach-Object { [string]$_ })
    if (($argNames0 -ccontains 'SettlementId') -and [string]$argsObj['SettlementId'] -eq '') {
        $state = Get-Arg $obs 'state'
        $nearby = @(Get-Arg $state 'nearbySettlements')
        $safe = @($nearby | Where-Object {
            (Get-Arg $_ 'hostile') -ne $true -and (Get-Arg $_ 'underSiege') -ne $true -and
            -not [string]::IsNullOrWhiteSpace([string](Get-Arg $_ 'id'))
        })
        $towns = @($safe | Where-Object { [string](Get-Arg $_ 'type') -ceq 'town' })
        $pick = $null
        # A one-member party that crosses the map gets intercepted by every nearby bandit. While the
        # party is still small, take the closest safe settlement (villages recruit volunteers too).
        $members = [double](Get-Arg (Get-Arg (Get-Arg $obs 'state') 'party') 'members')
        if ($members -lt 6 -and $safe.Count -gt 0) {
            $near = @($safe | Sort-Object { [double](Get-Arg $_ 'distance') } | Select-Object -First 1)
            $pick = $near[0]
        } elseif ($towns.Count -gt 0) { $pick = $towns[0] } elseif ($safe.Count -gt 0) { $pick = $safe[0] }
        if ($null -ne $pick) { $argsObj['SettlementId'] = [string](Get-Arg $pick 'id') }
    }
    # pursue needs a PartyId; derive the weakest currently visible hostile bandit
    # from the current Native nearbyParties observation (lowest strength improves odds).
    if (($argNames0 -ccontains 'PartyId') -and [string]$argsObj['PartyId'] -eq '') {
        $state = Get-Arg $obs 'state'
        $parties = @(Get-Arg $state 'nearbyParties')
        $hostile = @($parties | Where-Object {
            (Get-Arg $_ 'hostile') -eq $true -and
            -not [string]::IsNullOrWhiteSpace([string](Get-Arg $_ 'id'))
        })
        if ($hostile.Count -gt 0) {
            $weakest = @($hostile | Sort-Object { [double](Get-Arg $_ 'strength') } | Select-Object -First 1)[0]
            $argsObj['PartyId'] = [string](Get-Arg $weakest 'id')
        }
    }
# StoryMode clan-name inquiry: the Native question supplies no argument values, only the suggested
    # input text. Returning an empty text is rejected as storymode-clan-name-decision-invalid.
    if (($argNames0 -ccontains 'text') -and [string]$argsObj['text'] -eq '') {
        $ctx = Get-Arg (Get-Arg $obs 'state') 'context'
        $inquiry = Get-Arg $ctx 'inquiry'
        $suggested = [string](Get-Arg $inquiry 'inputText')
        if ([string]::IsNullOrWhiteSpace($suggested)) { $suggested = [string](Get-Arg $inquiry 'defaultInputText') }
        if ([string]::IsNullOrWhiteSpace($suggested)) { $suggested = 'Chronica' }
        if ($suggested.Length -gt 64) { $suggested = $suggested.Substring(0, 64) }
        $argsObj['text'] = $suggested
    }

    # Prefer a complete legal tuple for cross-field-constrained actions (recruit).
    $tuples = Get-Arg $action 'legalTuples'
    if ($null -ne $tuples -and @($tuples).Count -gt 0) {
        $t = @($tuples)[0]
        foreach ($prop in $t.PSObject.Properties) {
            # legalTuples describe one Native offer; fields such as cost or ownerName are display
            # data, not action arguments. Sending them would be rejected as an unknown argument.
            if ($argNames0.Count -gt 0 -and ($argNames0 -cnotcontains [string]$prop.Name)) { continue }
            $pv = $prop.Value
            # Host schemas expect scalars; legalTuples may encode confirmPartySizeWarning as [0].
            if ($null -ne $pv -and @($pv).Count -eq 1 -and $pv -is [array]) { $pv = @($pv)[0] }
            $argsObj[$prop.Name] = $pv
        }
    }
    return $argsObj
}
function Get-ObserveWaitSeconds($decisionInput) {
    $ca = Get-Arg $decisionInput 'controlArguments'
    $oa = Get-Arg $ca 'observeAgain'
    $ws = Get-Arg $oa 'waitSeconds'
    $max = 10
    $min = 1
    $mx = Get-Arg $ws 'maximum'; if ($null -ne $mx) { $max = [int]$mx }
    $mn = Get-Arg $ws 'minimum'; if ($null -ne $mn) { $min = [int]$mn }
    if ($min -gt $max) { $min = $max }
    return $max
}
function Choose-MissionConversationOption($action) {
    # Mission conversation ids (adg:NNN) carry no semantics, so choose by the Native text the
    # Host publishes. A decline/leave line keeps the Agent out of Mission scenes whose surface
    # Native cannot address yet; when no line says that, Native lists the non-committal branch
    # last, so prefer it over blindly taking the first option.
    $ids = @(Arg-Values $action 'OptionId')
    if ($ids.Count -eq 0) { return $null }
    $decline = '(?i)离开|结束|拒绝|另一件事|先处理|没空|改天|算了|再见|不去|不参加|leave|decline|refuse|not now|later'
    foreach ($entry in @(Get-Arg $action 'optionTexts')) {
        $entryId = [string](Get-Arg $entry 'id')
        $entryText = [string](Get-Arg $entry 'text')
        if ($entryText -match $decline -and ($ids -ccontains $entryId)) { return @{ id = $entryId; reason = 'decline-keyword' } }
    }
    return @{ id = [string]$ids[$ids.Count - 1]; reason = 'last-listed-option' }
}
function Pick-Decision($decisionInput) {
    if ($env:CHRONICLE_DETERMINISTIC_TRACE) {
        $decisionInput | ConvertTo-Json -Depth 20 -Compress | Add-Content -LiteralPath $env:CHRONICLE_DETERMINISTIC_TRACE -Encoding UTF8
    }
    $actions = @(Get-Arg $decisionInput 'allowedActions')
    $controls = @(Get-Arg $decisionInput 'allowedControls')
    $obs = Get-Arg $decisionInput 'observation'
# Goal controls are published by the Host in camel case; the harness goal ids are kebab case. Keep one
# explicit mapping so the stub rationale names the same goal the Harness layer reports.
function Get-GoalControlSlug([string]$control) {
    switch ($control) {
        'supportedMapArrivalGoal' { return 'supported-map-arrival' }
        'supportedVillageToolsQuestGoal' { return 'supported-village-tools-quest' }
        'supportedBattleSimulationGoal' { return 'supported-battle-simulation' }
        'supportedBattleAndCaptivityGoal' { return 'supported-battle-and-captivity' }
        'supportedEstablishYourClanGoal' { return 'supported-establish-your-clan' }
        'supportedCaptivityRecoveryGoal' { return 'supported-captivity-recovery' }
        'supportedEstablishClanGoldSaleGoal' { return 'supported-establish-clan-gold-sale' }
        'supportedTownTradeGoal' { return 'supported-town-trade' }
        'supportedTournamentGoal' { return 'supported-tournament' }
        default { return 'unsupported-goal' }
    }
}

    $goalNames = @('supportedMapArrivalGoal','supportedVillageToolsQuestGoal','supportedBattleSimulationGoal','supportedBattleAndCaptivityGoal','supportedEstablishYourClanGoal','supportedCaptivityRecoveryGoal','supportedEstablishClanGoldSaleGoal','supportedTownTradeGoal','supportedTournamentGoal','unsupportedGoal')
    $listedGoals = @($controls | Where-Object { $goalNames -ccontains [string]$_ })
    # Classification phase: goal controls are listed and the Host asks for scope classification.
    if ($listedGoals.Count -gt 0) {
        # Choose a goal control that is actually listed in this phase. Full campaign
        # classification lists supportedEstablishYourClanGoal; safe-settlement refresh
        # only lists supportedMapArrivalGoal/unsupportedGoal.
        $chosen = $null
        if ($listedGoals -ccontains 'supportedEstablishYourClanGoal') { $chosen = 'supportedEstablishYourClanGoal' }
        elseif ($listedGoals -ccontains 'supportedMapArrivalGoal') { $chosen = 'supportedMapArrivalGoal' }
        else { $chosen = [string]$listedGoals[0] }
        return @{ control = $chosen; rationale = ('deterministic: goal control ' + (Get-GoalControlSlug ([string]$chosen))) }
    }
    # A Native read is never starved by passive observation: waiting again cannot make a party list, a
    # recruit roster or a market appear, and the pursuit child burned 99 decisions doing exactly that.
    $readActions = @('mapPartyTargets', 'mapSettlementTargets', 'missionSceneAgents', 'recruitOptions',
        'tradeOptions', 'prisonerRecruitmentOptions', 'partyUpgradeOptions', 'questDetails', 'tournamentOptions')
    $soleActionName = if ($actions.Count -eq 1) { [string](Get-Arg $actions[0] 'action') } else { $null }
    $soleActionIsRead = $soleActionName -and ($readActions -ccontains $soleActionName)
    # observeAgain exists to let Native movement resolve. A pursuit, a dialogue step or a battle step is not
    # movement, so a sole progress action is always taken; only move/menuSelect still wait.
    $waitOnlyActions = @('move', 'menuSelect')
    $soleActionWaitsForMovement = (-not $soleActionName) -or ($waitOnlyActions -ccontains $soleActionName)
    # Bounded observe-again control: wait 1-10 seconds, Host-side only.
    if ($controls -ccontains 'observeAgain' -and ($actions.Count -eq 0 -or ($actions.Count -eq 1 -and $soleActionWaitsForMovement))) {
        return @{ control = 'observeAgain'; waitSeconds = (Get-ObserveWaitSeconds $decisionInput); rationale = 'deterministic: wait for fresh Native observation' }
    }
    # Objective planner: choose the first unmet objective from the current Journal snapshot.
    $hasPlanner = @($actions | Where-Object { (Get-Arg $_ 'action') -ceq 'selectEstablishYourClanObjective' }).Count -gt 0
    if ($hasPlanner) {
        $planner = @($actions | Where-Object { (Get-Arg $_ 'action') -ceq 'selectEstablishYourClanObjective' } | Select-Object -First 1)[0]
        # argumentValues may be narrowed by the Host to selectable goals, or still list all four.
        $values = @(Arg-Values $planner 'ObjectiveId')
        $snap = Get-Arg (Get-Arg $obs 'state') 'objectiveSnapshot'
        $pick = $null
        # Cheapest unmet objective first: the stub has no judgement of its own, so it finishes the leg with the
        # smallest remaining gap instead of grinding one leg until the decision budget ends. This exercises all
        # four EYC legs in a bounded run instead of spending every decision on the gold grind (contract 7.782).
        $stateNode = Get-Arg $obs 'state'
        $partyNode = Get-Arg $stateNode 'party'
        $identityNode = Get-Arg $stateNode 'identity'
        $economyNode = Get-Arg $stateNode 'economy'
        $membersNow = [double](Get-Arg $partyNode 'members')
        $capacityNow = [double](Get-Arg $partyNode 'sizeLimit')
        $renownNow = [double](Get-Arg $economyNode 'renown')
        $nextTierRenown = [double](Get-Arg $identityNode 'nextTierRequiredRenown')
        # A PartySize target above Native capacity cannot be reached until the clan tier rises, and the
        # tier needs exactly the Renown this run is short of. Choosing that leg first spends the whole
        # budget against a wall (contract 7.805).
        $partySizeUnreachable = $capacityNow -gt 0 -and $membersNow -ge $capacityNow -and $nextTierRenown -gt 0 -and $renownNow -lt $nextTierRenown
        $bestGap = $null
        foreach ($v in $values) {
            $node = Get-Arg $snap ([string]$v)
            if ($null -eq $node -or (Get-Arg $node 'met') -eq $true) { continue }
            $target = [double](Get-Arg $node 'target')
            $current = [double](Get-Arg $node 'current')
            if ($v -ceq 'partySize' -and $partySizeUnreachable) { continue }
            $gap = $target - $current
            if ($null -eq $bestGap -or $gap -lt $bestGap) { $bestGap = $gap; $pick = [string]$v }
        }
        # Fallback: first listed value, or a snapshot-derived unmet objective.
        if (-not $pick -and $values.Count -gt 0) { $pick = [string]$values[0] }
        if (-not $pick) {
            foreach ($o in @('gold','partySize','renown','companions')) {
                $node = Get-Arg $snap $o
                if ($null -ne $node -and (Get-Arg $node 'met') -ne $true) { $pick = $o; break }
            }
        }
        if (-not $pick) { $pick = 'partySize' }
        return @{ action = 'selectEstablishYourClanObjective'; arguments = @{ ObjectiveId = $pick }; rationale = 'deterministic: smallest remaining objective gap; selectable EYC objective' }
    }
    if ($actions.Count -eq 0) {
        if ($controls -ccontains 'done') { return @{ control = 'done'; rationale = 'deterministic: no further safe action' } }
        return @{ control = 'done'; rationale = 'deterministic: no current action or control' }
    }
    $conversationSelect = @($actions | Where-Object { (Get-Arg $_ 'action') -ceq 'missionConversationSelect' } | Select-Object -First 1)
    if ($conversationSelect.Count -eq 1) {
        $pick = Choose-MissionConversationOption $conversationSelect[0]
        if ($null -ne $pick) { return @{ action = 'missionConversationSelect'; arguments = @{ OptionId = $pick.id }; rationale = ('deterministic: mission conversation ' + $pick.reason) } }
    }
    if ($actions.Count -eq 1) {
        $a = $actions[0]
        $name = [string](Get-Arg $a 'action')
        if (-not $name) {
            $c = [string](Get-Arg $a 'control')
            if ($c -ceq 'observeAgain') { return @{ control = 'observeAgain'; waitSeconds = (Get-ObserveWaitSeconds $decisionInput); rationale = 'deterministic: wait for fresh Native observation' } }
            if ($c) { return @{ control = $c; rationale = 'deterministic: sole control' } }
        }
        if ($soleActionIsRead) { return @{ action = $name; arguments = Build-Arguments $a $obs; rationale = 'deterministic: sole Native read unlocks the route' } }
        return @{ action = $name; arguments = Build-Arguments $a $obs; rationale = 'deterministic: sole current action' }
    }
    # Multiple actions: prefer a state-advancing Native action by fixed priority.
    $priority = @('recruit','recruitOptions','tradeOptions','trade','tradeConfirm','partyTakeAll','inventoryTakeAll','partyScreenDone','inventoryDone','mapSettlementTargets','menuSelect','move','mapPartyTargets','pursue','dialogueSelect','dialogueContinue','battleSkip','battleFinish','incidentSelect','prisonerRecruitmentOptions','partyLootTransferOne')
    foreach ($want in $priority) {
        $a = @($actions | Where-Object { (Get-Arg $_ 'action') -ceq $want } | Select-Object -First 1)
        if ($a.Count -eq 1) { return @{ action = $want; arguments = Build-Arguments $a[0] $obs; rationale = 'deterministic: priority action' } }
    }
    $a0 = $actions[0]
    return @{ action = [string](Get-Arg $a0 'action'); arguments = Build-Arguments $a0 $obs; rationale = 'deterministic: fallback first action' }
}

if ($SelfTest) {
    function T([string]$name, [string]$json, [scriptblock]$assert) {
        $payload = $json | ConvertFrom-Json
        $d = Pick-Decision $payload
        if (-not (& $assert $d)) { throw "deterministic-provider-self-test-failed: $name -> $($d | ConvertTo-Json -Compress -Depth 8)" }
        "PASS $name"
    }
    T 'goal-classification' '{"allowedActions":[],"allowedControls":["supportedEstablishYourClanGoal","unsupportedGoal"],"goalScopeClassificationRequired":true,"observation":{}}' {
        param($d) $d.control -ceq 'supportedEstablishYourClanGoal'
    }
    T 'objective-planner-skips-party-size-capped-by-clan-tier' '{"allowedActions":[{"action":"selectEstablishYourClanObjective","arguments":["ObjectiveId"],"argumentValues":{"ObjectiveId":["gold","partySize","renown","companions"]}}],"allowedControls":[],"observation":{"state":{"party":{"members":20,"sizeLimit":20},"identity":{"nextTierRequiredRenown":50},"economy":{"renown":20,"gold":120},"objectiveSnapshot":{"gold":{"met":false,"current":120,"target":2000},"partySize":{"met":false,"current":20,"target":25},"renown":{"met":false,"current":20,"target":50},"companions":{"met":true}}}}}' {
        param($d) $d.action -ceq 'selectEstablishYourClanObjective' -and $d.arguments.ObjectiveId -ceq 'renown'
    }
    T 'objective-planner-skips-met-goal' '{"allowedActions":[{"action":"selectEstablishYourClanObjective","arguments":["ObjectiveId"],"argumentValues":{"ObjectiveId":["gold","partySize","renown","companions"]}}],"allowedControls":[],"observation":{"state":{"objectiveSnapshot":{"gold":{"met":true},"partySize":{"met":false},"renown":{"met":false},"companions":{"met":true}}}}}' {
        param($d) $d.action -ceq 'selectEstablishYourClanObjective' -and $d.arguments.ObjectiveId -ceq 'partySize'
    }
    T 'sole-action' '{"allowedActions":[{"action":"mapSettlementTargets","arguments":[],"argumentValues":{}}],"allowedControls":[],"observation":{}}' {
        param($d) $d.action -ceq 'mapSettlementTargets'
    }
    T 'priority-over-first' '{"allowedActions":[{"action":"move","arguments":[],"argumentValues":{}},{"action":"recruitOptions","arguments":[],"argumentValues":{}}],"allowedControls":[],"observation":{}}' {
        param($d) $d.action -ceq 'recruitOptions'
    }
    T 'encounter-attack-option-is-the-fight' '{"allowedActions":[{"action":"menuSelect","arguments":["MenuId","OptionId"],"argumentValues":{"MenuId":["encounter"],"OptionId":["attack","leave"]}}],"allowedControls":[],"observation":{"state":{"party":{"members":20,"heroHitPoints":100},"context":{"encounteredPartyId":"bandit-1"},"nearbyParties":[{"id":"bandit-1","members":12}]}}}' {
        param($d) $d.action -ceq 'menuSelect' -and $d.arguments.OptionId -ceq 'attack'
    }
    T 'sole-pursuit-outranks-observe' '{"allowedActions":[{"action":"pursue","arguments":["PartyId"],"argumentValues":{}}],"allowedControls":["observeAgain"],"observation":{"state":{}}}' {
        param($d) $d.action -ceq 'pursue'
    }
    T 'sole-native-read-beats-observe' '{"allowedActions":[{"action":"mapPartyTargets","arguments":[],"argumentValues":{}}],"allowedControls":["observeAgain"],"observation":{"state":{}}}' {
        param($d) $d.action -ceq 'mapPartyTargets'
    }
    T 'trade-amount-takes-the-largest-listed-cap' '{"allowedActions":[{"action":"trade","arguments":["Direction","ItemViewModelId","InventorySide","Amount"],"argumentValues":{"Direction":["buy"],"ItemViewModelId":["grain"],"InventorySide":["OtherInventory"],"Amount":[1,17]}}],"allowedControls":[],"observation":{"state":{"economy":{"gold":500}}}}' {
        param($d) $d.action -ceq 'trade' -and [int]$d.arguments.Amount -eq 17
    }
    T 'passive-observe-survives-without-a-read' '{"allowedActions":[{"action":"menuSelect","arguments":[],"argumentValues":{}}],"allowedControls":["observeAgain"],"observation":{"state":{}}}' {
        param($d) $d.control -ceq 'observeAgain'
    }
    T 'mission-conversation-decline-line' '{"allowedActions":[{"action":"missionConversationSelect","arguments":["OptionId"],"argumentValues":{"OptionId":["adg:131","adg:132"]},"optionTexts":[{"id":"adg:131","text":"带路吧。"},{"id":"adg:132","text":"我得先处理另一件事。"}]}],"allowedControls":[],"observation":{"state":{}}}' {
        param($d) $d.action -ceq 'missionConversationSelect' -and $d.arguments.OptionId -ceq 'adg:132'
    }
    T 'mission-conversation-prefers-last-listed' '{"allowedActions":[{"action":"missionConversationSelect","arguments":["OptionId"],"argumentValues":{"OptionId":["adg:1","adg:2"]},"optionTexts":[{"id":"adg:1","text":"好。"},{"id":"adg:2","text":"开始吧。"}]}],"allowedControls":[],"observation":{"state":{}}}' {
        param($d) $d.action -ceq 'missionConversationSelect' -and $d.arguments.OptionId -ceq 'adg:2'
    }
    T 'companion-hire-offer-outranks-leave' '{"allowedActions":[{"action":"dialogueSelect","arguments":["OptionId"],"argumentValues":{"OptionId":["player_is_leaving_neutral_or_friendly","main_option_faction_hire"]}}],"allowedControls":[],"observation":{}}' {
        param($d) $d.action -ceq 'dialogueSelect' -and $d.arguments.OptionId -ceq 'main_option_faction_hire'
    }
    T 'companion-quote-accepts-price-over-leave' '{"allowedActions":[{"action":"dialogueSelect","arguments":["OptionId"],"argumentValues":{"OptionId":["player_is_leaving_neutral_or_friendly","player_companion_hire_response_1","player_companion_hire_response_2"]}}],"allowedControls":[],"observation":{}}' {
        param($d) $d.action -ceq 'dialogueSelect' -and $d.arguments.OptionId -ceq 'player_companion_hire_response_1'
    }
    T 'companion-business-line-before-leave' '{"allowedActions":[{"action":"dialogueSelect","arguments":["OptionId"],"argumentValues":{"OptionId":["player_is_leaving_neutral_or_friendly","wanderer_meet_player_response2"]}}],"allowedControls":[],"observation":{}}' {
        param($d) $d.action -ceq 'dialogueSelect' -and $d.arguments.OptionId -ceq 'wanderer_meet_player_response2'
    }
    T 'legal-tuple-complete' '{"allowedActions":[{"action":"recruit","arguments":["ownerId","troopId","slot","confirmPartySizeWarning"],"argumentValues":{"ownerId":["CharacterObject_1789","CharacterObject_1790"],"troopId":["imperial_recruit"],"slot":[0,1],"confirmPartySizeWarning":[false]},"legalTuples":[{"ownerId":"CharacterObject_1790","troopId":"imperial_recruit","slot":0,"cost":20,"ownerName":"x","confirmPartySizeWarning":false}]}],"allowedControls":[],"observation":{}}' {
        param($d)
        $names = @($d.arguments.Keys)
        $extra = @($names | Where-Object { @('ownerId','troopId','slot','confirmPartySizeWarning') -cnotcontains $_ })
        $d.action -ceq 'recruit' -and $d.arguments.ownerId -ceq 'CharacterObject_1790' -and [int]$d.arguments.slot -eq 0 -and $extra.Count -eq 0
    }
    'DETERMINISTIC-PROVIDER-SELF-TEST: ALL PASS'
    exit 0
}
$listener = [System.Net.HttpListener]::new()
$null = $listener.Prefixes.Add("http://127.0.0.1:$Port/")
$listener.Start()
if ($ReadyFile) { [IO.File]::WriteAllText($ReadyFile, 'ready') }
try {
    while ($listener.IsListening) {
        $ctx = $listener.GetContext()
        try {
            $path = $ctx.Request.Url.AbsolutePath
            if ($path -ceq '/v1/models' -or $path -ceq '/models') {
                $body = @{ object='list'; data=@(@{ id=$modelId; object='model' }) } | ConvertTo-Json -Depth 6 -Compress
            }
            elseif ($path -ceq '/v1/chat/completions' -or $path -ceq '/chat/completions') {
                $reader = New-Object IO.StreamReader($ctx.Request.InputStream, $ctx.Request.ContentEncoding)
                $reqJson = $reader.ReadToEnd(); $reader.Dispose()
                $api = $reqJson | ConvertFrom-Json
                $userMsg = @($api.messages | Where-Object { (Get-Arg $_ 'role') -ceq 'user' } | Select-Object -First 1)
                $input = $null
                if ($userMsg.Count -eq 1) { $decisionInput = [string](Get-Arg $userMsg[0] 'content') | ConvertFrom-Json } else { $decisionInput = $null }
                $decision = Pick-Decision $decisionInput
                $content = $decision | ConvertTo-Json -Depth 10 -Compress
                $body = @{
                    id='chatcmpl-deterministic'; object='chat.completion'; model=$modelId
                    choices=@([ordered]@{ index=0; message=[ordered]@{ role='assistant'; content=$content }; finish_reason='stop' })
                    usage=[ordered]@{ prompt_tokens=1; completion_tokens=1; total_tokens=2 }
                } | ConvertTo-Json -Depth 10 -Compress
            }
            else { $ctx.Response.StatusCode = 404; $body = '{}' }
            $bytes = [Text.Encoding]::UTF8.GetBytes($body)
            $ctx.Response.ContentType = 'application/json; charset=utf-8'
            $ctx.Response.ContentLength64 = $bytes.Length
            $ctx.Response.OutputStream.Write($bytes, 0, $bytes.Length)
        }
        finally { $ctx.Response.Close() }
    }
}
finally { if ($listener.IsListening) { $listener.Stop() }; $listener.Close() }
