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
