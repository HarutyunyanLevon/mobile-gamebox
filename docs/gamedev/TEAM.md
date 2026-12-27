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
