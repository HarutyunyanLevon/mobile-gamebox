The pictures and sounds of the hidden object game "Where's My Umbrella?". The look is described in `ART.md`, the sounds in `SOUNDS.md`.

```
npm install
npm run all              # everything into out/, then the check
LIST=1 node scene.js office.js   # also prints how long each thing takes to find
node look.js in.png[,in2.png] out.png x y w h [scale]   # a crop to look at
node sheet.js            # out/finds.png and out/clutter.png, all drawings side by side
```

- `out/office/`: `scene.json`, one PNG per layer, `cards/` (192 px), `view/` (each arrangement at half size, closed and with everything open and repaired)
- `out/ui/`: the dog, the HUD's pictures, the hub's icon, the scene cards

`finds.js` has the things to find, `clutter.js` and `kit.js` the rest, `office.js` the room, `office-clutter.js` what always stands in it, `office-places.js` where the things are in A, B and C (`name:[x, y, size, {r, far, base, z, inside, needs}]`). `scene.js` cuts the layers and measures the things, `check.js` proves that the scene can be played. Drawings are cached in `out/.cache`; the result does not depend on it.
