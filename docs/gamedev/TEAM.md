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
