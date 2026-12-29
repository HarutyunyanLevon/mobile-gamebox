The scripts that draw the tile game's pictures: a first look, not in the project yet.

```
npm install
npm run all             # everything into out/, about 10 seconds
node draw.js [out]      # tiles/*.png (256 px) and sheet.png: 90 px, phone, dimmed, grey, each quarter covered
node mock.js [out]      # mock.png (1080x2340) and mock_small.png (360 wide): one screen to judge them on
```

- `tiles.js`: the block (`body`), the 12 pictures (`all`) and the dimming. A new kind is one more entry in `all`, drawn around (0,0).
- Tiles side by side stand 226 of 256 units apart (`STEP`); the middle of the block is at (128, 119). The rest is shadow.
- `COVERED` in `tiles.js` is the colour for `TilesLookAsset.Covered`.
- A tile that touches its border stops `draw.js`; a pile with a floating tile, too few free ones or a kind that does not come in threes stops `mock.js`.
