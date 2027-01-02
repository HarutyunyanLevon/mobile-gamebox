The scripts that draw the UI themes Post office, Garden and Arcade (Candy's pictures were made before and are only read here).

```
npm install
npm run all        # pictures into out/, pictures.json, colours.md, and out/mock: each theme as the Settings window, full and half size
python Tools/Themes/sounds.py   # from the project's root: the clicks, into out/Sounds
```

`out/` is not in git and the app does not read it. Copy what changed over the files of the same name: `out/<theme>/*.png` to `Assets/UI/Themes/Art/<theme>/`, `out/Icons` to `Assets/UI/Themes/Art/Icons`, `out/Sounds` to `Assets/UI/Themes/Sounds`. Keep the `.meta` files; for a new size or border take the numbers of `pictures.json`. The colours go into `Assets/UI/Themes/<theme>.asset` by hand.

- `themes.js`: every colour. Change one there and run again; `colours.js` stops if a text has too little contrast.
- `draw.js`: the pictures. It stops if a picture is cut at its border, or if the part that stretches or repeats has a seam. `pictures.json` says border, pixels per unit and type for the importer.
- `paint.js`: lays a 9-slice out like Unity's Image, so the mock shows what the app shows. `<theme>_sizes.png` has the smallest and largest sizes used in the app.
- 1 px = 1 canvas unit. The shape starts 32 px inside the picture, for a "Back" that is 64 larger than its button, as in Candy.
- The stamp edge repeats every 20 units: give windows sizes in steps of 20, or the last tooth is cut in half.
- `out/Icons`: white versions for the role Icon, in the same box as the icon of that name in `Assets/UI/Icons`, `flag` of the tile game and `zoom` of the hidden object game.
