#requires -Version 7.0
# Run in a fresh pwsh process for each Managed directory and each DLL.
# The test reads metadata and executes only the mod's contract checks.
param(
    [Parameter(Mandatory)][string]$Managed,
    [Parameter(Mandatory)][string]$Dll,
    [Parameter(Mandatory)][ValidateSet('Stable','Pad')][string]$Track,
    [switch]$BeforePatch
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'BelowNormal'
$old = 'DB6DF02425391BD55A5E07376A2847066822175BA32906FF6A8880F8AECC707E'
$new = '7C7E0A28AEC38A75F314EEF820001E8D0E1504B7F96AC48F90ADDAE3803F9EFC'
$hash = (Get-FileHash -LiteralPath "$Managed\Assembly-CSharp.dll").Hash
if ($hash -notin @($old, $new)) { throw 'Unreviewed game fixture.' }
$expected = $hash -eq $old -or !$BeforePatch
$version = if ($Track -eq 'Pad') { '1.9.0.0' } elseif ($BeforePatch) { '1.8.0.4' } else { '1.8.0.5' }
$names = 'Trade Cargo Modifiers Containers Scavengers StartingPools Body Upgrades NpcAmmo TooltipMore Recipes TradeAccess GiftStack ChipPreview StationLinks'.Split(' ')
if ($Track -eq 'Pad') { $names += 'Controller' }
foreach ($file in 'UnityEngine.CoreModule','UnityEngine','UnityEngine.UI','UnityEngine.UIModule','Unity.TextMeshPro','Rewired_Core','Assembly-CSharp') {
    $assembly = [Reflection.Assembly]::LoadFrom("$Managed\$file.dll")
    if ((Get-FileHash -LiteralPath $assembly.Location).Hash -ne (Get-FileHash -LiteralPath "$Managed\$file.dll").Hash) {
        throw "Conflicting assembly in this process $file"
    }
}
$mod = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Dll).Path)
if ((Get-FileHash -LiteralPath $mod.Location).Hash -ne (Get-FileHash -LiteralPath $Dll).Hash) { throw 'Mixed candidate' }
if ($mod.GetType('ItemIntelligence.ModMain',$true).GetField('Version').GetRawConstantValue() -cne $version) { throw 'Wrong version' }
$gate = $mod.GetType('ItemIntelligence.Game11',$true)
$flags = [Reflection.BindingFlags]'NonPublic,Static'
$enum = $gate.GetNestedType('Feature','NonPublic')
$allows = $gate.GetMethod('Allows',$flags)
$summary = $gate.GetMethod('Summary',$flags)
$api = $gate.GetMethod('Check',$flags)
if ([Enum]::GetNames($enum) -join ' ' -cne ($names -join ' ')) { throw 'Unexpected coverage' }
$invalid = @($null, '', 'unknown', ('0'*64), $hash.Substring(0,63), ($hash+'0'), ('0'+$hash.Substring(1)), $hash.Replace('A','G'))
$accepted = 0
$errors = [Collections.Generic.List[string]]::new()
"game=$hash QII=$version sha=$((Get-FileHash -LiteralPath $Dll).Hash) before=$BeforePatch"
foreach ($name in $names) {
    $f = [Enum]::Parse($enum,$name)
    foreach ($bad in $invalid) {
        if ($allows.Invoke($null,@($bad,$f))) { throw "Accepted invalid fingerprint $name" }
    }
    $value = $allows.Invoke($null,@($hash,$f))
    if ($value) { $accepted++ }
    try { $raw = $api.Invoke($null,@($f)) } catch { $raw = $_.Exception.GetBaseException().Message }
    if ($value -ne $expected -or $value -ne $allows.Invoke($null,@($hash.ToLowerInvariant(),$f)) -or $raw -isnot [bool] -or !$raw) {
        $errors.Add("$name allows=$value API=$raw")
    }
}
"accepted=$accepted/$($names.Count) direct API checks=$($names.Count) invalid hashes=$($invalid.Count * $names.Count)"
$summary.Invoke($null,@($hash))
if ($errors.Count) { throw ($errors -join ', ') }
if (!$BeforePatch) {
    $extra = [Enum]::ToObject($enum,9999)
    if ($allows.Invoke($null,@($hash,$extra))) { throw 'Unregistered feature accepted' }
    $profile = $gate.GetNestedType('Profile','NonPublic')
    $instance = [Reflection.BindingFlags]'Instance,NonPublic'
    $ctor = $profile.GetConstructors($instance)[0]
    $grant = [Array]::CreateInstance($enum,1)
    $grant.SetValue([Enum]::Parse($enum,'Trade'),0)
    $subset = $ctor.Invoke(@($hash,'test',$grant))
    $probe = $profile.GetMethod('Allows',$instance)
    if (!$probe.Invoke($subset,@($grant.GetValue(0))) -or $probe.Invoke($subset,@([Enum]::Parse($enum,'TradeAccess')))) {
        throw 'Explicit feature scope not respected'
    }
    $station = $assembly.GetType('MGSC.Station',$true)
    $member = $gate.GetMethod('Member',$flags)
    if (!$member.Invoke($null,@($station,'OwnerFactionId',[string])) -or
         $member.Invoke($null,@($station,'OwnerFactionId',[int])) -or
         $member.Invoke($null,@($station,'__missing__',[string]))) { throw 'Member guard failed' }
    $inputs = $assembly.GetType('MGSC.InputController',$true)
    $method = $gate.GetMethod('Method',$flags)
    if (!$method.Invoke($null,@($inputs,'Update',[void],$false,[type[]]@())) -or
         $method.Invoke($null,@($inputs,'Update',[void],$true,[type[]]@())) -or
         $method.Invoke($null,@($inputs,'Update',[bool],$false,[type[]]@())) -or
         $method.Invoke($null,@($inputs,'Update',[void],$false,[type[]]@([int])))) { throw 'Method guard failed' }
    'Negative controls OK: unknown feature, unreviewed feature on valid profile, missing/wrong field, static/return/arity mismatch'
}
'PASS metadata only'
