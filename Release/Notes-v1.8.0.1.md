# Item Intelligence 1.8.0.1

Quasimorph 1.1.624s.294610b, Steam build 27476752.

Fixed overlapping controller dropdowns in New Game → Customise → Operator and in Options. Opening a second list no longer reopens the first one. No save conversion or key remapping is required.

Исправлено наложение выпадающих списков при управлении геймпадом в настройках сложности и в общих настройках. При открытии второго списка первый остаётся закрытым. Менять сохранения и привязки кнопок не требуется.

## Verification

1. Confirm a Cloning option, move down to Equipment on death and confirm again. Only the second dropdown should be visible. Cancel should close it. Navigate back up and repeat.
2. Repeat in Options with Language and Animation Speed. Also check pointer selection.
3. Load a campaign, enter a search, close the browser while focused, return to the main menu and repeat the dropdown checks.

The Windows test used the game's actual menus with simulated controller input through Rewired and Unity. Both menus had two expanded lists on 1.8.0.0. The control and 1.8.0.1 had one. The new build also passed after returning from orbit at 1280×800. Physical Steam Deck hardware and Proton remain untested.

Enable one copy of Item Intelligence at a time. The manual package uses `ItemIntelligence_Local1801` and shares settings with the Workshop version. For Quasimorph 1.0.4 use 1.7.43.5.
