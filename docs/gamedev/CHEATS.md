# Cheats

Only in the editor and in development builds.

- **Wide window** (width at least 1.2 × height, such as a 16:9 Game view): the cheats are on the right of the game and the game's log on the left. They start open, F1 hides them. Every icon shows its name and hotkey when the mouse is over it, F2 lists all hotkeys. Hotkeys work while the cheats are open and no text is typed.
- **Phone**: three fingers open a plain list. F1 opens it in a narrow window.

## Time (every game)

| Key | Does |
|---|---|
| 1 to 8 | speed 1, 1/2, 1/3, 1/4, 1.25, 1.5, 2, 3 |
| Space | stop, or go on at the speed before |
| Left arrow | one frame (1/60 s) while stopped |

Stopping freezes everything, effects and windows too. Cheats still work.

## Match-3

| Part | Cheats |
|---|---|
| Seed | new board (G), restart with the seed in the field (R) |
| Goals | − and + change a goal by one, a click on its picture finishes it. A goal for all pieces on the board cannot go above their number |
| Pieces | click one, then click the board to place it, as often as wanted. The last picked candy gives the bonuses their colour. Right click on the board copies the top piece, Esc puts it away |
| Level | win (W), lose (E), +60 seconds and moves, time or moves, limit does not run out (T), possible move (H), autoplay (A) |
| Board | reshuffle, destroy everything (X), two bonuses side by side (B, another pair each time), save (S) and load (L) one board. A loaded board replays the same for the same swaps. Pieces that are dying are not saved |
| Log | filters, print the board (P), clear (C), save to a file. A click on a line frames its cells. Follows the newest line unless scrolled up |

The saved board is in `SaveFile.Folder`, the logs are in `Application.persistentDataPath`; the log shows the path.

## Flower shop

| Part | Cheats |
|---|---|
| Seed | new shop (G), restart with the seed in the field (R). Coins stay, they belong to all games |
| Orders | a click on the number finishes the order, the arrows bring another one |
| Pieces | as in match-3: click one, click the board to place it, right click copies, Esc puts it away |
| Shop | finish all orders (W), +100 energy (E), endless energy (T), end all rests and pauses (Y), orders come at once, repair the next part for free, possible merge (H), autoplay (A) |
| Flower board | clear the weeds (X), clear the items, save (S) and load (L) one shop |
| Log | as in match-3, with filters for merges, generators, orders and coins |

## Lost property office ("Where's My Umbrella?")

| Part | Cheats |
|---|---|
| Seed | new visit (G), restart with the seed in the field (R) |
| A visit with | pictures, words, descriptions or outlines; arrangement A, B or C; the scene. Each begins a new visit and keeps the rest |
| Wishes | a click on a card finds it, a right click asks for something else. Only while the sides are open: hide them (F1) to tap a card as a player does |
| Visit | finish (W), find the next wish (N), endless sniffs (T), show where a wish is (H), autoplay with the model's times (A), break off (E), evening or day (V), open all parts (X), outline what a finger can hit (O), save (S) and load (L) one visit |
| Office | +1 rank, all scenes, the next repair for free (on the station screen), forget the oddities, a new day for double coins and rush hour (Y) |
| Log | filters for finds, misses, hints and coins; a click on a line frames the thing. A find shows the real time beside the model's |

Outlines are green, yellow and orange for easy, middle and hard, pink for an oddity, light blue for a part that opens.

## Special Delivery

| Part | Cheats |
|---|---|
| Seed | the level's next seed (R), a new one (G), the seed in the field |
| Level | win (W), lose (E), next (N), any of the 30, today's letter, a day back (a day on is in Economy), autoplay (A) as the careless, average or careful robot |
| Boosters | undo (U), take out (T), shuffle (S), magnet (B), endless ones |
| Pile | hold a face or a blocker, then click stamps to change them; the same one again puts it down. Gold stamps clear now (Y), Express +1 (X), fill the shelf to 6 (F), next tap of the winning order (H), save (K) and load (L) one pile |
| Show | faces nobody can see (V), how many stamps lie on each, what lies beside a seal (O) |
| Town | open all levels, all stars, fill the next album page (it pays after the next level), forget the album, forget the last rewarded letter |
| Log | filters for taps, clears, blockers and boosters; print the pile (P); a click on a line frames the stamps |

## Shared

| Group | Cheats |
|---|---|
| Economy | +1000 coins, no coins, +5 of each item, +1 life, no lives, clock +10 minutes, clock +1 day |
| Quests and story | complete the daily quests, complete the achievements, forget dialogs and tutorials |
| App | mute (M), delete the save and quit |

Levels played with cheats still give coins, best scores and quest progress.

## Adding one

`CheatList.Add(group, name, run, icon, key, isOn)`. `icon` is a file name in `Systems/Cheats/Icons` that `Sides` in `Root.prefab` lists; without an icon the cheat is only in the phone's list. A game puts more than icons into `CheatList.Sides.Left` and `.Game`, as `Match3Game.Cheats.cs` does. `LogConsole` shows a game's `Log`.
