# Stage: 2, Vertical Slice
Set: 2026-12-26 (inferred, waits for Levon's yes)

## Why
Match-3 and the flower shop have one full loop each at near-final looks and sound. They run in an Android emulator. Nobody has played it on a phone yet.

## Exit criteria
- [x] One full session loop at target quality: `WholeAppTest` plays both games from the hub and back
- [x] First version of the tutorial and the introduction dialogs
- [ ] Performance budget on a real phone. On a PC the match-3 rules now make almost no garbage: 1 byte a tick at rest, 155 when busy (it was 5 to 10 KB)
- [x] `game-review` without blockers: `reviews/2026-12-27.md`

## Next step
Levon plays it on a phone and says what feels wrong. The economy numbers in `TUNING.md` are first guesses.

# Hidden object: stage 1, Prototype
Set: 2026-12-27 (concept approved by Levon)

Design in `games/hidden-object.md`. The office scene is built and playable in every kind of list; feel pass and a look on the Android emulator are done. Levon plays it before scenes 2 and 3 are drawn.
# Special Delivery: stage 2, Vertical Slice
Set: 2026-12-29 (inferred, waits for Levon's yes)

Design in `games/tiles.md`. All 30 levels, letters, album and route can be played, with final pictures and sounds. Nobody has heard the sounds or played it on a phone yet. Levon plays it next.
