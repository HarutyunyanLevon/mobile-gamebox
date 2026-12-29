The scripts that draw all pictures of the tile game.

```
npm install
npm run all             # about 15 seconds
node draw.js            # every picture with its .meta into Assets/Games/Tiles/Art, two atlases, Assets/UI/Icons/tiles.png
node sheet.js [out]     # the 30 stamps: phone size, black shape, three depths, grey, red and green blind, each half covered
node mock.js [out]      # level on three screens, route and album from the files in Assets; *_360.png is phone size
```

- `tiles.js`: the block (`body`), the 30 stamps (`all`), their order (`pages`) and the colours by depth (`DEPTH`). `pieces.js`: everything else on the level screen, and the icons. `town.js`: route and album.
- A picture is `[width, height, draw, pivot]`. One more entry in a table is one more file.
- Stamps side by side stand 226 of 256 pixels apart (`STEP`); the pivot (128, 119) is the middle of the block. Blockers have the same frame and pivot.
- Guids come from the path, so they stay the same. `draw.js` stops if a picture is cut at its border, a guid is there twice or an atlas needs a second page of 2048.
- The street pieces fit only if every second one is mirrored. Places of stops and houses: `STOPS` and `HOUSES` in `town.js`.
- `mock.js` shows a wrong level on purpose: its faces are random and it cannot be won.
