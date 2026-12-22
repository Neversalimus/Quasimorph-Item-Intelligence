#requires -Version 7.0
[CmdletBinding()]
param([string]$SourceRoot = (Split-Path -Parent $PSScriptRoot))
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
    @{File='BrowserUI';Method='ScrollBrowserRows'}
)) {
    $members = @((Read-TradeRowSource $pair.File).DescendantNodes() | Where-Object {
        $_.GetType().Name -eq 'MethodDeclarationSyntax' -and $_.Identifier.ValueText -eq $pair.Method
    })
    if ($members.Count -ne 1) { throw "Missing $($pair.Method)" }
    $members[0].ToFullString()
}
$fixture = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'TradeRowCases.cs'))
$unit = $fixture.Replace('// ACTUAL METHODS', ($embedded -join [Environment]::NewLine)) +
    [Environment]::NewLine + ($whole -join [Environment]::NewLine)
Add-Type -TypeDefinition ($unit.Replace('ItemIntelligence', $identity)) -WarningAction Stop
$owner = ($identity + '.ModMain') -as [type]
$owner::Run((Join-Path $SourceRoot 'WORKSHOP_CONTENT/Localization'))
