# Team log

Who made and who checked what. The team lives in `.claude/agents`; its source is the repo `unity-gamedev-team`.

| Date | Task | Agent | Result | Checked by | Lesson for the team |
|---|---|---|---|---|---|
| 2026-12-26 to 27 | Match-3, cheats, flower shop | none, the main session alone | Built and pushed | the same session | The team was not used: sessions opened in another folder don't list its agents. `CLAUDE.md` now says what to do then |
| 2026-12-27 | Review of both games: rules, first minutes, balance, UI, speed | game-qa-analyst (two), game-systems-designer, game-ui-ux-designer, game-performance-engineer | About 40 weak spots, no crash and no lost save | producer, in the code | A finding is a claim: one of them was partly wrong |
| 2026-12-27 | Shared systems and hub | unity-developer | Saves, windows, quests, back button | Unity tests, screenshots | Unity's letters after number arrays are not damage |
| 2026-12-27 | Flower shop: 15 fixes and the first ten minutes | unity-developer | Seed bag no longer leaves the player idle | simulated player, Unity tests, screenshots | .NET 8 accepts calls Unity lacks: also build for `netstandard2.1` |
| 2026-12-27 | Shop pictures, evening street | game-art-director | Redrawn | screenshots in three sizes | Judge a backdrop with the real screen on top |
| 2026-12-27 | Match-3: 14 fixes | unity-developer | Boosters, tutorial, garbage 5 to 10 KB a tick down to almost none | 168 games compared before and after, Unity tests, screenshots | View code can be compiled without Unity |
| 2026-12-27 | Hidden object: draft design | game-systems-designer | `games/hidden-object.md`, model of 20,000 visits | producer, by reading | A game without payments needs its own player types |
| 2026-12-27 | Hidden object: does the architecture fit | unity-developer, read-only | It fits; drag and pinch, scene loading and hit testing are missing | producer, in part | Large content by `AssetReference`, check that Unity's version is supported |
| 2026-12-27 | Hidden object: sample scene | game-art-director | The office, 18 things to find | producer, by eye and by comparing layers with the picture | One light for all parts; the layer cutter made too many layers |
| 2026-12-27 | Match-3 remake: rules of bonuses, combos, finale | unity-developer | 10 combos, one config for each thing | 513 rule tests, 9,800 random games by the tester | A charging piece must keep its cell |
| 2026-12-27 | Match-3 remake: bonus pictures | game-art-director | Redrawn, with light layers | producer, on a mock board | Judge pieces on a mock board |
| 2026-12-27 | Match-3 remake: 21 sounds | game-audio-designer | Made by code | measured only, nobody has heard them | Rank loudness as the ear hears it |
| 2026-12-27 | Match-3 remake: 11 shaders | unity-developer | Wave, dissolve, lightning and more | sheets of frames, compiled for GLES3 and Vulkan, emulator | Values per piece in the vertex colour keep batches together |
| 2026-12-27 | Match-3 remake: feel, curves, configs | game-feel-designer | Every moment by strength | strips of frames, tester | Build the strip tool first |
| 2026-12-27 | Match-3 remake: home button, tips, reduced motion | unity-developer, game-ui-ux-designer | Done | play test, screenshots | |
| 2026-12-27 | Match-3 remake: goals of 13 levels | game-systems-designer | 85 to 91% wins with 60 s | run again by the producer after the merge | Targets for two kinds of players can conflict: say which one counts |
| 2026-12-27 | Match-3 remake: review | game-qa-analyst, game-performance-engineer | 13 faults, 9 slow spots, none critical | proven in Unity or by games without it | Play tests that move a save aside can lose it when two run at once |
| 2026-12-29 | Special Delivery: does the architecture fit | unity-developer, read-only | It fits; a second finger in one frame was the trap | play test | `Pointer.current` is only the first finger, use `IPointerDownHandler` |
| 2026-12-29 | Special Delivery: can every pile be won | unity-developer | 4,050 deals replayed to a win | run again by the producer | Prove the riskiest rule before the skeleton |
| 2026-12-29 | Special Delivery: grey skeleton | unity-developer | Playable from the hub | Unity tests | Scenes can be written without the Editor |
| 2026-12-29 | Special Delivery: design | game-systems-designer | `games/tiles.md` | producer | Look at the robot before trusting its balance; test seeds one by one |
| 2026-12-29 | Special Delivery: 104 pictures | game-art-director | 30 stamps, blockers, route, album | proof sheets: small, grey, colour-blind, half covered | Test a picture the way it is seen: covered and dark |
| 2026-12-29 | Special Delivery: 44 sounds | game-audio-designer | Made by code | measured only, nobody has heard them | Add up the loudest moment |
| 2026-12-29 | Shared parts: hub for 6 games, boosters, quests | unity-developer | Done | Unity tests, screenshots | New boosters must reach old saves |
| 2026-12-29 | Special Delivery: rules, 30 levels, letters | unity-developer | Robots win within 8 points of the target | 50 rules broken on purpose, 49 caught | A robot looks too good on a seed picked for it |
| 2026-12-29 | Special Delivery: level screen; route, album, windows | unity-developer (two at once) | Met at one class; opened in Unity at the first try | Unity tests, screenshots | Agree on the class both use before they start |
| 2026-12-29 | Special Delivery: feel | game-feel-designer | 30 moments filmed and corrected | strips of frames | Film at a fixed step, keep the strips from before |
| 2026-12-29 | Special Delivery: screens | game-ui-ux-designer | 20 findings: hidden costs, a rule nobody taught | screenshots | List every way to lose and check that each is taught before |
| 2026-12-29 | Special Delivery: bugs and speed | game-qa-analyst, game-performance-engineer | 9 findings, no crash, no double payment | own tests in Unity | Compare what a tap takes with what is drawn on top |
| 2026-12-29 | Special Delivery: Android on a virtual phone | producer | The route did not scroll by finger, the first back press was lost | play tests with real input, seen on the virtual phone | Setting a scroll position in a test proves nothing about a finger; try the emulator early |
| 2026-12-29 | Special Delivery: second look | game-qa-analyst (fresh) | A trick for fewer draw calls drew wrong pictures, all tests were green | same scene with and without it; a test now looks at the pictures | Always a second judge after the fixes of the first |
| 2026-12-29 | Team: lessons of this game | producer | New skill `unity-without-editor`; it found 24 silent sounds | in the team repo | Check all links after every pull |
| 2026-12-29 | Same cheats everywhere: key table, list, seed row, log | producer | One table that every game uses | rule tests, play tests of every key | Write the shared part first, then let the games follow at the same time |
| 2026-12-29 | Same cheats everywhere: pause window, settings, back | unity-developer | One window in three games | play tests, screenshots in three sizes | |
| 2026-12-29 | Same cheats everywhere: hub, phone list, jumps, ready states, match-3 | unity-developer | Done, the host character removed too | play tests, screenshots | A field over the root must be gone before the root is |
| 2026-12-29 | Same cheats everywhere: flower shop, office, Special Delivery | unity-developer (two at once) | On the table, own keys only for what no other game has | rule tests, play tests | NuGet restores of many projects at once collide now and then: `asm.py` does one at a time |
| 2026-12-29 | Same cheats everywhere: bugs | game-qa-analyst (fresh) | 6 small faults, no lost save or life | read in the code, fixed, tested | A new button beside an old one: check what both do when tapped at once |
| 2026-12-30 | Same cheats everywhere: panel, phone list, pause window | game-ui-ux-designer (fresh) | 17 findings, 8 fixed: switches say on or off, no icon with two meanings, the office says that leaving is free | screenshots | A tap by code finds a covered button: let the test ask what a finger hits |
| 2026-12-31 | One set of systems: shared part, hub, match-3 | unity-developer | Refills, boosters, rewards, quests, sounds, buttons and logs once for all games; cheats and filters described by sheets | rule tests, play tests, screenshots | Write the contract first (`SYSTEMS.md`), and one test that asks it of every game |
| 2026-12-31 | One set of systems: flower shop, office, Special Delivery | unity-developer (three at once) | On the shared part, their own copies are gone | rule tests, balance compared with the version before, play tests | One folder of files for each developer, shared files stay with the producer |
| 2026-12-31 | One set of systems: money, lives, saves | game-qa-analyst (fresh) | Nothing lost or paid twice, 6 small faults, all fixed | rule tests, read in the code | Ask of every "use or buy": what if it is still locked |
| 2026-12-31 | One set of systems: cheats, windows, words | game-ui-ux-designer (fresh) | 12 findings: a search that took only digits, a result that showed the total as if it were won | in the code, play tests | A result window says "+N", a purse says the total |
| 2026-12-31 | One set of systems: those 12 findings | unity-developer | Fixed | producer, tests and screenshots | A tap right after a screenshot aims by the size of the picture: wait a frame first, or it misses now and then |
| 2026-12-31 | Counters count as the coins land; the phone's cheat list steps aside for a result | unity-developer | One shared flight for all games, a tick in the sheet | producer, tests, virtual phone | Two things that must end together share one source, not two times that must match |
| 2027-01-02 | Themes: pictures of Post office, Garden and Arcade | game-art-director | 9-slice pictures, white icons and hub backdrops, drawn by code | measured contrast, pictures side by side | Measure contrast on the finished picture, not on the colour that was planned |
| 2027-01-02 | Themes: a click for each | game-audio-designer | Three clicks as loud as the old one | measured only, nobody has heard them | |
| 2027-01-02 | Themes: kit, service, all windows, hub, bars | unity-developer | Every window follows; a tour photographs each screen in each theme | producer, tests, screenshots, Candy compared with before | Photograph everything before the first change |
| 2027-01-02 | Themes: how they look | game-ui-ux-designer (fresh) | 13 findings, 12 fixed: a choice that looked unchosen, a lock that looked open | pixels measured in the screenshots | Put "off", "locked" and "chosen" beside their opposite in every theme |
| 2027-01-02 | Themes: code, files, saves | game-qa-analyst (fresh) | 8 findings, 7 fixed: a shared theme used a picture of one game, so every game would load that game's art | read in the code, seen in the bundle layout | A test that skips files must be asked what it skips |
