# Tuning

| What | Where | Now |
|---|---|---|
| Match-3 bonuses: size, speed, delays (rules) and how each looks | `Games/Match3/Content/Config/Bonuses.asset` | rocket pulls back 0.08 s, bomb charges 0.3 s, colour ball 0.4 s charge + 0.4 s lightning + 0.12 s hold |
| Match-3 combos | `Games/Match3/Content/Config/Combos.asset` | the two melt for 0.28 s |
| Match-3 shake, freeze, wave, flash, vibration and volume, by strength 0-6; hurry edge | `Games/Match3/Content/Config/Screen.asset`, `Strengths` | bomb 0.16 cells and 55 ms, combo 0.24 and 75 ms, two colour balls 0.3 and 90 ms |
| Match-3 swap, fall, landing, press | `Games/Match3/Content/Config/Movement.asset` | curves |
| Match-3 how pieces go, grains and shards | `Games/Match3/Content/Config/Destruction.asset`, `Particles.asset` | |
| Pieces and what they do | `Games/Match3/Content/Pieces.asset` | 16 types |
| Levels and goals | `Games/Match3/Content/Levels/` | a simulated normal player wins 85 to 91% with 60 s and 96 to 100% with 30 moves; measure again after a change of bonus times |
| Time and moves the player can pick | `Games/Match3/Content/Match3.asset` | 30–180 s, 10–60 moves |
| When the hint shows a possible move | same, `HintAfter` | 5 s without a swap, 0 = never |
| How the hint moves | `Games/Match3/Content/Config/Hints.asset` | leans 0.16 cells, twice in 0.7 s, then rests 0.9 s |
| Win rewards | same | first win 50 coins and a hammer, later wins 20 coins |
| Extra | same | +15 s or +5 moves |
| Flower shop: chains, generators, orders, prices, bubbles, start board | `Games/Merge/Content/Config.asset` | |
| Taps and rests of seed bag, watering can and ribbon box, by level | same, `Generators` | 60 / 70 / 85 / 105 taps, then 120 / 96 / 72 / 48 s of rest: the only bag at the start must last until the second one comes |
| Shop parts and what they bring | same, `Parts` | 240, 90, 180, 280, 380, 480, 580, 730 coins, 2960 together: the second part brings the watering can, so it is cheap |
| When the shop shows a possible merge | `Games/Merge/Content/Merge.asset`, `HintAfter` | 5 s |
| Customers and their talks | same | after 2 and 8 orders |
| Lost property office: times, points, stars, ranks, prices, light, rush hour, first visit | `Games/Hidden/Content/Config.asset` | from the design's model, checked by `BalanceTests` with a robot |
| How a find, a hint, the evening and a repair look and how long they last, hops with less motion | `Games/Hidden/Content/Look.asset` | judged on pictures every 33 ms (test `StripsOfTheLostPropertyOffice`, then `Tools/strip.py`), not yet on a phone with sound |
| What the passengers say, names of the lists, what a rank opens | `Games/Hidden/Content/Words.asset` | 5 passengers and Biscuit; the talk has room for 3 lines of 25 letters |
| Scenes, their pictures and the names of the repairs | `Games/Hidden/Content/Hidden.asset` | the office; two are closed |
| Height of the trays, size of the cards, time until a held card shows large | `Hidden.unity`, `FindList` on `Tray` | 460 and 664 units, 0.3 s |
| Special Delivery: shelf, Express, couriers, free take outs after losses, clears for the album, when boosters open, all rewards | `Games/Tiles/Content/Config.asset` | 7 places; 30 coins a first win, 60 a hard one, 5 a new star, 100 a page, 200 the album, 50 the letter |
| Its levels and letters | `Games/Tiles/Content/Level 1.asset` to `Level 30.asset`, `Letters.asset` | average robot at the design's targets; measure again after a change of kinds, Tangle or blockers |
| How the level moves, shakes and sounds | `Games/Tiles/Content/Config/` | not yet on a phone |
| What the windows around a level say, names of the album's pages | `Games/Tiles/Content/Words.asset` | {0} is a number |
| Houses, stops, the postman's walk | `Tiles.unity`, `RouteView` on `Route` | 1.6 s and 8 steps to the next house; he stands at 42% of the height |
| Result and album windows | `Games/Tiles/Windows/` | 5 stamps at most, 0.3 s each; a swipe of 120 units turns the page |
| Start items | `Systems/Economy/Content/Economy.asset` | 200 coins, 3 hammers, 3 shuffles, 2 extras |
| Lives: most, start, time for one, pack, price | `Systems/Economy/Content/Refills/Lives.asset` | 5, 5, 20 min, 1 for 50 coins |
| Energy of the flower shop, the same numbers | `Systems/Economy/Content/Refills/Energy.asset` | 100, 300, 2 min, 50 for 150 coins |
| Sniffs of the station dog, the same numbers | `Systems/Economy/Content/Refills/Sniffs.asset` | 2, 2, 45 s of play, not sold |
| From how many on a reward opens the window instead of flying | `BigFrom` of each item in `Systems/Economy/Content/` | 100 coins, 100 energy, 2 lives, 1 of everything else |
| How many pictures of a reward or of won coins fly, and how big, in every game | `Systems/Economy/Content/Economy.asset`, `MostFlying`, `FlyingSize` | 8, 90 units (before: 5 or 8 of 64 units in the office and the flower shop) |
| How they fly: time, pop, bend, size at the end, time between two, how far apart they start | `Hub/Root.prefab`, `Flights` | 0.55 s, 0.15 s, 0.25, 0.5, 0.06 s, 40 pixels. The counter follows them, it has no time of its own |
| What a locked booster says in the boosters window | `Systems/Economy/Content/Economy.asset`, `Locked` | {0} is the level |
| Names, icons, keys and amounts of cheats, log filters | `Systems/Cheats/Sheets/` | one sheet for each tab |
| Fonts of the themes: size against Poppins (Scale in the face info; line height and ascent go with it) | `UI/Fonts/<font>/<font>.asset` | Zilla Slab 1.15, Nunito 1.05, Chakra Petch 1.06: as wide as Poppins. Atlas 1024 x 512, 80 points (Nunito 78), padding 10 |
| Themes: pictures, colours, fonts, the tint of a button that is off, click, how windows come in (seconds, from where, size, tilt, curve) | `UI/Themes/`, one asset each, `Themes.asset` has their order | Candy 0.35 s from 160 above; Post office 0.38 s from 260 below, tilted 5 degrees; Garden 0.45 s from 70% size; Arcade 0.16 s from 90% |
| Prices | `Systems/Economy/Content/` | hammer 40, shuffle 30, extra 60, undo 20, take out 60 (also to go on in Special Delivery), magnet 80 |
| How long after a change the game is saved | `Hub/Root.prefab`, `SaveWriter` | 10 s; 1 s when coins or other items change or a lost thing is found (`ChangedUrgently`) |
| Quests and achievements | `Systems/Meta/Content/` | 3 of 11 quests a day, 16 achievements |

The economy numbers are first guesses: nobody has played with them yet.

The flower shop is tuned with two players who visit three times a day. The robot repairs the first part within a minute and all eight after about 2.2 days and 53 minutes of play. A lazy player, who does something every 2 to 4 seconds and misses half of the merges, repairs the second part after about 6 minutes and all eight after about 7.5 days. In the first 10 minutes he waits 0.1 minutes on average; 7% of such players wait more than one. `ContentTests` fails if the robot or the first 10 minutes drift too far.

A new export of a scene comes in with **Gamebox > Import the hidden object scenes** (`Gamebox.Hidden.Editor.SceneImport.All` from the command line). It replaces what `Tools/HiddenObject/out` holds; a scene with a problem is not imported.
