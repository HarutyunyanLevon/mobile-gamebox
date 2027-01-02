# Shared systems

One set of systems for the hub and every game. A game never keeps its own copy of what a system holds, and never does by itself what a system does.

## Contract of a system

1. **One service**, made once in `RootScope`. Games ask it, they keep no copy of its state.
2. **One config asset**: numbers, prices, icons, all text the player reads. Text with a number is a format, such as `+{0} coins`.
3. **One `CheatSheetAsset`**: title, icon and order of its tab; its cheats (id, name, icon, key, amounts); its log filters (id, title, shown at first). Code says only what an id does. Each game has a sheet too.
4. **A log line for every change**, with the reason.
5. **Tests** for its rules, and that its sheet and its code have the same ids. A system without cheats or without a log filter fails a test.

What stays in code: ids, 0 and 1, sentences of the log, file names and addresses, all as named constants.

## The systems

| System | Holds | Rules |
|---|---|---|
| Wallet | coins and items | `Add`, `TrySpend`, `TryTakeBack` need a reason. The line: `Coins +20, now 220, from level 5` |
| Refills | lives, flower shop energy, office sniffs | One service, one `RefillAsset` each: id, item, most, start, seconds for one, price, pack, real time or play time. Real time runs while the app is closed, play time only when a game steps it. Rules see an interface in `Core/Plain` |
| Boosters | how many, locked or open, gift | One service for match-3 and Special Delivery. A booster is spent when it works, not when it is tapped |
| Rewards | nothing | Gives first, shows after. Small ones fly to the counter on the screen, which can be a row of an open window; big ones open the window. The asset says what is big. Every coin that flies goes through `Rewards.Fly`, also those of a game |
| Counters | what flies | A label shows what the player has without what still flies. Each picture that lands brings its share, the last one the rest. A label never goes back because something takes off, and a label that is switched on shows all at once. When a scene closes everything lands |
| Progress | best, stars, wins and losses of each level by game id; one line for the hub's tile | The flower shop tells its repaired parts, the office its rank |
| Quests | daily quests and achievements | A task may name its game; inside a game that game's tasks come first. The same button with its dot in every game |
| Story | what was told | Every dialog and every tutorial goes through it |
| Windows | open windows | Logs opened, closed, how long, what was chosen |
| Settings | sound, vibration, less motion | The same window everywhere |
| Themes | which look is chosen | One theme holds a style for every role: pictures, texts, click, how windows come in. `ThemedImage` and `ThemedText` hold only a role; code changes the role, never a sprite or a colour. A switch is one frame for all. Files hold the first theme. New UI is made of the prefabs in `Assets/UI/Kit`; **Gamebox > Theme** shows a theme without play, but go back to the first theme before you drag an object into the Project window or apply an override: a new prefab would hold the theme that is shown. A button that can be off has `ThemedDisabled`, the hub's background `ThemedBackdrop`. A text whose colour the code sets because it means something has a role with Own Color on, so that only its outline follows the theme. What has no role is listed in `ThemedFilesTests` with the reason |
| Save | the file | Has a version. Another version starts fresh and keeps the old file as `save.old.json` |
| Buttons | nothing | One way to bind a button: click sound, vibration, log line (its name and the window or screen it is on), then the action. A test finds every `onClick.AddListener` elsewhere |

## Cheats

- Tabs: the open game, Wallet, Lives and energy, Boosters, Rewards, Quests, Story, Windows, Time, Save, Settings, Themes. The same on the phone and beside a wide window. The last tab stays selected.
- The phone's list closes for a cheat with the tick `Closes`: its result is behind the list. A tick in the common sheet counts in every game, like its icon and group. A cheat that asks first closes it after the yes.
- Hotkeys work whatever tab is open. One key has one meaning in all games; the common ones are in one sheet that all games use.
- Amounts are buttons from the sheet and a field for any number. The reason in the log is `CheatList.Reason`.
- A window opened by a cheat shows sample data; it pays and costs nothing. Only a theme chosen in it stays, because there is one look for everything.
- A release build has no cheat list, no key and no code that starts one. The sheets, the ready saves and the unused parts of the rules (`*.Cheats.cs` in `Rules`) are still in it.

## Log

- Filters: Windows, Buttons, Wallet, Lives, Boosters, Quests, Story, Themes, App, the same everywhere. The open game's own are in a second row. All, none, search.
- Noisy lines (sounds, vibrations, taps on the board) are recorded, but hidden at first.
- Every run writes its own file in `SaveFile.Folder/logs`. The last few are kept; how many is in the asset. Written soon after an error and when the app pauses. A frame without new lines makes no garbage.

## What must stay true

- Coins, lives and boosters are given before a window shows them, and never twice.
- Closing the app in a level costs what leaving it costs.
- A closed scene leaves no cheat, no listener and no log source behind.
