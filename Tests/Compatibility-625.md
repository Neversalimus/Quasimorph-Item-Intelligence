# Quasimorph 1.1.625s compatibility

The two supported 1.1 builds have separate profiles in `Source/Game11.cs`. Each profile lists the reviewed features explicitly. A probe is cached per feature and profile. A missing member blocks its feature. Unrecognized builds cannot use the 1.1 adapters. Existing data checks and circuit breakers still apply. This review does not grant global VERIFIED status.

| Steam build | Game | Assembly-CSharp SHA-256 |
| --- | --- | --- |
| 27476752 | 1.1.624s.294610b | DB6DF02425391BD55A5E07376A2847066822175BA32906FF6A8880F8AECC707E |
| 27669197 | 1.1.625s.8c7ca4c | 7C7E0A28AEC38A75F314EEF820001E8D0E1504B7F96AC48F90ADDAE3803F9EFC |

## Review scope

Normalized IL, type layouts and public data contracts matched for the 242 reviewed game types, including nested types. The 3959 methods in that set cover the following feature groups. Six other paired types changed and one compiler-generated type was added. The implications of station capture and controller targeting need a live check.

| Gate | Evidence and boundary |
| --- | --- |
| Trade | TradeSystem prices, trade points, storage and current station receipts. Next and batch quotes are estimates. |
| TradeAccess | Live owner, station status, reputation, points and shuttle restrictions. StorySystem can change ownership. A changed owner invalidates the old quote and triggers a rescan. Missing context stays unknown. |
| Cargo | Cargo creation, transfer and visible storage APIs. |
| Modifiers | Creature bonuses and fractional roll handling. |
| Containers | Container records, manual drops and subtype exclusions. Read categories from game records. |
| Scavengers | Mission sides, victim, tech level, purge bonuses and Bramfatura. Mission rewards precede story capture. |
| StartingPools | Starting equipment and faction pool readers. Check live pool availability separately. |
| Body | Generated augmentations, implants and wound drop lists. |
| Upgrades | Project types and grade tables for modified items. |
| NpcAmmo | Inventory eligibility and fire mode costs. Missing metadata must never use a legacy multiplier of one. |
| TooltipMore | Action lookup and native item tooltip expansion and restoration. |
| Recipes | Live workbenches, perks, departments, research, receipts and cargo. |
| GiftStack | Death gift disassembly and the current ammo stack limit. |
| ChipPreview | Winning datadisk component and the actual instance unlock ID. |
| StationLinks | Exact station ID, body, current owner and receipts. A station with a recipe may have no stock. |
| Controller (1.9 only) | InputController, GameKey, navigation and Rewired. The key table and both Rewired DLLs match. The combat targeting change belongs to SelectShootTarget. That view is outside the browser entry list. |

The item table now lists `christmas_hat` as Common Holiday at tech level 1. The tutorial NPC receives it once through GrantedItems. No exceptions for those IDs are needed. The 33 faction name rows match in all eleven languages. The translation changes affect 59 German strings, one English string and one Japanese string.

## Reproduction

Use PowerShell 7 in a fresh process for each game directory. Set `$managed` to the exact Managed folder and `$dll` to the candidate. For 1.9 use `Pad` in place of `Stable`. Run from the checkout root.

```powershell
pwsh -NoProfile -File Tests/Test-Game11Contracts.ps1 -Managed $managed -Dll $dll -Track Stable
pwsh -NoProfile -File Tests/Test-Game11Adapters.ps1 -Managed $managed -Dll $dll
pwsh -NoProfile -File BUILD_AND_STAGE.ps1 -Mode RELEASE -ContractsOnly
```

Use `-BeforePatch` with the first script to reproduce the closed gates in 1.8.0.4 or the 1.9 R7 candidate. The adapter test mixes production readers and metadata with isolated weapon records. It checks a two-mode weapon, a missing probe, independent feature failures and legacy/unknown hash handling.

Before release, check a fresh isolated campaign with each exact package on 27669197. Verify F2, search in two languages, live station prices and access, and owner changes. In 1.9 also verify the controller entry chord, search, Back, mouse handoff, vanilla dropdowns, and normal targeting after exit. Record actual hardware separately from simulated input.
