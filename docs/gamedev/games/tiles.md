# Special Delivery (tile match with a tray)

Status: design of 2026-12-29. (L) = decided by Levon on 2026-12-29; everything else is Claude's and easy to change. The code name is `Tiles`, the module id `tiles`. The numbers come from robots; nobody has played it.

**The game in two sentences.** You sort the mail of the town: tap stamps off a pile and put them on a shelf of 7. Three of a kind are tied up, stamped and dropped in the mail bag; a full shelf loses, an empty pile wins.

**Decided (L):** the name; post office in the town of the flower shop and the station; stamps are thick cream blocks with a toothed edge and one bold picture; the level screen is a postman's route; mostly relaxed, a hard level every fifth; blockers wax seal, string, envelope, wet ink; Express, Special delivery, Stamp album, Letter of the day; 30 levels; boosters undo, take out, shuffle, magnet; a loss costs a life; one continue for coins; every level can be won without boosters.

## 1. Loops and what we take from the genre
- **1 to 2 s:** look, tap, the stamp flies to its kind. **25 s to 2 min:** one level, 18 to 93 stamps. **5 to 10 min:** 3 to 5 levels: a hard house, an album page or a new blocker. **Day:** the letter. **After level 30:** the letter, missing stars, the rest of the album.
- **Taken:** tray of 7, equal ones side by side, free tiles bright and covered ones dark, four boosters, blockers one by one.
- **Left out:** a clock, ads, win streaks that are lost, fully hidden tiles as the main difficulty, levels that need a booster.

## 2. Exact rules
### Pile, tap, shelf
- A stamp is 2 x 2 half tiles. It is **uncovered** if no stamp on a higher layer overlaps it, and **free** if it is uncovered and its blocker lets it go. Stamps beside the pile are always free.
- A tap counts on finger-down and at once, also while others fly. Order of one tap:
  1. The stamp (with a string: both, the tapped one first) goes to the shelf, beside its own kind, else to the end.
  2. After each stamp: three of a kind clear at once. Album, score, Express and the couriers of a gold clear follow.
  3. All wet ink changes.
  4. Pile and row beside it empty = **won**. Else 7 or more on the shelf = **lost**. So a stamp that fills the shelf lives if it clears.
  5. **Way out:** if nothing is free, the blockers of all uncovered stamps come off for good. There is never a pile that cannot be tapped.
- A tap on a stamp that is not free costs nothing: it shakes, and what holds it answers (the stamps on top hop, the neighbours of a seal hop, the other half of a string hops).

### Wax seal
- A sealed stamp cannot be taken. The seal breaks when a clear holds at least one stamp that lay **beside** it.
- **Beside** = seen from above, the two share a part of an edge, on any layer (one distance is exactly 2 half tiles, the other below 2). Decided by the starting layout, it never changes.
- Those stamps carry a small drop of red wax in a corner, in the pile and on the shelf: the player sees which clear will open it.
- A broken seal is not undone, because a clear is not undone. A sealed stamp can still be covered.
- *Example.* Seal on S, beside it A (tulip) and B (key). A goes to the shelf: nothing. Two more tulips from anywhere: the clear holds A, the seal breaks, even if B is still there.
- *No neighbour left:* if all neighbours were cleared, the first of those clears broke it. If they all wait on the shelf, any clear with one of them breaks it. If nothing is free before that, the way out breaks it. A seal without a neighbour in the layout is an error of the level.

### String
- Two stamps side by side on one layer, tied. Both must be uncovered; a tap on either takes both. It counts as one tap.
- The loss is looked at after **both** have landed, so the shelf may hold 8 for a moment.
- *One slot left, shelf `AA BB C D` (6), string A + E:* A clears three (4 left), E lands: 5, alive. String E + A: the same 5. String E + F: 8, lost. *Shelf `A BB C D E` (6), string A + A:* 7, 8, clears: 5, alive.
- *Two strings* never share a stamp. Each is a tap of its own.
- The string is cut as soon as one half leaves the pile alone (magnet). The other half is then a normal stamp.

### Envelope
- The face is hidden while the stamp is covered; what can be seen is an envelope. It opens by itself when nothing covers it, before it can be tapped.
- Only on stamps that are covered at the start and show at least a quarter. If an undo covers it again, it closes again.
- Magnet and couriers know the face. The envelope opens in flight, and that is no more of a secret than what they always tell.

### Wet ink
- A wet stamp cannot be taken. **Every tap that takes something turns all ink**, wet to dry and dry to wet, covered ones too. Each starts wet or dry as the level says.
- So it is taken on every second tap: "do something else first". Refused taps, windows, magnet, take out and shuffle do not turn it. A tap on a stamp beside the pile does.
- **Undo turns it back once.** Straight after taking an ink stamp, undo gives it back dry, as it was. After a clear in between it may come back wet; one more tap dries it.
- *Only wet ones are left:* the way out dries them for good.

### Why no dealt level is unwinnable
- The dealer plays the pile by these rules (blockers and way out) and gives the faces after it, so its order wins. A kind is not opened a second time while it is on the shelf: otherwise other stamps clear than the dealer thinks, and a seal stays shut.
- It then **plays the order back** with everything on, couriers too. If that does not win, it deals again from the next random numbers, at most 50 times.
- Checked with a copy of the rules in C#: 6000 deals over the 30 piles with random blockers and settings; 5996 won in their own order, 4 found none in 50 tries. Such a seed is refused by the level tool and by `ContentTests`, so no player gets it. All 57,000 shuffles that were not refused could be won. Random players with all boosters were never stuck.
- One blocker per stamp. At the start at least 6 stamps are free with all blockers counted, and at least 4 of them without a blocker.

### Special delivery (gold stamp)
- A gold level has exactly one triple of gold stamps. The dealer opens it after about a third of the triples, so it cannot be had at once.
- Clearing it sends **3 couriers**, one after the other. Each brings a covered stamp out **beside the pile**, never onto the shelf: a stamp that flies in by itself could lose the game.
- Which: the kind the shelf holds most of (equal: the one further left) that still lacks stamps, counting free ones as there. Of that kind the covered one on the highest layer. If the shelf lacks nothing: up to three of the kind of the highest covered stamp. Only stamps without a blocker or in an envelope. None left: fewer couriers.
- *Example.* Shelf `rose rose | key | bee`, a free bee in the pile. Courier 1: rose (needs 1). Courier 2: key (needs 2), courier 3: key. Bee: has 1, free 1, needs 1 more, but the couriers are used up.
- Gold is one kind more, so it is not a gift: with the same settings a level is up to 12 points **harder** with it (15: 83 to 71%). The Tangle below is already set with it.

### Express, score, stars
- A clear at most **2 taps** after the last clear raises Express by one, else it starts again at 1. It shows from x2 on. No clock.
- Score: 100 x Express for each clear, at most x5. Nothing else scores. A magnet's clear pays 100 and leaves Express as it is. An undo takes one tap off the window, not below 0.
- *Example.* Clears at taps 5, 7, 8, 12, 14: x1, x2, x3, x1, x2 = 900.
- 1 star for winning, 2 and 3 for the scores in section 5. Boosters and a continue do not cost stars.
- Stars are for coins (5 for each new one), the picture on the route, and a reason to play a level again. They open nothing.

### Loss, continue, lives
| Case | What happens |
|---|---|
| Level starts | needs 1 life, takes none |
| Lost | the window offers the continue. "Try again" or "Leave" takes 1 life. Closing the app there: the same window comes back |
| Continue | once per try. Uses 1 take out, or buys it for its **60 coins** if the player has none |
| X, "give up" | after the first tap: asks, takes 1 life. Before it: free |
| Home, or the app is closed | free, the pile waits as it is |
| Another level is started while one waits | asks, takes 1 life for the waiting one |
| 0 lives | a waiting level and the letter of the day can be played |

- **What the continue does:** the first 3 stamps go beside the pile (more if needed, so that at most 5 stay), and the rest of the pile gets new faces so that it can be won. Without new faces some continues would sell a lost game: the average robot won 64% of them, with new faces 93%.
- A new try uses the next seed. A level has three: the first at its target, the second and third are the kindest found. After the third it stays there.
- From the third loss in a level on, a try starts with 1 free take out, from the sixth on with 2. They are gone after the try.

### Boosters
| Booster | Does | Price | Opens after the win of |
|---|---|---|---|
| Undo | the last tap whose stamp is still on the shelf goes back (a string: both halves that are still there) | 20 | 2, gift of 3 |
| Take out | the first 3 stamps go beside the pile | 60 | 6, gift of 2 |
| Shuffle | the stamps that are left change faces and can be won from here | 30 (exists) | 11, gift of 2 |
| Magnet | completes the kind the shelf holds most of, from anywhere, also covered or blocked. Seal, string and ink of a pulled stamp come off. Empty shelf: the first free stamp's kind | 80 | 16, gift of 2 |

- **Old saves:** nothing goes into the start items of `Economy.asset`, because old saves never get those. Everybody gets the gifts above with the first win of that level. A button is a lock with a number before that, also if the player owns shuffles from match-3.
- They are spent when they work. Refused and not spent: undo without a stamp to give back, take out with an empty shelf, shuffle when the shelf has 6 different stamps or no winning deal is found in 50 tries.
- A magnet can never lose: it always ends with a clear. It may break a winning order the player had in mind.
- Earned: gifts, hard levels, album pages, the seventh letter. Bought: with a tap on an empty button, as in match-3.

## 3. Rewards and coins
| Source | Pays |
|---|---|
| First win of a level | 30 coins; a hard level 60 coins and a booster (5, 10: undo; 15: shuffle; 20, 25: take out; 30: magnet) |
| New star | 5 coins |
| Winning again | only new stars. Coins for easy levels again and again would be the best job in town |
| Letter of the day | 50 coins; every 7th one also a take out and a magnet |
| Album page | 100 coins and a magnet; the whole album 200 more and a gold frame |

- 30 levels: 1080 coins. Stars: 450 at most. Album: 700. The robot of section 5 taps for about 40 minutes; with windows about an hour, so roughly 25 to 30 coins a minute. The lost property office pays 19 to 35.
- The result window says how many coins were won, and they fly to that row. With a booster, or from 100 coins, the reward window opens after it. Both were given before.
- Boosters that a cheat uses directly on the pile do not count for quests.
- Sinks: 60 for a continue, 20 to 80 for boosters, 50 for a life, and the repairs of the other two games.
- Signals: `LevelWon` and `LevelLost` with id `tiles`, `BoosterUsed`; new at the end of `SignalKind`: `BundleTied`, `PageFilled`. **No** `ScoreGained`: the score quests are about candies. Set `match3` as `SignalId` of `win-14`. New quest: "Tie 40 bundles", 40 coins. New achievements: first page 50, whole album 200, 30 levels of the route 200.

## 4. Album and letter of the day
### Album
- 5 pages of 6 stamps (section 10). Each clear adds 1 to its stamp, in won and lost levels and in the letter. Magnet clears count.
- Clears for each stamp: page 1: **3**, page 2: **6**, pages 3 to 5: **8**, the gold stamp **5**. Full pages pay at the end of the level.
- Pages 1 and 2 are in the game from level 1, page 3 from 6, page 4 from 11, page 5 from 16. A level takes its pictures by its seed from the open pages; levels 6, 11 and 16 take all of the new page first (as many as fit).
- Expected (400 simulated players, one win per level): pages full after level 5, 10, 20, 26, 29; one in ten needs until 8, 15, 25 and 2 to 4 more levels or letters after 30.
- Levels hold 6 to 14 kinds: fewer kinds and more Tangle are kinder to a careless player than the opposite.

### Letter of the day
- Opens after level 10. One level a day, the same for everybody, from a list of **56** tested ones in an asset: entry = `Clock.Today % 56`. Not a seed made from the date: with equal settings, seeds go from 0 to 97% wins, so an untested one is a lottery.
- Piles of levels 6 to 25 with new seeds, all 29 pictures, gold and up to 3 seals. No string, envelope or ink: a player at level 10 has not met them.
- Average robot by weekday: Mon 95, Tue 92, Wed 88, Thu 85, Fri 80, Sat 70, Sun 90%. 56 is 8 weeks, so an entry always falls on its own weekday.
- Takes no life. The same deal can be tried until it is won. Continue, boosters and stars as usual; its stars pay nothing.
- **One reward:** the last rewarded day is saved. It pays only if the day of the letter is later. Same day: "Delivered. The next one comes tomorrow". Clock set back: that day's letter can be played, but pays nothing. Clock set ahead: pays, and then nothing until that day; accepted.
- A letter begun yesterday can be finished today and pays if its day is later than the last rewarded one. Then today's opens.
- It has its own save slot and does not touch the waiting level of the route.

## 5. The 30 levels
### Piles
Read a pile like this: the mask is layer 0, row by row, `X` = a stamp. The letters say which places each layer uses, layer 0 first.
- Shift of the layers in half tiles (right, down): 0: (0,0), 1: (1,1), 2: (0,1), 3: (1,0), 4: (0,0), 5: (1,1).
- A place (column c, row r) of a layer exists if every mask square under it is an `X`, and from layer 1 on if it overlaps a stamp of the layer below. It is at X = 2c + shift, Y = 2r + shift.
- `F` all, `C` / `D` even / odd columns, `R` / `S` even / odd rows, `K` / `L` c + r even / odd, `Q` c and r even. Counted from 0.

At most 7 x 7 stamps, so that a stamp is at least 48 dp wide on a 360 dp phone. Hidden = not even a quarter shows.

| Level | Pile | Mask | Layers | Tiles / layers | Free / hidden |
|---|---|---|---|---|---|
| 1 | Two stamps | `XXX.XXX/XXX.XXX` | FCCR | 18 / 4 | 6 / 0 |
| 2 | Postcard | `XXXXX/XXXXX/XXXXX` | FRDRD | 27 / 5 | 7 / 3 |
| 3 | Letter | `XXXXXX/XXXXXX/XXXXXX` | FDRD | 30 / 4 | 10 / 2 |
| 4 | Stairs | `XX...../XXXX.../XXXXXX./XXXXXXX` | FLLKQQ | 36 / 6 | 10 / 3 |
| **5** | Parcel | `XXXXX/XXXXX/XXXXX/XXXXX/XXXXX` | FRCRD | 51 / 5 | 9 / 6 |
| 6 | Post box | `.XXX./XXXXX/XXXXX/XXXXX/.XXX.` | FQCLQS | 36 / 6 | 12 / 3 |
| 7 | Bridge | `XXXXXXX/XXXXXXX/XX...XX/XX...XX` | FSDSDR | 36 / 6 | 10 / 2 |
| 8 | Ring | `.XXXXX./XXXXXXX/XX...XX/XX...XX/XXXXXXX/.XXXXX.` | FSDRDR | 54 / 6 | 14 / 4 |
| 9 | Cross | `..XXX../..XXX../XXXXXXX/XXXXXXX/XXXXXXX/..XXX../..XXX..` | FRD | 48 / 3 | 12 / 0 |
| **10** | House | `...X.../..XXX../.XXXXX./XXXXXXX/.XXXXX./.XXXXX./.XXXXX.` | FRDRC | 57 / 5 | 15 / 6 |
| 11 | Twin towers | `XXX.XXX/XXX.XXX/XXX.XXX/XXX.XXX/XXX.XXX` | FRD | 42 / 3 | 10 / 0 |
| 12 | Diamond | `...X.../..XXX../.XXXXX./XXXXXXX/.XXXXX./..XXX../...X...` | FDQRCQ | 45 / 6 | 10 / 4 |
| 13 | Heart | `.XX.XX./XXXXXXX/XXXXXXX/.XXXXX./..XXX../...X...` | FSCKQ | 54 / 5 | 15 / 4 |
| 14 | Boat | `...X.../...XX../...XXX./...X.../XXXXXXX/.XXXXX./.XXXXX.` | FFKSCL | 51 / 6 | 10 / 8 |
| **15** | Clock | `..XXX../.XXXXX./XXXXXXX/XXXXXXX/XXXXXXX/.XXXXX./..XXX..` | FKQKQ | 72 / 5 | 17 / 6 |
| 16 | Tree | `..XXX../.XXXXX./XXXXXXX/.XXXXX./...X.../...X.../..XXX..` | FFDRD | 54 / 5 | 9 / 7 |
| 17 | Butterfly | `XX...XX/XXX.XXX/XXXXXXX/..XXX../XXXXXXX/XXX.XXX/XX...XX` | FRDRD | 63 / 5 | 16 / 5 |
| 18 | Cup | `XXXXX../XXXXXXX/XXXXX.X/XXXXXXX/XXXXX../.XXX...` | FQCQDL | 60 / 6 | 16 / 5 |
| 19 | Flower | `..XXX../XXXXXXX/XXX.XXX/XXXXXXX/..XXX../...X.../..XXX..` | FFKRD | 63 / 5 | 8 / 4 |
| **20** | Mail van | `XXXXX../XXXXXX./XXXXXXX/XXXXXXX/XXXXXXX/.XX.XX.` | FRCLQ | 78 / 5 | 16 / 7 |
| 21 | Four parcels | `XXX.XXX/XXX.XXX/XXX.XXX/......./XXX.XXX/XXX.XXX/XXX.XXX` | FRDRD | 60 / 5 | 16 / 4 |
| 22 | Umbrella | `...X.../.XXXXX./XXXXXXX/XXXXXXX/...X.../...X.../.XXX...` | FFCLQQ | 54 / 6 | 12 / 7 |
| 23 | Fish | `..XXX.X/.XXXXXX/XXXXXXX/XXXXXXX/.XXXXXX/..XXX.X` | FKQKQ | 63 / 5 | 14 / 5 |
| 24 | Crown | `X..X..X/XX.X.XX/XXXXXXX/XXXXXXX/XXXXXXX` | FFLS | 60 / 4 | 12 / 5 |
| **25** | Post horn | `.XXXX.X/XXXXXXX/XX..XXX/XX..XXX/XXXXXXX/.XXXX.X` | FFKKQ | 78 / 5 | 14 / 10 |
| 26 | Key | `.XXX.../XXXXX../XX.XX../XXXXX../.XXXXXX/...XXXX/....X.X` | FFKK | 60 / 4 | 12 / 4 |
| 27 | Star | `...X.../..XXX../XXXXXXX/.XXXXX./.XXXXX./XXX.XXX/XX...XX` | FSDRDR | 63 / 6 | 12 / 9 |
| 28 | Windmill | `XX..XXX/XXX.XXX/.XXXXX./..XXX../.XXXXX./XXX.XXX/XXX..XX` | FKDSDL | 72 / 6 | 8 / 5 |
| 29 | Town gate | `XX.X.XX/XXXXXXX/XXXXXXX/XXX.XXX/XX...XX/XX...XX/XX...XX` | FFLR | 81 / 4 | 13 / 7 |
| **30** | Main post office | `...X.../..XXX../XXXXXXX/XXXXXXX/XXXXXXX/XXX.XXX/XXX.XXX` | FFDSDQ | 93 / 6 | 7 / 16 |

### Settings
| Level | In it (string = pairs) | Kinds | Tangle | Target % | First seed: average / careless % | Kindest seed | 2 / 3 stars |
|---|---|---|---|---|---|---|---|
| 1 | - | 6 | 0.45 | 99 | 100 / 99 | 100 / 100 | 800 / 900 |
| 2 | - | 7 | 0.21 | 98 | 100 / 100 | 100 / 98 | 1300 / 1400 |
| 3 | - | 10 | 0.57 | 97 | 100 / 87 | 100 / 93 | 1500 / 1600 |
| 4 | - | 9 | 0.40 | 96 | 99 / 58 | 100 / 92 | 1700 / 1800 |
| **5** | - | 11 | 0.38 | 90 | 95 / 29 | 99 / 58 | 2300 / 2400 |
| 6 | 2 seal | 6 | 0.01 | 96 | 99 / 85 | 100 / 98 | 1600 / 1700 |
| 7 | 2 seal | 12 | 0.99 | 95 | 99 / 72 | 100 / 80 | 1700 / 1800 |
| 8 | 4 seal | 11 | 0.34 | 93 | 95 / 35 | 100 / 65 | 2400 / 2600 |
| 9 | gold | 14 | 0.79 | 92 | 97 / 9 | 99 / 54 | 2100 / 2300 |
| **10** | gold 3 seal | 14 | 0.70 | 80 | 83 / 2 | 99 / 37 | 2600 / 2800 |
| 11 | 2 string | 10 | 0.90 | 95 | 98 / 54 | 99 / 68 | 2000 / 2200 |
| 12 | gold | 10 | 0.63 | 93 | 93 / 53 | 99 / 75 | 2000 / 2300 |
| 13 | gold 3 string | 10 | 0.41 | 91 | 88 / 27 | 97 / 67 | 2500 / 2700 |
| 14 | 3 seal 2 string | 9 | 0.52 | 88 | 87 / 26 | 99 / 61 | 2400 / 2600 |
| **15** | gold 3 seal 3 string | 13 | 0.96 | 74 | 75 / 4 | 98 / 19 | 3500 / 3700 |
| 16 | 4 env | 8 | 0.41 | 94 | 98 / 39 | 99 / 63 | 2400 / 2600 |
| 17 | gold 4 env | 10 | 0.30 | 92 | 92 / 35 | 99 / 64 | 2800 / 3000 |
| 18 | 4 seal 4 env | 9 | 0.26 | 90 | 89 / 42 | 100 / 74 | 2500 / 2700 |
| 19 | gold 3 string | 10 | 0.52 | 87 | 83 / 9 | 99 / 42 | 3200 / 3500 |
| **20** | gold 4 seal 2 string 5 env | 13 | 0.37 | 68 | 65 / 2 | 97 / 13 | 3600 / 4000 |
| 21 | 3 ink | 10 | 0.32 | 93 | 94 / 45 | 99 / 66 | 2600 / 2800 |
| 22 | gold 4 ink | 10 | 0.48 | 90 | 90 / 15 | 99 / 55 | 2500 / 2800 |
| 23 | 3 string 4 env | 9 | 0.80 | 87 | 82 / 35 | 99 / 58 | 3000 / 3200 |
| 24 | gold 4 seal 4 ink | 8 | 0.99 | 85 | 82 / 11 | 99 / 43 | 2600 / 2800 |
| **25** | gold 4 seal 3 string 4 ink | 14 | 0.76 | 62 | 68 / 1 | 94 / 9 | 4000 / 4300 |
| 26 | gold | 10 | 0.51 | 92 | 95 / 15 | 97 / 38 | 2800 / 3000 |
| 27 | 5 seal 6 env | 9 | 0.07 | 88 | 90 / 47 | 97 / 69 | 2700 / 2900 |
| 28 | gold 3 string 5 ink | 9 | 0.62 | 85 | 88 / 19 | 95 / 28 | 3500 / 3700 |
| 29 | 4 seal 3 string 4 env | 10 | 0.99 | 82 | 78 / 15 | 96 / 27 | 3700 / 3900 |
| **30** | gold 4 seal 3 string 5 env 4 ink | 9 | 0.68 | 55 | 52 / 10 | 90 / 7 | 4600 / 4900 |

- Kinds without the gold one. Target = average robot over all seeds. The robots are those of the project, taught the blockers; careful wins 100% of every first seed.
- **These are starting values.** They were found with a copy of the rules and another random generator, so seeds are not listed. The level tool must do the same with the real rules: least number of kinds that reaches the target, then Tangle, then 3 seeds of 40 (careful wins, the way out in under a fifth of games, of those near the target the one kindest to the careless robot), then star scores (half / a fifth of the average robot's wins).
- Blockers are placed by the tool: only on stamps that show at least a quarter, seals not beside each other, ink half wet and half dry. Of 16 random placements it takes the one where the way out is needed least. The places are saved in the asset, a person may move them. The first level with strings has a pair that is free at the start, for its lesson.
- **What is weak:** relaxed levels should give the careless robot at least 25% on the first seed. Levels 9, 19, 22, 24, 26, 28 and 29 do not yet. Try fewer kinds there before other seeds.
- Over all 30 levels the average robot needs 34 tries, the careless one 101, 42 of them in levels 15, 20, 25 and 30. Without boosters, continues and free take outs.

### What is new, by level
1 tap, three of a kind; 2 covered stamps; 3 undo; 4 Express explained, album; 5 first hard house; 6 wax seal, page 3; 7 take out; 9 gold stamp; 10 hard, then the letter; 11 string, page 4; 12 shuffle; 15 hard; 16 envelope, page 5; 17 magnet; 20 hard; 21 wet ink; 25 hard; 26 relief without blockers; 30 everything, the main post office. 8, 13, 14, 18, 19, 22 to 24, 27 to 29 mix what is known.

A new blocker comes alone. From 22 on nothing is new but the mixtures: that is the thinnest part.

## 6. First minute
The hub tile opens level 1 at once, without the route. Its first seed must have three equal stamps free at the start; the hand waits for the player at each step.

| Second | What the player sees |
|---|---|
| 0 | Two sheets of stamps. Mr. Finch, one line: "Three of a kind make a bundle!" The hand points at a tulip |
| 2 to 5 | Three tulips, hand on each. String, rubber stamp, mail bag: the first big moment |
| 6 | The hand goes. The player goes on alone; 18 stamps, 6 kinds, hard to lose |
| 25 | Won: 3 stars fly to the first house, 30 coins, button "Next" |
| 30 | Level 2: a tap on a covered stamp, or 5 s without one: "Take the ones on top first" |
| 60 | Level 2 is won, undo opens as a gift |

- Later lessons: one line and the hand, once each, at the first stamp of the new sort, when all is at rest. Seal: "Bundle a stamp with a red drop to break the seal". String: "These two go together". Envelope: "It opens when nothing lies on it". Ink: "Wet now, dry after your next tap". Gold: "Bundle three gold ones: pigeons bring stamps you need". Express: "Bundle again within 2 taps: Express!" at the first x2, when the big word is gone. Shelf: "Careful! 7 stamps fill the shelf and end the level" the first time it holds 5, the hand at the last free place. No line while stamps are set aside in that row.
- 5 s without a tap: a free stamp whose kind is on the shelf hops, else three free ones of a kind. Never when the shelf has 5 or more: there the player should think.

## 7. Screens (portrait, 360 x 800 dp)
```
 ROUTE                      LEVEL                      TRAY IS FULL
+----------------------+  +----------------------+  +----------------------+
| <  Special D.  (o)350|  | [home]  Level 12  [X]|  |  The shelf is full   |
| lives 5              |  |  * * *   1300  x3    |  |  12 stamps to go     |
|   (15) big house     |  |                      |  |                      |
|     \                |  |    [ ][ ][ ][ ]      |  |  3 stamps aside and  |
|     (14)  cat        |  |   [ ][ ][ ][ ][ ]    |  |  the pile is sorted  |
|    /                 |  |    [ ][ ][ ][ ]      |  |  so it can be won    |
| (13) ***             |  |   [ ][ ][ ][ ][ ]    |  |                      |
|    \                 |  |    [ ][ ][ ][ ]      |  | [  GO ON   (o) 60   ]|
|     (12) postman     |  |                      |  | [     TRY AGAIN     ]|
|    /                 |  |  beside: [ ][ ][ ]   |  |   leave              |
| (11) **              |  | +--shelf-----------+ |  +----------------------+
|                      |  | |[ ][ ][ ][ ][ ][ ][ ]| RESULT: stars, score,
| [album 4/6][letter !]|  | +------------------+ |  coins, album stamps that
| [    LEVEL 12       ]|  | [undo][out][mix][mag]|  went up, NEXT, route
+----------------------+  +----------------------+
```
- **Level, from the top:** bar 56 dp with the level and the stamps that are left (not in the mail bag yet, so also those on the shelf; the window of a full shelf shows the same number); stars (the first one lights at the win), score and Express 40; pile 356 (at most 340 wide); row beside the pile 50; shelf 56 with 7 places of 48; boosters 64 with 12 dp between them (one that is locked or can do nothing shakes and says why in the row over the shelf); safe area. The pile is in the middle of the screen, the shelf at 3/4 of the height, the boosters where the thumb rests. X and home are far from it.
- A finger up to 0.35 half tiles beside a free stamp takes it. Two thumbs at once both count. On a small phone the pile shrinks, shelf and boosters do not.
- **Route:** scrolls up, opens at the postman. 30 houses in 6 streets of 5; the fifth is large, with its own door. A tap on a won house plays it again. Later houses are grey. The main button starts the next level: hub, route, play are 3 taps.
- **Album:** one page on the screen, swipe. A stamp not yet full is grey and shows "5 / 8"; it gets its color bit by bit.
- States: waiting level: the button says "Go on: level 12"; no lives: the known window, with the letter as a way on; letter locked: "after level 10"; route done: the button is the letter, then "Collect stars".
- Nothing by colour alone: covered = darker and lower, wet = drops and a shine, lifted wax drop = its own shape, shelf warning = the frame shakes.

## 8. Feel, by strength 0 to 6
The strengths are those of `Screen.asset` in match-3 (shake, freeze, wave, buzz, volume). Input is never blocked. With "Reduce motion": no shake, wave or freeze.

| Moment | Strength | What happens |
|---|---|---|
| Finger down | 0 | same frame: the stamp lifts and grows 6%, paper click |
| Not free | 0 | shakes its head 0.3 s, what holds it hops, dull tock, no buzz |
| Flight | 0 | 0.3 s in a low arc, tilts into the turn, the shelf makes room while it flies |
| Landing | 1 | squashes 12%, neighbours nudge 2 dp, wooden tock, tick; a second of a kind sounds a third higher |
| Freed stamp | 0 | brightens in 0.18 s with a small hop, 40 ms after the one on it left; several one after the other |
| Clear | 2 | three slide together, string whips around, rubber stamp comes down, bundle drops in the bag. 0.45 s, and the slots are free at once |
| Express x2 / x3 / x4 | 2 / 3 / 4 | label at the shelf, each a note higher; x3: light runs along the shelf, small shake; x4: wave, confetti of paper |
| Express x5 and more | 5 | freeze 75 ms, big wave, the bag jumps |
| Seal breaks / string cut / envelope opens / ink turns | 2 / 1 / 1 / 0 | wax splinters; the string springs away; the flap folds back; shine fades or drops swell |
| Gold clear | 4 | freeze 55 ms, gold flash, then 3 pigeons, 0.15 s apart, each lifts a stamp out: 2 each |
| Shelf at 5 | 0 | the last two places glow warm |
| Shelf at 6 | 1 | the last place pulses, soft heartbeat, pile a little darker. Gone at once with a clear |
| Last three stamps | 3 | notes rise, the third flies slower (0.45 s) |
| Pile empty | 5 | the bag closes, big round postmark over the screen, then stars, one note each |
| Loss | 3 | the seventh lands, 0.4 s of silence, the shelf tips and all slide into one corner, low wooden thud. No red, no laughing. Window after 0.9 s |

If several happen at once, the strongest one plays its freeze and shake; the others keep their pictures and sounds.

## 9. Sounds
- pick 3 (paper click), land 3 (wood), land beside its kind 2 (higher); tie (string zip), postmark (thump), bag (soft drop): one sound of three layers
- Express 2 to 6: 5 rising notes on the thump
- refuse; covered stamp freed (tiny flick); wax crack; string snap; envelope flap; ink dries (short hiss), ink wets (drop)
- gold clear (post horn, two notes), pigeon wings 2, courier drops a stamp
- shelf at 6: heartbeat, loops, very soft
- undo (paper backwards), take out (three slides), shuffle (riffle), magnet (hum and clack); last stamp; win (post horn fanfare, 1.5 s); star 3 notes; loss (thud and slide)
- album stamp glued in, page full; house on the route opens; postman's steps; loop: quiet sorting room, far bell, off with the sound switch. No music

## 10. Pictures
**Stamps:** 29 and the gold one. 256 px, block, picture and shadow in one image. Cream block, toothed edge, 6% thick side below. The picture fills 80% of the face, 2 to 3 flat colours and a dark outline.

| Page | Stamps (outline) |
|---|---|
| 1 Flower shop | tulip (cup on a stem), cactus (three arms), watering can (spout and handle), bee (oval with wings), teapot (spout and round belly), bow (two loops) |
| 2 Station | umbrella (open dome), suitcase (box with a handle), locomotive (chimney and wheels), pocket watch (ring with a chain), top hat (brim), mitten (thumb) |
| 3 Sweets | candy (twisted ends), cherries (two balls, one stalk), pretzel (knot with holes), butterfly (four wings), pear (narrow top, leaf), rocket (fins, point) |
| 4 Post office | post horn (coil and bell), post box (pillar with a slot), robin (standing, side view), bicycle (two rings), key (teeth), rubber stamp (knob on a foot) |
| 5 Town | lighthouse (tower with two beams), cat (face with ears), sailing boat (triangle on a bowl), moon (night disc with a crescent), acorn (cap and nut), gold stamp (crown on a gold block, always sparkles) |

- **Told apart by outline:** a test sheet shows all 30 as black shapes at 48 dp, and the left, right, upper and lower half of each. A person must name every one. Colours of one page must differ too. Twelve are drawn already and Levon has seen them (`Tools/Tiles`): locomotive, tulip, cat, umbrella, candy, teapot, key, bicycle, lighthouse, robin, pear, moon.
- Never in one level: bee and butterfly, watch and moon, watch and post horn, cherries and acorn, teapot and watering can. The level tool swaps the one from the older page.
- **Blockers over a stamp:** red wax seal with a horn on it (covers the middle, the picture shows around it), small wax drop, string with a bow across two stamps, envelope front and open flap, wet shine with two drops.
- **Rest:** shelf (7 places, back wall), mail bag (open, closed), rubber stamp, postmark, string, pigeon with 3 wing poses, postman with 2 steps, magnet, 4 booster icons, icon of the hub tile, 3 street pieces of the route used twice, 5 kinds of houses and 1 main post office, album page, letter. Flower shop, station and Mr. Finch are taken from the other games.

## 11. Cheats and log
| Part | Cheats |
|---|---|
| Seed | next seed of the level (R), a new one (G), the seed in the field |
| Level | win (W), lose (E), next (N), jump to a level, today's letter, day + 1, day - 1, autoplay (A), robot careless / average / careful |
| Boosters | undo (U), take out (T), shuffle (S), magnet (B), all endless |
| Pile | click a face and then a stamp to change it, put on or take off a blocker, gold clear now (C), Express + 1 (X), fill the shelf to 6 (F), next tap of the winning order (H) |
| Show | hidden faces (V), number of stamps on each, what lies beside a seal (O) |
| Progress | open all levels, all stars, fill a page, forget the album, forget the last rewarded day, save (K) and load (L) one pile |
| Log | filters for taps, clears, blockers, boosters; print the pile (P); a click on a line frames the stamps |

Log lines: `00:12 tap 23 tulip, shelf 5`, `00:12 clear tulip, Express 2, +200`, `00:13 seal 40 broken by 23`, `00:31 couriers: 12 rose, 33 key, 35 key`, `level 12 seed 2 try 1: lost, 14 left, 61 s, tap 40, boosters 1`. From real players: tries per level, stamps left and seconds per tap, to correct section 5.

## 12. Changes to the skeleton, targets and tests
- `TileSpot` gets the blocker, a number for the pair of a string and wet or dry. The state gets taps, opened blockers, Express and its window, score, continue used, the pictures of the kinds; `Take` gets the number of its tap, because undo gives back a whole tap. Couriers use `Place.Out`.
- `Seeds[Tries % Length]` becomes the last seed from the third try on. `Continue` also shuffles. The robot must see a closed envelope as something that covers.
- Progress: stars and wins by level, clears by stamp, two slots (route, letter), last rewarded day, letters won, losses in a row. If the layout of a waiting level has changed, it starts again for free.

| Tunable | Home | Now | Range | Why |
|---|---|---|---|---|
| Express window, highest factor | Config | 2 taps, x5 | 1 to 3, 4 to 6 | 1: 5 to 12% of clears are Express, 2: about 30%, 3: over half |
| Couriers | Config | 3 | 2 to 5 | one kind's worth |
| Free take outs after losses | Config | 1 from 3, 2 from 6 | | careless robot at 15, 20, 25, 30, kindest seed: 24, 14, 7, 7%; with 2: 47, 29, 16, 23% |
| Rewards, clears for a page | Config | sections 3, 4 | | |
| Kinds, Tangle, seeds, star scores | each level | section 5 | | |

Tests: every seed of route and letter wins in its own order; at least 6 free and at most 18% hidden in each pile; average robot within 8 points of its target; careful robot wins; never a state without a free stamp (random player, all boosters); each blocker's example above.

## 13. Not in the first version
Clock levels, win streaks, a second route, blockers with several hits, choosing boosters before a level, sharing the letter's result, music, landscape, a hint that is sold.

## 14. Risks
1. **The robot is not a person.** The average one looks 3 taps ahead and the careless one hardly at all; real players are somewhere between, and the hard levels lie far apart for them (68% and 1% in level 25). The first thing to measure on a phone.
2. **Small stamps.** 7 in a row are 48 dp, half of it often covered. If faces cannot be read, make the piles 6 wide.
3. **Gold may feel weak**, as it brings stamps and does not clear them. If so, first 4 or 5 couriers, and tune Tangle again.
4. **The seal needs its wax drops** to be understood: the stamp that opens it has left the pile long before.
5. **Short:** the route holds about an hour. After it only the letter, stars and album are left.
6. New faces at a continue throw away what the player had planned. The window says so before he pays.
