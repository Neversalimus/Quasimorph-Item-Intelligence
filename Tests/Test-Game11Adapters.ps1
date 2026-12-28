#requires -Version 7.0
# In-memory test. Invoke in a fresh pwsh process. No Harmony or Unity startup.
param(
    [Parameter(Mandatory)][string]$Managed,
    [Parameter(Mandatory)][string]$Dll,
    [string]$SourceRoot = (Split-Path -Parent $PSScriptRoot)
)
$ErrorActionPreference = 'Stop'
[Diagnostics.Process]::GetCurrentProcess().PriorityClass = 'BelowNormal'
foreach ($name in 'UnityEngine.CoreModule','UnityEngine','UnityEngine.UI','UnityEngine.UIModule','Unity.TextMeshPro','Rewired_Core','Assembly-CSharp') {
    [void][Reflection.Assembly]::LoadFrom("$Managed\$name.dll")
}
$gate = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Dll).Path).GetType('ItemIntelligence.Game11',$true)
$hash = (Get-FileHash -LiteralPath "$Managed\Assembly-CSharp.dll").Hash
foreach ($file in 'Microsoft.CodeAnalysis.dll','Microsoft.CodeAnalysis.CSharp.dll') {
    Add-Type -Path (Join-Path $PSHOME $file)
}
function Get-QiiMembers([string]$name) {
    $text = [IO.File]::ReadAllText("$SourceRoot\Source\$name.cs")
    [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($text).GetRoot().DescendantNodes()
}
$rates = @(Get-QiiMembers 'ModMain.EnemyAmmo' | Where-Object {
    $_.GetType().Name -eq 'MethodDeclarationSyntax' -and $_.Identifier.ValueText -eq 'ReadNpcAmmoRate'
})
$names = 'IsAuditedFeatureAssembly','IsCurrentSourceFamilyAssembly','IsCurrent103TradeAssembly','IsCurrent103CargoSpawnAssembly','IsCurrentScavengerAssembly','IsCurrentContainerSaveEstimateAssembly','IsCurrentLootModifiersAssembly'
$contracts = @(Get-QiiMembers 'ModMain.CompatibilityFeatureGates')
$methods = @($contracts | Where-Object { $_.GetType().Name -eq 'MethodDeclarationSyntax' -and $_.Identifier.ValueText -in $names })
$constants = @($contracts | Where-Object { $_.GetType().Name -eq 'FieldDeclarationSyntax' -and $_.Modifiers.ToString() -match '\bconst\b' })
if ($rates.Count -ne 1 -or $methods.Count -ne $names.Count) { throw 'Cannot identify real production adapters' }
$members = ($constants+$methods+$rates | ForEach-Object { $_.ToFullString() }) -join [Environment]::NewLine
$math = [IO.File]::ReadAllText("$SourceRoot\Source\EnemyAmmoMath.cs")
$driver = @"
#define QII_UNITY_6000_6
using System;
using System.Reflection;
using System.Collections.Generic;
$math
namespace ItemIntelligence {
    public static class GateAdapterFixture {
        static string _compatAssemblySha256;
        static bool _compatStaticChecked = true;
        static void RunCompatibilityShieldStatic() { throw new Exception("Unexpected bootstrap"); }
        static void LogRuntimeBoundaryWarningOnce(string k,string m,Exception e) { throw e; }
        static class Game11 {
            public static Type Real;
            public static string Missing = "";
            public enum Feature { NpcAmmo, Trade, Cargo, StartingPools, Modifiers, Containers, Scavengers }
            public static bool HasProfile(string h) {
                return (bool)Real.GetMethod("HasProfile",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{h});
            }
            public static bool Allows(string h,Feature f) {
                if (f.ToString()==Missing) return false;
                var value=Enum.Parse(Real.GetNestedType("Feature",BindingFlags.NonPublic),f.ToString());
                return (bool)Real.GetMethod("Allows",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{h,value});
            }
        }
        class AmmoRecord {}
        class WeaponRecord {
            public string RequiredAmmo="ammo", DefaultAmmoId="round";
            public List<string> Firemodes=new List<string>{"one","four"};
        }
        class FireModeRecord { public int AmmoPerShot; }
        class Items { public T GetSimpleRecord<T>(string id,bool ignore) where T:new() {return new T();} }
        class Modes {
            public FireModeRecord GetRecord(string id,bool ignore) {return new FireModeRecord{AmmoPerShot=id=="one"?1:4};}
        }
        static class Data {public static Items Items=new Items(); public static Modes Firemodes=new Modes();}
        static readonly HashSet<string> KnownItemIds=new HashSet<string>{"round"};
        static WeaponRecord GetBaseWeaponRecord(string id) {return new WeaponRecord();}
        $members
        static void AssertCase(string name, int rate,bool modern) {
            string ammo;
            if (ReadNpcAmmoRate("gun",out ammo)!=rate || ammo!="round" ||
                IsCurrent103TradeAssembly()!=modern || IsCurrent103CargoSpawnAssembly()!=modern ||
                IsCurrentSourceFamilyAssembly()!=modern || IsCurrentLootModifiersAssembly()!=modern ||
                IsCurrentContainerSaveEstimateAssembly()!=modern || IsCurrentScavengerAssembly()!=modern) throw new Exception(name);
        }
        public static void Run(Type real,string current) {
            Game11.Real=real;
            _compatAssemblySha256=current;
            AssertCase("mean of 1 and 4, rounded up",3,true);
            Game11.Missing="NpcAmmo";
            AssertCase("no implicit legacy rate for missing API",-1,true);
            Game11.Missing="StartingPools";
            string ammo;
            if(IsCurrentSourceFamilyAssembly() || !IsCurrent103TradeAssembly() ||
               ReadNpcAmmoRate("gun",out ammo)!=3) throw new Exception("gate isolation");
            Game11.Missing="";
            _compatAssemblySha256=new string('0',64);
            AssertCase("unsupported",-1,false);
            _compatAssemblySha256="D72CD91F98DE4D6CCE8EE420AC1A906D89E68BA0CB164694D266B56F46339EBE";
            AssertCase("legacy adapter only",1,true);
        }
    }
}
"@
Add-Type -TypeDefinition $driver
[ItemIntelligence.GateAdapterFixture]::Run($gate,$hash)
"PASS production adapters $hash. Synthetic NPC modes 1, 4 -> 3. Missing NpcAmmo -> unknown. StartingPools isolated. Unknown and legacy controls."
