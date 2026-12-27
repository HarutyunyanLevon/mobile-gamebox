# The look: a crowded, cosy station at sunset

**Size.** A scene is 4096x3072 pixels, 720x540 dp. A thing is 20 to 40 dp; nothing below 18 dp, less than 40% visible, or with a contrast under 0.08 may be asked for. `check.js` stops the build otherwise.

**Outline.** Every object has a closed outline in a very dark shade of its own colour, never black, 4 to 6 pixels, round joints. Lines inside are thinner. The outline is what keeps a pile readable, so nothing goes without one except light, steam and the floor.

**Colour.** All colours come by name from `P` in `kit.js`, each as light, middle and outline: rasp, teal, must(ard), plum, blue, green, red, cream, brass, wood. The room is dark and quiet (petrol wall, plum cupboard inside, red-brown wood), things are clear and saturated. A place is quiet around a hard thing, not empty: the rug, the door and the wardrobe are where the eye rests.

**Light.** From the top left, warm from the window. Each object has a gradient from light to middle downwards, a rim of light on the upper left, one soft gloss, and a soft shade below right (`lit` in `lib.js`). What stands far back gets `far`: a purple veil of 5 to 40%. The room's light and dark lie over everything alike; a broken lamp takes its light away.

**Shapes.** Plump, slightly too big for the room, two or three simple forms and one detail that makes it itself. Side view; cases, crates, trunk and drawer in three-quarter view to give depth. Every thing has a silhouette of its own; the four of a family share it and differ in pattern as well as in colour (dots, stripes, checks, stars), so that they can be told apart without colour.

**Rules of the clutter.**
- Nothing in it may have the title of a thing to find: no umbrella, hat, scarf, bear, mitten or cup, and none of the singles. Socks, teapots, jugs, a violin case and boots are fair: they mislead, but nobody would call them that.
- Overlap, do not line up: a back row, a front row, something leaning. Heights change from one to the next.
- What can be opened has the same brass handle. What can be repaired has boards or a crack.
- Hide by standing behind something, by far shade or beside its look-alike. Never by making a thing small.

**Icons.** 256 pixels, one glossy form, thick dark outline in its own colour, soft shadow below, as in `Assets/UI/Icons`.

**Next scenes.** Keep `kit.js`, `finds.js` and the light; change the wall, the big pieces and one leading colour (carriage: teal and wood, luggage room: blue and plum).
