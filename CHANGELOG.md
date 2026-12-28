# Changelog

## 1.8.0.5

For Quasimorph 1.1.625s.8c7ca4c (Steam build 27669197). Also supports 1.1.624s.

- Restored price estimates and trade restrictions after the game update.
- Restored station recipes, map links, chip previews and loot details, including ammunition issued to enemies.
- On unsupported builds, the mod hides details it can’t verify.

## 1.8.0.4

For Quasimorph 1.1.624s.294610b (Steam build 27476752).

- Each station now shows your reputation and the minimum for that trade when your reputation is too low.
- Point to a station or use the up and down arrows to see its owner and all restrictions. On Xbox controllers, use LB and RB. Selecting the station still opens the map.
- Shuttle restrictions appear separately from the conditions for trading at the station.

## 1.8.0.3

For Quasimorph 1.1.624s.294610b (Steam build 27476752).

- Recipe requirements show the full skill name and rank. Chip links appear as soon as they finish loading.
- A chip opened with F2 keeps its own result in the tooltip. Catalog and search results no longer inherit it.
- Station recipes list all materials and products. You can also see where a material is used without producing an item. Select a station to find it on the map.
- Dismantling a death gift shows the full ammunition stack for your campaign. Enemy equipment counts include repeated issues of the same item.
- Scavengers show the opponent and reward chance for each side of a mission.
- When several chip records share an ID, recipe links and odds follow the record used by the game.

## 1.8.0.2

For Quasimorph 1.1.624s.294610b (Steam build 27476752).

- Fixed damage and critical damage per AP for weapons that change projectiles between firing modes. Scatter now identifies the value from the game tooltip.
- Restored station and Magnum recipes with no material inputs, including water production and sorbent pills.
- Added workbench names, missing skill ranks, production requirements and base production times.
- Fixed faction rewards in Loot after changes in reputation or technology.
- Fixed `type:` searches for composite items.
- Separated trade restrictions from price estimates. Updated language switching and translations.

## 1.8.0.1

Fix overlapping dropdowns when using a controller in New Game → Customise → Operator or Options. Item Intelligence now preserves Quasimorph's own controller navigation when entering menus and closing search. No configuration or save changes are required.

## 1.8.0.0

Item Intelligence 1.8.0.0 for Quasimorph 1.1 (Artificial Idiot, Steam build 27476752).
Updated NPC ammunition, loot and stock-sensitive trade data. Fixed Esc, native Alt details after scrolling and recipe links to full chip contents. Includes the new armor parts and imported weapon unlocks.
Для Quasimorph 1.1 обновлены источники боеприпасов, добыча и цены. Исправлены Esc, Alt-подсказки после прокрутки и переход из рецепта ко всему содержимому чипа.
Quasimorph 1.0.4 users / Для старой версии 1.0.4 используйте v1.7.43.5
https://github.com/Neversalimus/Quasimorph-Item-Intelligence/releases/tag/v1.7.43.5

## v1.7.43.5 — 2026-11-06

- Fixed chip recipe links for every piece of an armor set, including helmets, leggings and boots.
- Included default ammunition unlocked together with weapons. Chip chances retain the original pool weights and account for shared unlocks.
- Added **Weapon type** to the Weapons catalog, using the game's classifications instead of item ID keywords.
- Added search by localized weapon classes and built-in perks, with `weapon:` / `class:` and `perk:` / `trait:` filters.
- Updated search hints and chip explanations in all 11 supported languages.

## v1.7.43.5-test1 — 2026-11-06

- Fixed chip recipe links for all pieces of an armor set.
- Included default ammunition unlocked together with a weapon. Probabilities still use the original chip pool and count shared unlocks once per entry.
- Added a weapon-type selector to the Weapons catalog using the game’s classifications.
- Search now finds weapons by their localized class and built-in perks. Added `weapon:` / `class:` and `perk:` / `trait:` filters; `type:` also recognizes weapon classes.
- Updated search hints and chip explanations in all 11 languages.

## v1.7.43.4 — 2026-10-29

- Added spoilage results to **Overview** and **Recipes**, with clickable links to the resulting items.
- Added the reverse relation: resources now list the items that can spoil into them. This covers food and perishable quasimorph equipment.
- Added shelf lives for fresh items and a note that refrigeration pauses spoilage. Each step of a spoilage chain is shown separately.
- Translated the new labels into all 11 supported languages.
- Reduced repeated catalog sorting and unnecessary work when opening the browser.
- Improved browser history, tab-scroll and ship-stock state handling, and expanded automated regression checks.

## v1.7.43.4-test4 — 2026-10-29

- Show what perishable items turn into in Overview and Recipes, with clickable links to the resulting items.
- Show the reverse relation on each result: which items can spoil into it, including perishable quasimorph equipment as well as food.
- Show shelf lives for fresh items and explain that refrigeration pauses spoilage. Multi-step chains remain separate direct transformations.
- Read the game's spoilage table and expirable item components once per index generation, with isolated failure handling and session cleanup. Add behavior tests and translations in all 11 supported languages.

## v1.7.43.4-test3 — 2026-10-28

- Reuse the catalog's sorted item IDs when its candidates, localized-name revision, culture and sort settings are unchanged. Filters still read current data; Tech sorting always uses current record values.
- Construct the browser and catalog while inactive and keep unused pooled item rows inactive, avoiding early Unity/TMP enable callbacks.
- Add direct cache and production catalog-refresh tests, regression-sensitivity cases and per-stage opening diagnostics.

## v1.7.43.4-test2 — 2026-10-28

- Moved browser back history, tab selection and per-tab scroll into an independent component with private collections and explicit lifecycle operations.
- Kept native overlay closure ahead of Back restoration, Trade's same-tab price refresh and the clicked loot-header anchor. Added direct state tests and production adapter cases for these paths.
- Replaced the loot-anchor source-spelling check with a behavior test and added regression-sensitivity cases for navigation state.

## v1.7.43.4-test1 — 2026-10-28

- Moved the inspected ship-stock snapshot and polling schedule into an independent component. The Overview adapter keeps UI access; the monitor retains no game or Unity objects.
- Added direct lifecycle tests and save-switch integration cases, plus regression-sensitivity checks for stale selection and unnecessary refreshes.
- Added one local check runner and GitHub Actions configuration for source, behavior and mutation checks without game files or publication credentials.

## v1.7.43.3 — 2026-10-28

- Added **On ship** at the top of every item’s Overview, so you can check your stock when choosing mission loot. Counts update while the page is open.
- Counts all cargo tabs, the fridge and items waiting in the recycler. Clone inventories and items already being recycled are excluded; upgraded variants have separate counts. Empty stock shows **0**, unavailable data shows **?**.
- Added Japanese, Korean and Turkish, bringing the interface to all 11 official game languages. Revised the existing translations for clearer wording and current game terminology.
- Improved Japanese and Korean text wrapping, Turkish capitalization and long tab labels. Fixed font recovery when the game loads a language’s fonts late.
- Reduced repeated translation and reflection lookups and unnecessary UI updates. Improved cleanup when switching saves and languages.
- Hardened package preparation and expanded automated checks for localization, UI reuse and ship stock.

## v1.7.43.3-test5 — 2026-10-27

- Added an **On ship** count at the top of every item's Overview, including loot with no ship research requirements.
- Counts stack quantities across cargo tabs, the fridge and the idle recycling storage. Items being recycled and clone inventories are excluded. Upgraded item variants are counted separately.
- Reads the current save in both space and missions. The displayed count refreshes while Overview is open; unchanged counts do not redraw the page. Missing cargo data displays **?**, while an empty stock displays **0**.
- Translated the new label into all 11 supported languages.

Includes the language, maintenance and UI fixes from earlier builds in this test series. This remains a test release.

## v1.7.43.3-test4 — 2026-10-25

- Reduce excessive tab-label padding so long names such as Turkish MÜHİMMAT fit the normal window.
- Move reflection metadata and method lookup into an independent reader with private caches and read-only member snapshots. Live game values are still read on each request.
- Avoid rebuilding language prefixes for cached item, Magnum and native translation lookups; reuse the font signature while both languages remain unchanged.
- Replace selected UI/cache source-text checks with tests that count actual setter calls and exercise row reuse, language changes, dynamic rows and missing UI objects.
- Add six regression-sensitivity cases for metadata ownership, immutable snapshots, redundant UI writes and stale row reuse.

## v1.7.43.3-test3 — 2026-10-25

- Separate UI translations, game-name caches and private font ownership from the shared mod state, with explicit session cleanup.
- Use one registry for official languages, settings aliases, file names and number cultures.
- Refresh direct native translation lookups when the game language changes.
- Diagnose missing required data members and failed getters with bounded, deduplicated messages.
- Replace selected source-text gates with production behavior tests; parse retired declarations and keep heuristic reference counts advisory.
- Add a reproducible local-game glyph audit and regression-sensitivity tests. All 11 shipped languages pass the game-font check.

## v1.7.43.3-test2 — 2026-10-25

- Recover the selected UI and game-name fonts when their presets load after the inspector fallback.
- Validate package and temporary paths before replacement; reject source/game paths, junctions and unrelated directory contents.
- Exclude the default `_stage` output from Git.
- Count source identifiers once for the existing dead-code check instead of rescanning all source files for every method.

## v1.7.43.3-test1 — 2026-10-25

- Added complete Japanese, Korean and Turkish interfaces (695 strings each), covering all 11 official Quasimorph languages.
- Added automatic and manual selection for the new languages, local number and time formats, and Japanese/Korean font fallbacks in the mod settings menu.
- Korean notes now wrap at word boundaries. Japanese punctuation clusters and small kana stay with the preceding text.
- Reviewed the eight existing translations. Replaced awkward literal wording in recipes, body parts, trade, loot and upgrade descriptions.
- Matched skill names, damage types, Conveyor and Civil Resistance to the current game. Marika's skill now reads Thrift; Ion, Entropy and Cryolaser use their current names.
- Corrected unfinished-research labels and the browser hotkey hint. No changes to gameplay, upgrade requirements or probability calculations.
- Checked all translations against the game's font atlases; replaced unsupported characters and text separators. Turkish overview headings now preserve dotted and dotless I when capitalized.

## v1.7.43.2 — 2026-10-25

- Added recurring upgrade uses to Magnum and direct links from Overview: ranged and melee weapons, all armor slots, clone genomes, class modifications, pact rituals, implants and augmentations.
- Added links from upgrade materials to the equipment that uses them. Individual upgrade recipes override standard material lists, and upgrade uses remain visible after ship research is complete.
- Corrected grenade-launcher ammunition links using the game's reload restrictions, including Shaker. Initial payloads do not override reload compatibility.
- Fixed default weapon-mode damage types and positional ammo overrides; mode tooltips now show their own traits and status effects.
- Linked augmentation items to their installed weapons in both directions through body-slot records.
- Fixed the first browser hotkey before hovering an item: it opens the catalog in space and after a direct mission resume, including custom key bindings.
- Added all eight interface translations for the new upgrade information. Research totals remain separate from variable upgrade costs.

## v1.7.43.1 — 2026-10-06

- Added exact damage-type labels to existing weapon-mode hover tooltips.
- Melee modes resolve the damage type from the ammo payload actually paired with that mode, preserving positional `Firemodes ↔ OverrideAmmo` semantics.
- Ranged modes show the damage type of the same default/override ammunition used by the existing standard Damage/AP calculation.
- Unknown or unmappable mode/ammo combinations fail closed instead of guessing from mode names.
- Expanded the weapon-mode tooltip value column so longer localized damage-type names are not truncated.
- Added all eight interface translations and regression contracts for damage-type mapping, localization parity and tooltip geometry.

## v1.7.43.0 — 2026-10-06

- Added native **ALT / More details** support inside Item Intelligence item tooltips.
- Reuses Quasimorph's own `UI_TooltipMore` action and native additional-tooltip path instead of duplicating the details panel.
- Keeps the browser modal-safe: only the tooltip-more action is allowed while a QII-owned item tooltip is active; other vanilla actions remain blocked.
- Added a narrow compatibility gate for the additional-tooltip API so the feature fails closed without breaking normal Item Intelligence tooltips if the game changes.

## v1.7.42.9 — 2026-10-02

- Restored compatibility with Quasimorph 1.0.4.590s.969afc6 for exact Trade prices, next-unit prices and stock-sensitive batch totals after re-auditing the vanilla pricing contracts.
- Re-enabled audited cargo creation, Loot modifiers and container estimates, Scavengers/source-family data and ordinary enemy body/implant calculations for the new Assembly-CSharp fingerprint.
- Added live verification of the current `RandomStart_*` reward pools before enabling hardcoded source-family claims.
- Kept exact calculations fail-closed on unknown future game builds; the broad diagnostic build identity remains independent from feature-owned compatibility gates.

## v1.7.42.8 — 2026-09-15

- Added optional Verbose logging in MCM and config.ini, disabled by default.
- Normal mode keeps Player.log concise while retaining important warnings, errors and a small set of lifecycle/status messages.
- Detailed UI, index, navigation, performance and audit diagnostics are now written only when verbose logging is enabled.
- Added and persisted the new setting in all eight interface languages.
## v1.7.42.7 — 2026-09-14

- Enlarged item IDs and corrected their double tinting, including hover and pressed colors.
- Enlarged search hints and entered text, removed italic search hints and improved their contrast.
- Enlarged and brightened keyboard hints, using two lines in all eight interface languages.
- Adjusted label rectangles to fit the text while retaining the existing content-row capacity and zoom controls.
- Added optional Enhanced readability in MCM for brighter secondary labels and larger tabs and notes, localized in all eight interface languages.
- Fixed clipped station-production explanations and replaced an unsupported check-mark glyph in the Loot legend with localized text.
- Greatly reduced Trade scan overhead by resolving price methods once and reading the current space interface directly for travel checks. Current prices, stock and batch calculations remain unchanged.
- Improved GitHub release recovery for drafts that are not yet visible in the release list.

## v1.7.42.6 — 2026-09-11

- Restored compatibility with Quasimorph 1.0.4.582s.c4335c5 for exact Trade prices and batches, loot calculations, item sources, cargo creation and ordinary enemy body/implant calculations.
- Updated fire-mode scatter to include augmentation effects and the game's zero clamp, retaining the previous formula for older supported APIs.
- Added Spanish, Brazilian Portuguese and French, bringing the interface to eight languages with MCM selection and localized number formatting.
- Improved fitting of long catalog buttons, categories and filter captions.

## v1.7.42.5 — 2026-09-10

- Added German, Polish and Simplified Chinese with a separate MCM language selector. Game-provided names and search continue to use the game's language.
- Added a large browser view covering 94% of the screen, 100–200% zoom and separate saved preferences for normal and large views.
- Adapted columns, scrolling, catalog, notes, item links and hover-card placement to the available screen space.
- Corrected enemy implant sources for body slots, tissue compatibility, preset implants and socket competition. Sources affected by random body changes are marked Conditional; amputation recovery chances remain separate.
- Fixed missing Chinese MCM captions and language-selector text after restarting the game.
- Improved fitting of long header buttons and the All category caption.

## v1.7.42.4 — 2026-09-08

- Fixed missing amputation sources and combined repeated drop weights. Base amputation chances explain the guaranteed-augmentation upgrade exclusion; installed implant recovery remains separate.
- Fixed recipe rows merging unrelated items with the same display name, preserving related variants and independent chip unlocks.
- Restored supported Loot modifiers, container estimates, Scavengers rewards, story sources and Modder Mode cargo creation on Quasimorph 1.0.4.581s.2952480.
- Updated random starting equipment sources to the game's new tables.
- Improved unavailable-calculation explanations and clarified the limits of container estimates.
- Prevented probability roll-count overflow on extreme finite inputs.

## v1.7.42.2 — 2026-09-07

- Restored exact Trade prices, batch totals and stock-sensitive next-unit prices on Quasimorph 1.0.4.581s.2952480.
- Kept compatibility checks independent for other numerical features.

## v1.7.42.1 — 2026-08-24

- Restored Marauder I–IV, Organization and Field Medic loot calculations on Quasimorph 1.0.3.578s.024ad60.
- Restored save-aware container estimates and Scavengers / Purge Brigade mission chances.
- Restored supported story acquisition sources and random starting equipment pools.

## v1.7.42 — 2026-08-23

- Added a Cards / Table switch directly inside the Trade tab, with saved layout preferences and localized controls.
- Removed the old Previous Trade Layout setting from MCM.
- Kept current prices and station availability consistent when switching layouts.

## v1.7.41.3 — 2026-08-22

- Restored exact Trade prices and Modder Mode ship-cargo item creation on Quasimorph 1.0.3.578s.024ad60.
- Retained the station-production and Trade layout improvements from v1.7.41.2.

## v1.7.41.2 — 2026-08-22

- Moved station-production recipes from Trade to Recipes.
- Ordered canonical disassembly before station production.
- Made the Previous Trade Layout preference independent of numerical compatibility checks.

## v1.7.41.1 — 2026-08-22

- Added Quasimorph 1.0.3 stock-sensitive Trade prices, exact batch totals and first-to-last unit price movement.
- Added a two-line station-card layout and an MCM option for the previous compact table.
- Fixed Modder Mode ship-cargo item creation on Quasimorph 1.0.3.

## v1.7.39 — 2026-08-17

- Fixed technology-level resolution used by Search, Catalog and Modder data.
- Fixed stale or missing Magnum required and owned counts on first tab entry.
- Added exact Damage/AP information to supported firearm and melee modes.
- Corrected Trade consumer visibility and current availability checks.

