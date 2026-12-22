#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$TableRoot, [string]$ModeAuditTsv = '', [string]$SourceRoot = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($name in @('Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll')) { Add-Type -Path (Join-Path $PSHOME $name) }
$identity = 'QiiCampaign_' + [guid]::NewGuid().ToString('N')
$trees = @{}
function Get-QiiCampaignMember([string]$file, [string]$name) {
    if (-not $trees.ContainsKey($file)) {
        $trees[$file] = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText((Join-Path $SourceRoot ('Source/' + $file))))
    }
    $members = @($trees[$file].GetRoot().DescendantNodes() | Where-Object {
        $_.GetType().Name -in @('MethodDeclarationSyntax','ClassDeclarationSyntax','StructDeclarationSyntax','VariableDeclaratorSyntax') -and $_.Identifier.ValueText -eq $name
    })
    if ($members.Count -ne 1) { throw "Expected one production member: $file/$name" }
    if ($members[0].GetType().Name -eq 'VariableDeclaratorSyntax') { return $members[0].Parent.Parent.ToFullString() }
    return $members[0].ToFullString()
}
# Compile unmodified production declarations against small 1.1 API stand-ins.
# Files are local game table exports. No Unity process or save data is used.
$parts = [ordered]@{
    Ammo = 'RecipeChipSourcesReady RecipeChipSourcesPending'
    Runtime = 'DisassemblyOutput RecipeDef RecipeUse AddToList FactionTechUnlock FactionRewardView'
    CoreIndexes = 'UsedInRecipes CraftedFromRecipes RecipesById KnownItemIds BuildRecipeIndex BuildStationProductionIndex'
    DataAccess = 'ExtractItemQuantities ExtractItemQuantitiesInto ExtractSingleItemQuantity AddQuantity'
    Disassembly = 'DisassemblySource DisassemblyOutputsByItem DisassemblySourcesByOutputItem _disassemblyRollChancePercent IndexDisassemblyForItem MergeCanonicalDisassemblyOutput IndexCanonicalDisassemblySources FormatDisassemblyOutput FormatDisassemblySource'
    DisassemblyYield = 'FormatDisassemblyYield FormatDisassemblyRolls'
    DisassemblyChance = 'GetDirectDisassemblyChancePercent _disassemblyDeathGiftItemId'
    Loot = 'LootEnemySource'
    LootIndexes = 'LootEnemySourcesByItem AddLootEnemySource'
    LootPresentation = 'FormatEnemyLootQuantity GetEnemyLootResultLabel'
    ScavengerMissionChance = 'ScavengerSide ScavengerSides AddExactScavengerClassChance'
    ScavengerMissionPoolMath = 'ScavengerPoolStats CountExactScavengerPool IsExactScavengerCandidate TryBuildExactScavengerWhitelist'
    ScavengerMissionPresentation = 'ScavengerMissionChanceRow AddBrowserScavengerMissionRows FormatScavengerPercent'
    LootRewardSources = 'InvokeFactionRewardTradeItems BuildFactionMissionRewardPoolSources VisibleRewardLimits RewardLimits'
    Trade = 'InvokeFactionTradeItems'
    Factions = 'GetFactionTechLevelLimit BuildFactionRewardView GetCurrentFactionTechLevel'
    LootSpecialSources = 'LootSpecialSource LootSpecialSourcesByItem AddLootSpecialSource ResolveLootSpecialResult'
}
$members = foreach ($entry in $parts.GetEnumerator()) {
    foreach ($member in $entry.Value.Split(' ')) { Get-QiiCampaignMember ('ModMain.' + $entry.Key + '.cs') $member }
}
$pieces = foreach ($file in 'RecipeDetails','TradeRestrictions','StationProduction','RecipeStations','EnemyGrants','RecipeStationFocus') {
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
        [IO.File]::ReadAllText((Join-Path $SourceRoot ('Source/ModMain.' + $file + '.cs'))))
    $tree.GetRoot().Members | ForEach-Object ToFullString
}
$fixture = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'CampaignAccuracyCases.cs'))
$fixture += [Environment]::NewLine + [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'RecipeAndLootCases.cs'))
$unit = $fixture.Replace('// ACTUAL MEMBERS', ($members -join [Environment]::NewLine)) +
    [Environment]::NewLine + ($pieces -join [Environment]::NewLine)
Add-Type -TypeDefinition ($unit.Replace('ItemIntelligence', $identity)) -WarningAction Stop
$owner = ($identity + '.ModMain') -as [type]
$owner::Run((Resolve-Path -LiteralPath $TableRoot).Path)
if ($ModeAuditTsv) {
    $owner::CrossCheckModes([IO.File]::ReadAllLines((Resolve-Path -LiteralPath $ModeAuditTsv)))
}
