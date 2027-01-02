# Decisions

## 2026-12-26: restart (Levon)

| Decision | Why |
|---|---|
| Start over with match-3 first, ported from the MonoGame project | Its rules and levels are finished and tested |
| Plain folders with asmdefs instead of local packages | Less ceremony, same layer checks |
| VContainer | Kept from the first plan |
| Unity's async plus PrimeTween | No extra async library until one is needed |
| Addressables from the start | Later games add content without touching the app |
| Settings, pieces and levels are Unity assets | Edited in the Inspector |
| Keep the candy look as image files | The drawing code stays in the MonoGame project |
| Player picks time or moves | Kept from the original |
| All shared systems at once | Each game can use them from its first day |

## 2026-12-26: made while building (Claude, easy to change)

| Decision | Why |
|---|---|
| Gamma colour space | The candy images were drawn for it |
| One atlas page per game | Fewer draw calls. Candies were drawn garbled once while the atlas had two pages; not reproduced since |
| A line's stripes pulse instead of having a glint that sweeps across | The sweep needed its own texture per frame |
| Boosters: hammer, shuffle, extra time or moves. A continue after a loss uses one extra | One item for both |
| Leaving a level with goals costs a life | Otherwise leaving is a free retry |
| The Tilemap module stays in the package list | The board's `SpriteMask` needs it. Without it the build drops `SpriteMask` without a word, and the board does not load on a phone |
| Android target SDK 36, set by hand | On automatic, Unity runs `sdkmanager`, which fails for a Unity under `Program Files (x86)` |

## 2026-12-26: cheats (Levon)

| Decision | Why |
|---|---|
| Cheats on the right of the board, log on the left, icons instead of text | Everything is in view while playing |
| The side panels are for a wide window; a phone keeps the plain list | They do not fit on a phone |
| No editor for piece rules in the game | The Inspector does it |
| Cheated levels still give coins and progress | Rewards can be tested with cheats |
| After 5 s of doing nothing a possible move shows itself, in every build | Helps a player who is stuck |

Claude chose UI Toolkit for the panels only: scrolling, a text field and styles come with it. The game's own UI stays uGUI.

## 2026-12-27: flower shop merge-2 (Levon)

| Decision | Why |
|---|---|
| Flower shop theme | Stays apart from the later cooking game |
| Board, generators, orders, energy, and coins that repair the shop with short dialogs. No timed event yet | One full loop first |
| 100 energy, 1 back every 2 minutes, x2 mode, a big starting gift, no real payments | Like the big games of the genre |
| Pictures drawn by code and kept as image files | Same look as the candies |
| Weeds cover most of the start board, a merge beside them clears them | Goals on the board from the first minute |
| Shared code wherever both games need it | Improvements reach both |

## 2026-12-27: made while building the flower shop (Claude, easy to change)

| Decision | Why |
|---|---|
| Orders only ask for what the player's generators can make | No order is impossible |
| The beehive needs no energy, one flower a day pays double, a sale can be undone | There is always something to do, and no regret |
| Time comes from the shared clock, and a clock set back never makes a wait longer | Rests and energy also run while the app is closed |
| `Systems/UI` has the board painter, flashes, flights and the scene scope; `Core/Plain` has the log, cells and the refill timer | Both games use them |
| Match-3 got from this work: collected pieces fly to their goal, a shared log console, errors of background tasks are shown on the hub too | Checked as Levon asked |

## 2026-12-27: made after the team's review (Claude, easy to change)

| Decision | Why |
|---|---|
| Closing the app in a level costs the life | Otherwise closing it is better than leaving |
| Levels without goals open with 0 lives, and pay coins only for a new best score | Always something to play, but no endless coins |
| The clock stands still until the first swap of the tutorial | Reading should not cost time |
| Boosters are spent when they work, not when they are tapped | Nothing is lost for nothing |
| An order keeps the price it came with | The promise on the card holds |
| Quests of yesterday are paid at the day change | A finished quest is never lost |
| Saves wait 10 s, important ones 1 s | Fewer writes, nothing important lost |
| Pink is the safe or main button, purple the other | "Stay" is easier to hit than "Leave" |

## 2026-12-27: match-3 remake (Levon)

The whole design is in `games/match3.md`.

| Decision | Why |
|---|---|
| Bonuses without colour, fired by a tap, a swap or a hit; bomb 5x5; colour ball from five in a line | Like modern match-3 games |
| Two bonuses swapped with each other make a combo | Same |
| Paint only on its own level and Mix, without combos | Modern games don't have it |
| Small matches light, bonuses and combos dramatic | Big moments need quiet ones around them |
| Left over moves become bonuses, freeze and shake by strength, a setting for reduced motion, more shaders | Game feel |
| One asset for each separate thing, with curves | Levon tunes them in the Inspector |
| Goals of all levels are tuned again | Stronger bonuses make them easier |
| A home button inside a level | Straight to the hub, as in the flower shop |

## 2026-12-27: hidden object (Levon)

| Decision | Why |
|---|---|
| Pictures drawn by code like the sample, with more clutter and small animations | Same look as the other games, no credits |
| Lost property office at a station | A reason to search; needs its own name |
| No clock, no lives, free hints that come back; an optional 90 s rush mode | Modern games of the genre have no way to lose |
| One scene finished and playable first, then two more | The picture is the risk |
| Descriptions with look-alikes, evening light, station dog, repairs that change the scene | Our own part of the game |
| Move to Unity 6.7 LTS, in a step of its own | 6.6 is not a long-support version. After the match-3 remake is on main, so that nobody's work breaks |
## 2026-12-29: Special Delivery, tile match with a shelf (Levon)

| Decision | Why |
|---|---|
| Post office in the town of the flower shop and the station; blocks with a toothed edge and one bold picture | One town for all games |
| A full shelf costs a life, one continue for coins, every deal can be won without boosters | Fair; a test replays the winning order of every deal |
| Four own ideas: Express, gold stamps with couriers, stamp album, letter of the day | Not only a copy of the genre |
| 30 shaped levels on a postman's route, a hard one every fifth | Mostly relaxed |
| Wax seal, string, envelope and wet ink, introduced one by one | |
| Undo, take 3 out, shuffle, magnet | |

## 2026-12-29: the same cheats, log and way out everywhere (Levon)

| Decision | Why |
|---|---|
| One key means the same in every game, match-3's meaning wins | S saved in one game and shuffled in another |
| A log for each game and one for the hub; coins, lives, quests and windows are in all | One place to look, wherever it happens |
| The phone keeps its list, with lit switches, the seed and the log | The panel beside the game does not fit there |
| One pause window for levels and visits: go on, settings, leave, games, and what leaving costs. The flower shop has no levels: it goes to the hub | Back did something else in every game |
| Settings and a way to the hub in every game | |
| Jump to any game, ready states, skip all tutorials, ask before the save is deleted, Z repeats the last cheat | Testing without playing there first |
| Match-3's home button in a level keeps its own question | It goes to the hub only, there is nothing to choose |
| No host character: the welcome and match-3's introduction are out, three candies are the icon of Candy Match | Levon does not want one |

## 2026-12-31: one set of systems for all games (Levon)

The whole contract is in `SYSTEMS.md`.

| Decision | Why |
|---|---|
| Unify what exists, no shop and no live events yet | |
| Lives, flower shop energy and office sniffs are one system, each with its own amount and timer | |
| One booster system, no new boosters | |
| Small rewards fly to the counter, big ones open the window, everywhere | |
| Quests open inside games too, that game's first | |
| One progress system, shown on the hub's tiles | |
| The save starts fresh, ready states are made anew | No code that carries old saves over |
| A cheat tab for the open game and one for each system, the last one stays selected | |
| Amounts from the config and a field for any number | |
| New cheats: open any window, give any reward, set or finish one quest, play any dialog or tutorial, move the clock by any time | |
| No tuning screen in the game | The Inspector does it |
| Numbers, keys, icons, names of cheats, tabs and filters and the player's text are in assets, one for each system; only log sentences stay in code | |
| The same log filters everywhere, the game's own in a second row; all, none, search; noisy lines hidden at first | |
| Every run writes its own log file, the last few are kept | |
| A line about coins names their source | |
| A test fails when a system has no cheats or no log | |
| Special Delivery's stars and wins are in the shared Progress, behind `ILevelRecords`. Its career keeps only the losses since the last win | They choose the deal and bring help; `Progress.Losses` counts all of them |
| A locked booster is not bought either; going on from a full shelf may use a take out before level 6 | Buying one that cannot be used took the coins for nothing |

## 2027-01-02: one UI kit, four themes that switch at once

| Decision | Why |
|---|---|
| Objects hold a role (`ThemedImage`, `ThemedText`), a theme holds a style for every role | A new theme is one asset, nothing in the windows changes |
| Files always hold the first theme, Candy, and a test compares them | A prefab looks right without the system, and nothing of the old look is lost |
| The editor's preview puts Candy back before every save and shows the theme again after it | Looking at a theme never gets into a commit |
| `ThemedImage` of an icon holds its own picture and a white one, the theme says which | An icon has one role, but every icon its own picture |
| Text on pictures (Art, ArtSoft, ArtTitle) has the same colours in all themes, but the font of the theme | The pictures of the games do not change with the theme, and two fonts side by side look like a mistake |
| An unknown theme id in the save shows Candy, but stays in the file until the player chooses | An older version of the app does not lose the choice |
| The way a window comes in is an `AnimationCurve` of the theme; Candy's is PrimeTween's overshoot of 1.3 as a curve | The same motion as before, and any other can be drawn |
| Boards, pieces, scenes and a game's own background never change, and what looks as it does on purpose is in one list in `ThemedFilesTests` | A game keeps its picture, and nothing stays purple unnoticed |
| Two texts that are the same in Candy get two roles where another theme needs two, as Strong beside Outlined | White with an outline is right over a picture, but not on a light tile |
| The hub's background is a picture that keeps its shape and covers the screen; only a gradient is stretched | A tablet and a tall phone see the same drawing |
| The size and lines of a theme's font are set in its font asset so that capitals stand in the middle where Poppins has them, and lines are as far apart | No layout knows which font is shown |
| Zilla Slab uses its lining figures (glyphs 496 to 505) | Its usual ones are old-style: 60 reads as 6o |
| Nunito is the named instance ExtraBold (face index 7 << 16) of the variable file | The file's own weight is ExtraLight, and a thicker outline would blur the shapes |
| The tour of all screens in each theme is a play test, `TourIn`, and changes the theme on every one of them | The states that a switch could reset (chosen, armed, hurry, faded) are compared on every screen |
