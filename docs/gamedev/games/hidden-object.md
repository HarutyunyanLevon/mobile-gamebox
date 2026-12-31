# Where's My Umbrella? (hidden object)

Status: approved by Levon on 2026-12-27 (drawn by code; station; no clock; one scene first, then two more; our ideas; the architecture). Numbers are first guesses from a simple model (section 7); nobody has played it.

## 0. Changes since the draft: these win over the sections below

1. The name is **Where's My Umbrella?** The code name is `Hidden`, the module id stays `hidden`.
2. The first scene is the **office** (the sample Levon saw), wider and fuller. Carriage and luggage room follow after Levon has played it; until then the station screen shows them as closed for repairs, and rank 3 opens nothing yet.
3. The scene is **4096 x 3072 px, shown 720 x 540 dp wide** at the widest zoom, or larger where the play area needs it. Closest zoom 2.5 times the widest.
4. **No bell** in the first version: dog, free help and easy last wishes are enough. A new rank pays 50 coins only.
5. Office: parts that open are the **drawer** of the counter, the **trunk** and the **curtain** of the window. Repairs: 1 the **wardrobe** (boarded up, then open and full of places), 2 the **lamps** (evening visits), 3 the **big clock** (runs, a cuckoo).
6. No own title for each star, no new item in the shared inventory, no changes to match-3.

## 0b. The file between the pictures and Unity: `scene.json`

`Tools/HiddenObject/scene.js` writes it, `Gamebox.Hidden.Editor` imports it. Pixels of the scene, y down, from the top left.

```json
{ "name": "office", "size": [4096, 3072], "dp": 720,
  "arrangements": ["A", "B", "C"],
  "parts":   [ { "name": "drawer", "x": 0, "y": 0, "w": 0, "h": 0 } ],
  "repairs": ["wardrobe", "lamps", "clock"],
  "lights":  [ { "name": "lamp1", "x": 0, "y": 0, "r": 0, "repair": "lamps" } ],
  "things":  [ { "name": "umbrella_red", "title": "Umbrella", "family": "umbrella", "colour": "red",
                 "traits": ["white dots", "wooden handle"], "clue": "Red, white dots, wooden handle", "oddity": false } ],
  "layers":  [ { "file": "back", "x": 0, "y": 0, "w": 4096, "h": 3072 },
               { "file": "A_umbrella_red", "thing": "umbrella_red", "arrangement": "A", "inside": "drawer",
                 "x": 0, "y": 0, "w": 0, "h": 0, "visible": 0.8, "contrast": 0.3, "dp": 30, "alike": 2 },
               { "file": "drawer_open", "part": "drawer", "open": true, "x": 0, "y": 0, "w": 0, "h": 0 },
               { "file": "wardrobe_done", "repair": "wardrobe", "done": true, "x": 0, "y": 0, "w": 0, "h": 0 } ] }
```

- `layers` are in drawing order, back to front. A layer shows when **all** its conditions hold: `arrangement` is the visit's, `inside` names a part that is open, `part`/`open` and `repair`/`done` fit the state. No condition = always. Only layers with `thing` can be found, and `needs` names a repair without which the thing is not used.
- `alike` = other things of the family within 120 dp. `family` is empty for single things. Things that count for the same word share `title` and `family`.
- Pictures: `<file>.png` for each layer; `cards/<thing>.png`, 192 px, unshaded and complete, for the list.
- An oddity has a layer in one arrangement only. The cat is a part named `cat` without layers of its own state.
- Movement (steam, clock hands, cat's tail, light) is made in Unity from separate layers whose `file` starts with `anim_`, with the turning point in `px`, `py`.

**The game in two sentences.** You work at the lost property office of a small town station. People tell you what they lost, and you find it in a cosy, crowded picture that you drag and pinch.

## 1. What is needed for a modern feel

| # | What | What we do | Seen in |
|---|---|---|---|
| 1 | A big living picture that you move with your fingers, not a still photo with a list | Two screens wide, drag, pinch, small loops, things that open | [Scavenger Hunt](https://apps.apple.com/gb/app/scavenger-hunt/id1613687713), [Hidden Folks](https://gamedeveloper.com/design/building-thousands-of-tiny-interactions-into-i-hidden-folks-i-) |
| 2 | No pressure: you cannot lose | No timer in normal visits. A quick player gets more stars, a slow one still finishes | [June's Journey has no loss](https://naavik.co/deep-dives/junes-journey-hidden-object-game/), [Hidden Folks removed most timers](https://gamedeveloper.com/design/building-thousands-of-tiny-interactions-into-i-hidden-folks-i-) |
| 3 | Never stuck | Free hints that come back, and help by itself after 40 s | June's Journey: a free hint every 30 s. Its lack was the main fault in [Hidden Through Time 2](https://www.pocketgamer.com/hidden-through-time-2-myths-magic/review) |
| 4 | Fair hiding | Hidden by overlap and by similar things, never tiny or invisible. Measured before it ships | ["Clever, not almost invisible"](https://www.pocketgamer.biz/hidden-object-renaissance-or-not/); reviews of [Find Master](https://apps.apple.com/us/app/id6479282952) complain about tiny things |
| 5 | One scene, many visits | Other places, other kinds of list, evening, repairs | [June's Journey: 5 stars](https://gamedeveloper.com/design/june-s-journey-breakdown), [Seekers Notes: 10 ranks, 8 modes](https://seekersnotes.com/blog/locations-tutorial) |
| 6 | Finds that feel great | The thing pops out, flies to its owner, who is happy; rising notes | our own standard from the first two games |
| 7 | A reason to search | People, short talks, humour in the clues | [Lost and Found Co.](https://boilingsteam.com/lost-and-found-co), Hidden Folks |
| 8 | No interruptions | No ads, no energy, no shop windows | Ads are the main complaint in both store pages above |

**Left out on purpose:** energy per scene (June's Journey: 15 a scene), a time limit that shrinks with rank and costs time for wrong taps ([Hidden City](https://www.levelwinner.com/hidden-city-hidden-object-adventure-guide-tips-cheats-tricks-to-solve-all-mysteries/)), clubs and leagues (offline), a new scene each week (art cost), scrambled words (reading, not looking).

## 2. The premise, judged honestly

**For:** it explains every list, brings its own scenes, gives small talks for free, and stations are naturally full of things. The flower shop's customers (Rosa, Theo, Mina, Mr. Finch) can be the passengers: same town, portraits are already drawn.

**Against:** it is not new. [Lost and Found Co.](https://intoindiegames.com/reviews/lost-and-found-co-review/) came out on PC in March 2026, and a web game, [Hidden Objects: Lost and Found Train](https://playgama.com/game/hidden-objects-lost-found), has almost this exact theme. Our name must be another one. What can be our own is *how* people ask (section 4, descriptions), not the theme.

| Alternative | Good | Bad |
|---|---|---|
| **The attic**: grandmother's house, each found thing brings back a memory | Very cosy, clutter is natural, few people to draw | No reason for a new list each time; closer to old hidden object games |
| **Night at the museum**: exhibits swap places, put them back before morning | Fun states, the lantern fits | Odd-one-out more than searching; every exhibit is a costly single picture |

Recommendation: keep the station.

## 3. Core loop

| Time | What happens |
|---|---|
| 5 to 10 s | Look, drag, tap, the thing flies to its owner, a new wish slides in |
| 1.5 to 3 min | One **visit**: 3 passengers, 12 things, 1 to 3 stars, coins |
| 5 to 10 min | 2 to 4 visits: a rank of the scene or a repair |
| Day | 3 visits with double tips, one Rush hour that pays |
| Week | All 3 scenes mastered, all 9 repairs, 9 oddities on the office shelf |

```
stars -> scene rank -> new places, new kinds of list, next scene
coins -> repairs    -> a new corner to search, lamps = evening visits
```

## 4. Exact rules

### The scene
- Size at the widest zoom is 720 x 560 dp on a 360 x 800 dp phone; always at least as large as the play area, so no empty edge is seen. Closest zoom is 2.5 times that.
- A visit opens at the widest zoom, in the middle. One finger drags (with a short glide), two pinch around their middle. A **zoom button** by the right thumb switches between widest and 2x, for one hand.
- About 36 **things** can be found in each scene: 6 families of 4 look-alikes (umbrellas, suitcases, hats, ...) and 12 single things. All other things are fixed.
- An **arrangement** says where each thing lies. Each scene has 3 (A, B, C). Every one is measured by the scene tool and looked at by a person. Nothing is placed by chance.
- 3 parts per scene **open** (drawer, curtain, lid). All have the same brass handle, and nothing else looks as if it opens. Open stays open until the end of the visit. Things lie inside only from rank 2 on.

### What a tap does
A touch is a tap if it moves less than 10 dp and lasts less than 0.4 s. A second finger cancels it. Then, in this order, the first that fits:
1. A wanted thing whose picture is under the finger, front-most first: **found**.
2. A closed part or the station cat: it opens, or purrs.
3. A wanted thing whose visible edge is within 12 dp of the finger, nearest first: **found**.
4. A look-alike of a wanted thing: it shakes, the owner says "Close! Mine has a wooden handle." **Counts as a miss.**
5. Anything else: a small puff of dust. **Counts as a miss.**

Things covered by a closed part cannot be tapped. A found thing leaves the scene; the next tap works at once, also while it flies.

### Wrong taps and spam
- A single miss costs nothing: no points, no combo, no red cross.
- **4 misses within 6 s**: the passenger says "Easy, it is fragile!", the combo goes to 0 and taps do nothing for 2 s. Each further time in the visit it lasts 1 s longer, up to 4 s. Dragging and zooming still work.
- Leaving and coming back does not end the pause.
- Check, simulated: tapping a net over the scene takes 6 to 10 minutes for one star. One tap a second on each thing in turn, without a look at the list, brings one star too; with 3 s instead of 6 it brought three.

### The list
- 3 passengers, 4 things each. **4 wishes** are shown at once, each with the small face of its owner. 4, because a fifth saves only about 4% of the time and makes each picture smaller.
- 0.6 s after a find the next wish slides into the *same* slot; the others never move. When a passenger has all 4 things, they say thanks and leave.
- Mix: 5 easy, 5 middle, 2 hard (from rank 3 on 4, 5, 3). The first four are the easiest, apart from two easy ones kept for the end, so the first find comes soon; the **last two are always easy**: searching for one last hard thing is the worst moment of the genre. The rest come in between by chance.
- No two wishes of a visit may be answered by the same thing. A thing is not asked for in two visits in a row while others of its class are left.

### Kinds of list
| Kind | From rank | The wish shows | What counts |
|---|---|---|---|
| Pictures | 1 | the picture | exactly that one |
| Words | 2 | "Umbrella" | any of the family |
| Descriptions | 3 | "Red, white dots, wooden handle" and the family's outline | the one look-alike that fits |
| Outlines | 4 | a dark silhouette | any thing with that outline |

- A description must fit exactly one thing in the arrangement **even without its colour word**, so colour-blind players can solve it. A test checks this for all data.
- The visit's kind, arrangement and time of day take turns among what is unlocked, never the same kind twice in a row once there are two. The card before the visit shows them. Repeating a visit does not let the player choose.

### Evening
From the scene's second repair (lamps) on, every third visit is in the evening. The picture is dark except for a circle of light, 130 dp in radius, that stays in the **middle of the play area**: you move the scene under the light, so your finger never covers what you look at. In the evening every edge of the scene can be dragged to the middle. Things in the dark can still be tapped.

### Hints and help
- **Station dog Biscuit** is the hint button. It holds 2 sniffs, starts full, one comes back every 45 s of play. Free, never sold.
- A sniff goes for the wish the player tapped; if none, for the oldest. Paw prints run to the place and draw a circle of 90 dp around it (not centred on it). If the place is outside the view, an arrow at the edge points there; the view never moves by itself. If the thing is inside a closed part, the circle is around that part.
- A second sniff for the same wish makes the thing itself hop.
- 25 s without a find: the dog wags. 40 s: a free circle for the easiest wish. 60 s: that thing hops. Nobody can be stuck. These waits run only in play, not in windows.
- **Bell** (an item): everything wanted hops once. 2 at the start, 1 for each new rank. Not sold in the first version: with free hints nobody would need to buy it.

### Points, combo, stars
- The combo is 0 to 5. An own find raises it by 1, then pays 100 x combo. Every 10 s without a find lowers it by 1. The bar stands still while a window or a pause is open.
- A thing found with help pays 100, leaves the combo as it is and fills its bar.
- 1 star for finishing, 2 from 3000 points, 3 from 4500. The most is 5000.

### Worked example
Hall, rank 1, pictures, first visit of the day. Seconds between finds: 4, 6, 5, 13, 7, 8, 24, 5, 9, 22, 6, 11.

| Find | Combo | Points | Sum |
|---|---|---|---|
| 1 to 3 | 1, 2, 3 | 100 + 200 + 300 | 600 |
| 4 (13 s: down to 2, up to 3) | 3 | 300 | 900 |
| 5, 6 | 4, 5 | 400 + 500 | 1800 |
| 7 (combo fell to 4, sniff at 18 s) | 4 | 100 | 1900 |
| 8, 9 | 5, 5 | 500 + 500 | 2900 |
| 10 (22 s: down to 3) | 4 | 400 | 3300 |
| 11 | 5 | 500 | 3800 |
| 12 (11 s: 4, then 5) | 5 | 500 | **4300** |

120 s, 2 stars. Coins: 15 + 2 x 5 = 25, doubled because it is one of the first 3 visits today = **50**.

### End, ranks, coins
Order at the last find: thing flies, passenger thanks, **save**, result window (stars, coins, rank bar), then a new rank or a talk.

| Rank | Stars in this scene | Opens |
|---|---|---|
| 2 | 3 | words, arrangement B, things inside parts |
| 3 | 9 | descriptions, **the next scene** |
| 4 | 18 | outlines, arrangement C, Rush hour here |
| 5 | 30 | mastered: gold frame |

- Each new rank: 50 coins. Visit: 15 coins + 5 per star, first 3 visits a day double. Station cat, in another place each visit: 5 coins once per visit. Oddity (below): 25 coins once.
- **Coins buy repairs**, 3 per scene, in order: a new corner that opens (hall: kiosk), lamps (evening), and one that moves (hall: the clock). Prices 120, 300, 400 / 150, 220, 300 / 220, 300, 380, together 2390. A new player has 200 coins, so the first repair is possible after the first visit.
- **Oddities**: each arrangement holds one silly thing that no list mentions (a fish with a ticket). Found once, it stands on the office shelf. 9 in all.

### What a visit costs
Nothing. No energy, no lives: there is no way to fail, so a life could only punish leaving. Endless play is slowed by the double tips ending, not by a wall.

### Interrupted
Saved after every find: arrangement, kind, wishes, what was found, points, combo, open parts, seed, what is left of a pause for wrong taps. The sniffs are saved by the shared refill; a rush hour has a full dog of its own and gives the visit's sniffs back. Coming back shows "Go on" and the same picture; the combo bar starts full. Leaving is free. Starting another scene ends the old visit after a question.

## 5. Rush hour (the only clock)
A choice, from rank 4: 90 s, pictures, endless wishes, daylight. Counts finds and saves the best. Once a day it pays 2 coins per find, else only the record. The clock starts with the first touch and stops in pauses. If the app is killed the run is lost, but not the day's payment.

## 6. First minute (tutorial)
| Second | What the player sees |
|---|---|
| 0 | The hall opens. No talk before the first tap. Rosa: "My umbrella! Do you see it?" One wish, one large umbrella in the middle, the hand points |
| 5 | Found: big reward moment. Two more wishes that are visible at once, no hand |
| 15 | A hat at the edge: a drag hand, until the view has moved |
| 25 | A small pocket watch: pinch hand. The zoom button also counts |
| 40 | A drawer with a brass handle wiggles. Inside: a ticket |
| 50 | Biscuit barks: "Tap him if you are lost." The tutorial's sniff is free |
| 60 | Fixed ending: 2 wishes alone, 3 stars, 50 coins, the kiosk can be repaired |

The first visit has 8 things, always the same places, no spam rule, no combo bar. Every step waits for the player. Words, descriptions and evening each get one line the first time.

## 7. Numbers, model and targets

**This section is about one scene, the office**, because only that one exists. Scenes 2 and 3 are not in any number below.

**Time to find one thing, looking for it alone** (mean, seconds), from the scene tool's numbers for the thing at the widest zoom:
```
m = 10 x (30 / dp) x (0.8 / visible) x sqrt(0.3 / contrast) x (1 + 0.2 x look-alikes near it)
    x kind (picture 1, word 1.3, outline 1.4, description 1.5) x 1.3 in the evening
    x 0.9 per earlier visit to this arrangement (not below 0.6)
    x player (quick 0.7, normal 1, slow 1.6)
```
Easy: under 8. Middle: 8 to 18. Hard: 18 to 35. Above 35 the thing is moved or taken off the list. Searching for n things at once is taken as sqrt(n) times as quick, plus 1.5 s to move and tap. The formula's shape follows what is known ([things are missed more in clutter far from where one looks](https://arxiv.org/pdf/1608.04042)); **its numbers are invented**. The game logs real times to correct them.

The robot plays the real rules and the office of 2026-12-27: 60 players of each sort, 30 days. They sniff after 25 s, tap wrong before 5 / 10 / 30% of their taps, and buy each repair as soon as they can. The first visit is a tutorial with the 8 easiest things.

| | quick (8 visits a day) | normal (5) | slow (5) |
|---|---|---|---|
| Pictures by day: middle / slowest tenth | 57 / 75 s | 73 / 98 s | 104 / 139 s |
| Descriptions by day | 74 / 98 s | 94 / 126 s | 132 / 171 s |
| 3 stars, pictures / descriptions, by day | 98 / 89% | 89 / 63% | 49 / 17% |
| 3 stars, first 20 visits | 82% | 55% | 16% |
| First find, middle | 3.4 s | 4.1 s | 5.9 s |
| Longest wait for a find, average visit, pictures / descriptions | 13 / 17 s | 17 / 22 s | 24 / 29 s |
| Visits with a wait over 40 s, first 20 visits | 0% | 0.5% | 5.8% |
| Rush hour, finds | 21 | 16 | 12 |
| Rank 2 / 3 / 4 / 5 after visit | 1 / 3 / 7 / 11 | 1 / 4 / 7 / 13 | 1 / 5 / 10 / 17 |
| Repair 1 / 2 / 3 after visit | 1 / 3 / 10 | 1 / 4 / 11 | 1 / 4 / 12 |
| Play time until the office is mastered | 15 min | 22 min | 40 min |
| Coins a minute, from day 6 (without cat, oddities, Rush hour) | 35 | 30 | 19 |

| Target | Value |
|---|---|
| First find | under 5 s |
| First repair | first visit, at most the second |
| Second scene | not yet: it would open at rank 3, visit 3 to 5, day 1 |
| Something new (rank, repair, kind, arrangement, evening) | at least every 3 visits until all is mastered |
| Longest time without a find | under 40 s for 9 of 10 slow players |
| 3 stars, normal player | 40 to 65% |

**What this says:** the targets are met, except the first find of slow players (5.9 s) and something new for them (up to 4 visits without, 5 in the slowest tenth). One scene holds about 15 to 40 minutes of new things, on day 1 to 4. After that only visits, the cat and Rush hour are left, and coins pile up: a normal player has about 7300 after 30 days. More needs the next scene. The times are a model; nobody has played it.

Robot test (`Rules.Tests/BalanceTests.cs`): plays with this model, seeded, three players, 4 days, and one normal player for 30; fails if a target drifts. After a new export of the scene, copy its `scene.json` to `Rules.Tests/office.json`. Tunables go to `Games/Hidden/Content/Config.asset`: tap limits, spam limits, combo time and top, star points, hint times, slots, mix, ranks, prices, evening share.

## 8. Dead ends and holes, checked
- Not found for a long time: the 40 s and 60 s help. No coins: visits are free. All mastered: visits, Rush hour, cat and coins go on.
- A thing covered by another findable one: the tool measures the whole arrangement, and finds only uncover more.
- Ways to earn without playing: none; a visit needs 12 finds. Clock set ahead: gives double tips again, worth about 80 coins; accepted, like the shop's daily flower. Clock set back: no new day.
- A new version moves things during a saved visit: if the arrangement's version differs, the visit starts again from the beginning; what it had not paid yet is not paid.
- Risk: other games' coins can buy all repairs early. Accepted, coins are shared; a repair of a closed scene cannot be bought.

## 9. Screens (portrait, 360 x 800 dp)

Way in: hub, station, scene card, play: 3 taps. Later the hub tile opens the last scene's card.

```
 STATION                      PLAY                          RESULT
+----------------------+   +----------------------+   +----------------------+
| <   Station   (o)350 |   | II (Rosa)(Theo)(Mina)|   |     * * *            |
|                      |   |    ooo.  o...  ....  |   |  Everyone is happy!  |
|  [ Hall      *12/18 ]|   |==== combo x3 ========|   |  Rosa  Theo  Mina    |
|  [ rank 4, gold bar ]|   |                      |   |  4300 points         |
|  [ Carriage   *2/18 ]|   |    THE SCENE         |   |  +25  x2 = 50 coins  |
|  [ Luggage   locked ]|   |    drag, pinch       |   |  rank [#####---] 2/3 |
|   "rank 3 in Carriage|   |    nothing on top    |   |                      |
|    opens this"       |   |    of it             |   |                      |
|                      |   |                      |   |                      |
| (shelf)  (Rush hour) |   +----------------------+   |  (repair the kiosk)  |
|                      |   |[w1][w2][w3][w4]      |   |                      |
| [   GO TO THE HALL  ]|   | dog 2            zoom|   | [       NEXT        ]|
+----------------------+   +----------------------+   +----------------------+
```
- **Play**: top bar 56 dp, scene, tray 148 dp, plus safe areas. The scene has its **own rectangle between the bars**: no HUD ever lies on it. About 540 dp stay for it on a tall phone, 410 on 360 x 640. A tablet shows more of the scene; the bars stay the same height, 480 dp wide in the middle.
- Wish card 76 x 76 dp, owner's face 20 dp in its corner, text at least 12 sp. Descriptions need two cards per row and make the tray 60 dp higher. Holding a card shows it large above the tray while held.
- Dog and zoom 56 dp, in the thumb zone. Pause is far from them, at the top.
- Smallest thing: 20 dp at the widest zoom, so 50 dp at the closest. The picture must look sharp at 2x: 4320 x 3360 px in tiles.
- States: locked scene says what opens it; "Go on" replaces the main button for a saved visit; a scene that is loading shows its blurred small picture; no error or offline state, all is on the phone.
- No information by colour alone: found = check mark, combo = number, look-alikes differ in shape or pattern.

## 10. Feel
1. **Find**: ducks and hops 0.18 s, white outline, flies on without a gap in an arc to its owner; the card stamps "found" and gives way, points rise in the color of the combo. Rising notes with the combo.
2. **Passenger done**: jumps, holds the thing up, walks off.
3. **Close!**: the look-alike and the wanted card shake their heads. Funny, not a punishment.
4. **Miss**: dust, soft tock. No red, no buzz.
5. **Repair**: three blows of a hammer, then the scene itself changes in front of you, and stays so.
6. **Alive**: steam, clock hands, cat's tail, at most 6 small loops in view, none on a wanted thing.
7. **Rush hour**: a whistle when the clock starts; in the last 10 s it turns warm, pops and ticks higher each second; a whistle ends it.
8. **Toasts** of the app wait until a visit is over: they would cover Pause and the passengers.

## 11. Sounds
- find: 5 chimes, up with the combo
- fly in: short whoosh, then a paper stamp
- passenger done: two-note hum, happy
- miss: dull wooden tock; look-alike: "mm-mm"
- too many taps: conductor's short whistle
- open: drawer slide, curtain, lid creak
- dog: sniff-sniff, one bark when the player is long without a find
- cat: purr; oddity: small fanfare on a kazoo
- combo lost a step: soft falling note
- star, rank, repair: as in the flower shop
- station loop: quiet hall, far train (off with the sound switch); evening: crickets

## 12. Pictures: the budget
| What | Count | How it stays cheap |
|---|---|---|
| Backdrops | 3 | hall, carriage, luggage room; evening is a tint plus lamp glows |
| Families | 8, each 4 looks | one function each: colour, pattern, handle, tag. Shared by all scenes |
| Single things | 12 per scene | |
| Fixed clutter | about 25 per scene | same functions, other sizes and colours |
| Parts that open, repairs, oddities | 9 each | open and closed; broken and whole |
| Cat, dog | 3 poses each | |
| Passengers | 4 | exist, from the flower shop; move them to the shared group |

Order: one corner of the hall at final quality, Levon looks, then the hall alone and playable in all kinds, and only then scenes 2 and 3.
The scene tool still needs several arrangements per scene. Set `dp: 720` in the scene's file, because our scene is two phone widths wide at the widest zoom. The first sample is in `Tools/HiddenObject`.

## 13. Cheats and log
| Part | Cheats |
|---|---|
| Seed | new visit (G), restart with the seed in the field (R) |
| Visit | finish (W), find the next wish (N), endless sniffs (T), hint (H), autoplay with the model's times (A), break the visit off (E) |
| Pieces | click a wish card to find it, right click to swap it for another |
| Scene | arrangement A, B, C; kind of list; evening on or off (V); open all parts (X); jump to a scene |
| Show | outline everything that can be found, coloured by easy, middle, hard, with its number (O); tap areas |
| Progress | +1 rank, all scenes, next repair for free, forget oddities, reset the day's tips |
| Board | save (S) and load (L) one visit |
| Log | filters for finds, misses, hints, coins; print the list (P), clear (C), save to a file; a click on a line frames the thing |

Log lines: `00:41 found umbrella-3 (Rosa) 6.2 s, model 7.1 s, zoom 1.6, combo 3, +300`, `00:44 miss at 512,300 near hat-2`, `00:52 sniff 1 for watch`, `visit hall B words day seed 4711: 120 s, 4300, 2 stars, +50`. The pair *real time, model time* is what corrects section 7.

Quests: signals `ThingFound` and `VisitFinished`, added at the end of `SignalKind`.

## 14. Not in the first version
The bell, Fourth scene, puzzles between scenes, spot the difference, mirrored or scrambled lists, energy, paid hints, office decorating, ads, leaderboards, events, moving things to find, voice, music, landscape.
