# Cheats

Only in the editor and in development builds.

- **Wide window** (width at least 1.2 × height, such as a 16:9 Game view): the cheats are on the right of the game and the log on the left, in every game and in the hub. They start open, F1 hides them. Every icon shows its name and hotkey when the mouse is over it, F2 lists all hotkeys. Hotkeys work while the cheats are open and no text is typed.
- **Phone**: three fingers open a list with the same cheats, the seed and the log. Switches that are on are lit. F1 opens it in a narrow window. Choosing the cell for a piece, and clicking goals, orders or cards, needs the wide window: the list puts a match-3 piece somewhere on the board.

## One key, one meaning

The table is `CommonCheat` in `Assets/Systems/Cheats`. A game says what a key does there, or leaves it out.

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
| Z | the last cheat again | yes | yes | yes | yes | yes |
| 1 to 8 | speed 1, 1/2, 1/3, 1/4, 1.25, 1.5, 2, 3 | yes | yes | yes | yes | yes |
| Space | stop, or go on at the speed before | yes | yes | yes | yes | yes |
| Left arrow | one frame (1/60 s) while stopped | yes | yes | yes | yes | yes |

Keys of one game only: V evening or day (office), U undo and F fill the shelf to 6 (Special Delivery).

Stopping freezes everything, effects and windows too. Cheats still work. A saved state can also be loaded from another level or scene; it is in `SaveFile.Folder`.

## The log

Each game has its own, the hub has one for the whole run. Coins, lives, quests, windows and changes of scene are in all of them, "(cheat)" behind what a cheat did. Filters for each kind and level, a click on a line frames its cells, and it follows the newest line unless scrolled up. The file button writes it to `Application.persistentDataPath`; the log shows the path. A game's log starts anew with a new level, visit or shop.

## Only in one game

| Game | Cheats |
|---|---|
| Match-3 | go to any level; time or moves; goals: − and + change one, a click on its picture finishes it. Pieces: click one, then the board to place it, as often as wanted; the last picked candy gives the bonuses their colour; right click copies the top piece, Esc puts it away. A loaded board replays the same for the same swaps; pieces that are dying are not saved |
| Flower shop | orders: a click on the number finishes one, the arrows bring another. Orders come at once; clear the items. Pieces as in match-3. Coins stay with a new shop, they belong to all games |
| Lost property office | a visit with pictures, words, descriptions or outlines, arrangement A, B or C, the scene: each begins a new visit and keeps the rest. +1 rank, all scenes, forget the oddities. A click on a card finds it, a right click asks for something else, but only beside the open cheats: hide them (F1) to tap a card as a player does. Outlines are green, yellow and orange for easy, middle and hard, pink for an oddity, light blue for a part that opens |
| Special Delivery | go to any level, today's letter, the level's next seed, a day back; the careless, average or careful robot. Hold a face or a blocker and click stamps to change them, right click copies a face, Esc or F1 puts it away. Take stamps out, Express +1, how many stamps lie on each, what lies beside a seal. Town: all levels, all stars, fill an album page (it pays after the next level), forget the album or the last rewarded letter |

## In every game and the hub

| Group | Cheats |
|---|---|
| Go to | the hub or any game, from anywhere. A match-3 level with goals that is left like this costs its life when match-3 opens again |
| Ready states | everything open, middle, new player. Asks first, replaces the progress and starts the app again |
| Economy | +1000 coins, no coins, +5 of each item, +1 life, no lives, clock +10 minutes, clock +1 day |
| Quests and story | complete the daily quests, complete the achievements, forget dialogs and tutorials, skip all tutorials |
| App | mute, delete the save and quit (asks first) |

Levels played with cheats still give coins, best scores and quest progress.

## Adding one

- One that several games have: `CheatList.Add(Owner, CommonCheat.Win, name, run, isOn)`. It has its key, icon and place already. A new meaning is a new line in `CommonCheat`.
- One of a single game: `Add(Owner, group, name, run, icon, key, isOn)`. `icon` is a file name in `Systems/Cheats/Icons` that `Sides` in `Root.prefab` lists. A key is only for what no other game has: two cheats on one key are an error in the log, and `CheatListTests` fails.
- One of several, such as a level: `AddChip(Owner, group, text, run, isOn)`.
- `Remove(Owner)` when the scene closes.
- A game puts more than icons and chips into `CheatList.Sides.Game`, as `Match3Game.Cheats.cs` does. `LogConsole` shows a game's `Log`, `StateFile` saves and loads a state.
- A ready state is a text file in `Assets/Hub/States`, one line "key json" for each part of the save, listed in `Root.prefab`.
