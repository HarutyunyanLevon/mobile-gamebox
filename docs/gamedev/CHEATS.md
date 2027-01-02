# Cheats

Only in the editor and in development builds.

- **Wide window** (width at least 1.2 × height, such as a 16:9 Game view): the cheats are on the right of the game and the log on the left, in every game and in the hub. They start open, F1 hides them. Every icon shows its name and hotkey when the mouse is over it, F2 lists all hotkeys. Hotkeys work while the cheats are open and no text is typed.
- **Phone**: three fingers open a list with the same cheats, the seed and the log. Switches that are on are lit. The list closes when what a cheat does is behind it, such as a win or a new seed, also with "Again"; it stays for switches and amounts, and comes back after a no to a question. F1 opens it in a narrow window. Choosing the cell for a piece, and clicking goals, orders or cards, needs the wide window: the list puts a match-3 piece somewhere on the board.
- **Tabs**, the same in both: the open game, Wallet, Lives and energy, Boosters, Rewards, Quests, Story, Windows, Time, Save, Settings, Themes. The last one stays selected. Hotkeys work whatever tab is open.
- **Amounts** are buttons, and the field "Other amount" takes any other number, also below zero, with Enter. One with a plus is added, one without is what it becomes.

## One key, one meaning

The table is the sheet `Assets/Systems/Cheats/Sheets/Common.asset`; `CommonCheat` has its ids. A game says what a key does there, or leaves it out.

| Key | Means | Match-3 | Flower shop | Lost property office | Special Delivery | Hub |
|---|---|---|---|---|---|---|
| G | a new one from a new seed | board | shop | visit | pile | |
| R | again, with the seed in the field | board | shop | visit | pile | |
| W | win or finish | level | all orders | visit | level | |
| E | lose or break off | level | | visit | level | |
| N | one step ahead | next level | next repair, free | next wish; a repair on the station screen | next level | |
| H | show a move, never play it | swap | merge | where a wish is | next tap of the winning order | |
| A | autoplay | yes | yes | yes, with the model's times | yes, as the chosen robot | |
| Q | more of what runs out | +60 seconds and moves | +100 energy | +5 sniffs | +1 of each booster | |
| T | nothing runs out | time and moves | energy | sniffs | boosters | |
| Y | skip waiting | | rests and pauses | a new day | a new day, with its letter | |
| X | clear what is in the way | everything | weeds | parts open | gold stamps | |
| D | shuffle | board | other orders | | pile | |
| B | bonus | two bonuses side by side, another pair each time | | | magnet | |
| O | show what is hidden | | | outlines of what a finger can hit | faces nobody can see | |
| S, L | save, load the state | board | shop | visit | pile | |
| P, C | print to the log, clear the log | yes | yes | yes | yes | yes |
| M | mute | yes | yes | yes | yes | yes |
| K | next theme | yes | yes | yes | yes | yes |
| Z | the last cheat again | yes | yes | yes | yes | yes |
| 1 to 8 | speed 1, 1/2, 1/3, 1/4, 1.25, 1.5, 2, 3 | yes | yes | yes | yes | yes |
| Space | stop, or go on at the speed before | yes | yes | yes | yes | yes |
| Left arrow | one frame (1/60 s) while stopped | yes | yes | yes | yes | yes |

Keys of one game only: V evening or day (office), U undo and F fill the shelf to 6 (Special Delivery).

Stopping freezes everything, effects and windows too. Cheats still work. A saved state can also be loaded from another level or scene; it is in `SaveFile.Folder`.

## The log

Each game has its own, the hub has one for the whole run. What the shared systems do is in all of them, with its reason, and "(cheat)" behind what a cheat did. The first row of filters is the same everywhere: Windows, Buttons, Wallet, Lives, Boosters, Quests, Story, Themes, App; the open game's own are in the second. All, none, and a search. On the phone the filters are behind the switch "Filters". Sounds, vibrations and taps on the board are recorded but hidden at first. A click on a line frames its cells, and it follows the newest line unless scrolled up. The file button writes it to `Application.persistentDataPath`; the log shows the path. A game's log starts anew with a new level, visit or shop. Besides, every run writes a file of its own in `SaveFile.Folder/logs`, and the last few are kept.

## Only in one game

| Game | Cheats |
|---|---|
| Match-3 | go to any level; time or moves; goals: − and + change one, a click on its picture finishes it. Pieces: click one, then the board to place it, as often as wanted; the last picked candy gives the bonuses their colour; right click copies the top piece, Esc puts it away. A loaded board replays the same for the same swaps; pieces that are dying are not saved |
| Flower shop | orders: a click on the number finishes one, the arrows bring another. Orders come at once; clear the items. Pieces as in match-3. Coins and energy stay with a new shop and with a loaded one, they belong to the shared systems |
| Lost property office | a loaded visit begins with a full dog; a visit with pictures, words, descriptions or outlines, arrangement A, B or C, the scene: each begins a new visit and keeps the rest. +1 rank, all scenes, forget the oddities. A click on a card finds it, a right click asks for something else, but only beside the open cheats: hide them (F1) to tap a card as a player does. Outlines are green, yellow and orange for easy, middle and hard, pink for an oddity, light blue for a part that opens |
| Special Delivery | go to any level, today's letter, the level's next seed, a day back; the careless, average or careful robot. Hold a face or a blocker and click stamps to change them, right click copies a face, Esc or F1 puts it away. Endless boosters cost nothing and lend nothing. Take stamps out, Express +1, how many stamps lie on each, what lies beside a seal. Town: all levels, all stars, fill an album page (it pays after the next level), forget the album or the last rewarded letter |

## In every game and the hub

| Tab | Cheats | Goes through |
|---|---|---|
| Wallet | coins, no coins | `Inventory` |
| Lives and energy | lives, energy, sniffs, no lives, fill all of them | `Refills` |
| Boosters | of one or of each, none | `Boosters` |
| Rewards | give anything as a reward: a small one flies, a big one opens the window | `Rewards` |
| Quests | finish all daily quests or all achievements, finish one, set its progress | `Quests` |
| Story | forget what was told, tell nothing, hide the tutorial, tell any dialog or lesson of the open game | `Story` |
| Windows | go to the hub or any game, open any window with sample data: it pays, costs and saves nothing but the theme. Windows of one game are in the tab of that game | `Scenes`, `Windows` |
| Time | move the clock by minutes or days, forward or back, back to the real time | `Clock` |
| Save | start from a ready save (everything open, middle, new player; asks first), write it now, delete it and quit (asks first) | `SaveFile` |
| Settings | mute, sound, vibration, reduce motion | `Settings` |
| Themes | choose one, the next one (K) | `Themes` |

A match-3 level with goals that is left by "go to" costs its life when match-3 opens again.

Levels played with cheats still give coins, best scores and quest progress.

## Adding one

What a cheat is called and looks like is in a sheet, what it does is in code. The contract is `SYSTEMS.md`.

- Each system and each game has a `CheatSheetAsset` in `Assets/Systems/Cheats/Sheets`, listed in `Root.prefab`: tab title, icon and order, then name, icon, group, key and amounts of each cheat (`Sets` = the amount is what it becomes, `Closes` = the phone's list closes; ticked in Common it counts in every game), then its log filters.
- In code: `CheatList.Bind(owner, id, run, isOn)`, `BindAmount(owner, id, run)` for a number, `BindChoices(owner, id, choices)` for one of several, such as a level. `Remove(owner)` when the scene closes.
- One that several games have is in the sheet Common with its key and icon. The game's own sheet only says what it is called there. A key of its own is only for what no other game has: two cheats on one key are an error in the log, and `KeysMeanTheSameEverywhere` fails.
- `ContractTests` fails if a system has no cheats or no log filter.
- A window that a cheat shows: `Windows.ShowSample<T>`, with a state of its own.
- A game puts more than buttons into `CheatList.Sides.Game`, as `Match3Game.Cheats.cs` does. `LogConsole` shows a game's `Log`, `StateFile` saves and loads a state.
- A ready save is a text file in `Assets/Hub/States`, one line "key json" for each part of the save, listed in `Root.prefab`.
