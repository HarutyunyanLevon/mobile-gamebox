# Match-3: new bonuses, combos and game feel

Asked by Levon on 2026-12-27. Levon's choices are marked (L), the rest is Claude's and easy to change.

## 1. Bonuses (L: like Royal Match)

| Match | Makes | Fires as |
|---|---|---|
| 5 or more in a line | colour ball | destroys all candies of one colour |
| L or T (a horizontal and a vertical run cross) | bomb | after a short fuse, 5x5 around it (radius 2) |
| exactly 4 in a line | rocket (`line_h`, `line_v`), across the line that made it | two halves fly apart and clear the row or column |
| 2x2 square | butterfly | flies to one target that helps a goal, else a random candy |

- The first row that applies wins. The bonus appears where the moved candy is, else at the crossing, else at the lowest, then leftmost cell. For an L or T the crossing comes first.
- Rockets, bombs, butterflies and colour balls have no colour and never take part in a match (L).
- They fire when tapped, when swapped with anything that can be swapped, and when another bonus hits them (L).
- A tap costs a move, as a swap does. A tap fires on release without a drag, so a drag from a bonus still swaps it.
- Swapped with a candy, a bonus fires in its new cell. If the candy makes a match there, that counts too.
- A colour ball takes the colour it was swapped with. Tapped, hit, or swapped with something without a colour, it takes the most common colour on the board.
- A free bonus is always a possible move: no reshuffle while one can be used.
- The paint bucket stays as it is, with a colour, fired by a match or a hit. It has no combos and is only on the levels Paint and Mix (L).
- 2x2 squares and drops now work on every level, Classic too, so the `Squares` switch goes away.

## 2. Combos (L): two bonuses swapped with each other

Both are used up. The combo fires in the cell the dragged one was moved to.

| Combo | Does |
|---|---|
| rocket + rocket | one row and one column, whatever way they pointed |
| rocket + bomb | three rows and three columns |
| bomb + bomb | 9x9 (radius 4) |
| butterfly + rocket, butterfly + bomb | the butterfly carries the other one to its target, which fires there |
| butterfly + butterfly | three butterflies, different targets if there are enough |
| colour ball + rocket, bomb or butterfly | the most common colour turns into that bonus one after another (rockets in random directions), then all fire one after another |
| colour ball + colour ball | the whole board: every candy, and one hit on everything else a bonus can hit |

What a combo hits can be another bonus, which then fires as usual.

## 3. Left over moves (L)

When the goals are reached, the board comes to rest, and then each move that is left turns a random candy into a rocket or a bomb. All go off and score. With time as the limit, one for each `SecondsPerBonus` left. There is a highest number, so that it never takes more than about 4 s. A tap skips it. The score counts, and the level is already won: closing the app during it loses nothing.

## 4. Files (L: one for each separate thing)

Unity assets in `Games/Match3/Content/Config/`, edited in the Inspector. Every time, size, strength and `AnimationCurve` is in one of them, none in code.

| Asset | Holds |
|---|---|
| `Game` | board size, colours, possible moves at the start, steps per second, base time and moves |
| `Score` | points, multiplier, floating numbers |
| `Bonuses` | what makes each bonus, blast sizes, speeds, delays, drops; how each one idles, forms, charges, flies and fires |
| `Combos` | sizes, delays and order of each combo, and how each one looks |
| `Movement` | swap, swap back, fall, landing, growing, reshuffle, the selected piece |
| `Destruction` | how a matched candy pops, and is pulled into the new bonus |
| `Blockers` | jelly, slime, ice and box damage, chameleon, cake, the collected cherry |
| `Screen` | shake, freeze, shock wave, flashes, vignette, each by strength of the hit; reduced motion |
| `Particles` | grain counts, speeds, sizes, lives |
| `Hints` | when and how a possible move shows |
| `Finale` | left over moves |
| `Sounds` | exists already |

`Look` keeps only pictures and colours. The rules never reference Unity: an asset holds the plain record of its rules (such as `BonusRules`) beside its view values, and `Match3Asset` puts the records together into `GameConfig`. Curves are view only, the rules keep plain numbers. A value that both need, such as a duration, is in the rules and the view reads it from there.

## 5. Feel (L: small matches light and quick, bonuses and combos dramatic)

| Moment | Strength | What happens |
|---|---|---|
| tap, swap | 0 | reacts in the same frame, curve with a little overshoot, a refused swap bumps and shakes its head |
| match of 3 | 1 | quick pop, dissolve, few grains. No shake, no freeze |
| bonus forms | 2 | the matched candies are pulled together, flash, the bonus pops in with overshoot |
| rocket | 3 | short pull back, then two halves with an energy trail; a light shake along its way |
| bomb | 4 | swells and sucks its neighbours in, freeze, flash, wave, neighbours are pushed away and spring back, shake |
| combo | 5 | the two pieces melt together first, board darkens for a moment, longer freeze, biggest wave and shake |
| colour ball | 4 | spins up, lightning to each candy, they tremble before they go |
| two colour balls | 6 | everything, once |
| finale | 3 | one beat for each bonus, rising in pitch |

- Shake, freeze, vibration and sound volume grow with the strength (L). Shakes add up to a limit, and freezes never add up.
- Input is never blocked by an effect. A freeze is at most 90 ms, and stops the clock (L).
- What a player must read (goals, moves, bonuses on the board) is never covered for more than 150 ms.
- Setting "Reduce motion" (L), for all games: no shake, no wave, no freeze, no full screen flash, weaker push, faint light and rings of blasts. Off at first.

## 6. Shaders (L: more of them)

1. **Shock wave**: a ring that bends the picture, for bombs and combos. Several at once. Costs nothing while none runs.
2. **Dissolve**: a destroyed candy burns away from its edge with a glowing rim.
3. **Lightning**: beams of the colour ball, moving noise.
4. **Energy trail**: behind rockets and carried bonuses.
5. **Shine**: a light that sweeps over a bonus at rest, and an outline glow for the selected piece.
6. **Swirl**: the surface of the colour ball turns.
7. **Jelly**: wobbles softly, more when something lands on it.
8. **Vignette**: red pulse in the last seconds, dark for a moment before a big combo.
9. **Backdrop**: slow soft lights behind the board.

Mobile rules: no depth texture, no grab of the screen but for the shock wave, at most two texture reads in the sprite shaders, works in OpenGL ES 3 and Vulkan.

## 7. Way back to the hub (L)

A home button in the row under the board, beside the X. It asks like the X, because leaving a level with goals costs a life, and then goes to the hub. The X still goes to the list of levels. Once the level is won, in the finale, there is no question: the finale ends at once, the reward shows, and then the hub opens.

Two tips show once each, when the board is at rest: at the first bonus "Tap it, or swap it with a neighbour", and at the first two bonuses side by side "Swap two bonuses for a combo". The clock stands still until the next move, which ends the tip.

## 8. Balance (L: retune the goals)

A simulated player with 60 s who acts every 2.5 to 3.5 s wins 85 to 90%, with 30 moves 95 to 100%. The new one also taps bonuses and makes combos when it sees them. The time and moves are the player's choice, so only goals and layouts change.
