#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$SourceRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$GameLocalizationTsv = '',
    [string]$GameLocalizationSource = ''
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
foreach ($name in @('Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll')) {
    Add-Type -Path (Join-Path $PSHOME $name)
}
$identity = 'QiiTradeRows_' + [guid]::NewGuid().ToString('N')
function Read-TradeRowSource([string]$file) {
    $path = Join-Path $SourceRoot ('Source/ModMain.' + $file + '.cs')
    $tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText([IO.File]::ReadAllText($path))
    $tree.GetRoot()
}
$whole = foreach ($file in 'BrowserModels','TradePresentation','TradeRestrictions','TradeRowAccess','TradeRowFocus','BrowserViewportMath') {
    (Read-TradeRowSource $file).Members | ForEach-Object ToFullString
}
$embedded = foreach ($pair in @(
    @{File='TradeLayoutCompatibility';Method='AddTradeStationCardCompat'},
    @{File='BrowserUI';Method='ScrollBrowserRows'},
    @{File='Factions';Method='ResolveFactionDisplayName'},
    @{File='Runtime';Method='HumanizeIdentifier'}
)) {
    $members = @((Read-TradeRowSource $pair.File).DescendantNodes() | Where-Object {
        $_.GetType().Name -eq 'MethodDeclarationSyntax' -and $_.Identifier.ValueText -eq $pair.Method
    })
    if ($members.Count -ne 1) { throw "Missing $($pair.Method)" }
    $members[0].ToFullString()
}
$fixture = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'TradeRowCases.cs'))
# This optional mode reads three declarations from the verified 1.1 export.
# The test never constructs the game's Localization object or writes preferences.
$readers = @"
public enum Lang : byte { EnglishUS, Russian, German, French, Spanish, Polish, Turkish, BrazilianPortugal, Korean, Japanese, ChineseSimp }
public static bool HasKey(string key) => Singleton<Localization>.Instance.currentDict.ContainsKey(key);
public static string Get(string key,Lang language) => Singleton<Localization>.Instance.db[language][key];
"@
if ($GameLocalizationSource) {
    if ((Get-FileHash -LiteralPath $GameLocalizationSource).Hash -ne '03DFDBAD657CF06FBBC5DF9B4A97EE61111FEBC2A31A4A12517ABB2BBF9B8A8F') {
        throw 'Expected the shared Quasimorph 1.1.624s / 1.1.625s localization reader.'
    }
    $gameTree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText(
        [IO.File]::ReadAllText((Resolve-Path -LiteralPath $GameLocalizationSource).Path))
    $decls = @($gameTree.GetRoot().DescendantNodes() | Where-Object {
        ($_.GetType().Name -eq 'EnumDeclarationSyntax' -and $_.Identifier.ValueText -eq 'Lang') -or
        ($_.GetType().Name -eq 'MethodDeclarationSyntax' -and (
            $_.Identifier.ValueText -eq 'HasKey' -or
            ($_.Identifier.ValueText -eq 'Get' -and $_.ParameterList.Parameters.Count -eq 2 -and
             $_.ParameterList.Parameters[1].Type.ToString() -eq 'Lang')))
    })
    if ($decls.Count -ne 3) { throw 'Expected Lang, HasKey and Get(string, Lang).' }
    $readers = ($decls | ForEach-Object ToFullString) -join [Environment]::NewLine
    Write-Host 'Using exported 1.1 Lang, HasKey and Get(string, Lang) with an isolated table fixture.'
}
$names = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'TradeFactionCases.cs')).Replace('// LOCALIZATION READERS',$readers)
$fixture = "#define QII_UNITY_6000_6" + [Environment]::NewLine + $fixture + [Environment]::NewLine + $names
$unit = $fixture.Replace('// ACTUAL METHODS', ($embedded -join [Environment]::NewLine)) +
    [Environment]::NewLine + ($whole -join [Environment]::NewLine)
Add-Type -TypeDefinition ($unit.Replace('ItemIntelligence', $identity)) -WarningAction Stop
$owner = ($identity + '.ModMain') -as [type]
$owner::Run((Join-Path $SourceRoot 'WORKSHOP_CONTENT/Localization'),$GameLocalizationTsv)
