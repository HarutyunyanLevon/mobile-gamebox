# Stage: 2, Vertical Slice
Set: 2026-12-26 (inferred, waits for Levon's yes)

## Why
Match-3 has one full loop at near-final looks and sound: hub, level, win or loss, rewards, quests. It runs in an Android emulator. Nobody has played it on a phone yet.

## Exit criteria
- [x] One full session loop at target quality: `WholeAppTest` plays it from the hub to the reward and back
- [x] First version of the tutorial and the introduction dialogs
- [ ] Performance budget on a real phone. Measured so far, on a PC at 60 fps: the rules allocate about 10 to 30 KB a frame (it was 180 to 220), the goal is 0
- [ ] `game-review` without blockers

## Next step
Levon plays it on a phone and says what feels wrong. The economy numbers in `TUNING.md` are first guesses.
