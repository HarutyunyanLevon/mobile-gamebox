The scripts that made the flower shop's pictures and sounds (`Assets/Games/Merge/Art`, `Assets/Games/Merge/Sounds`).

```
npm install
npm run all                                   # everything below, into out/

node draw.js flowers.js items.js board.js     # items, icons, people -> out/
node shop.js                                  # shop parts, street, rects.json -> out/shop/; shop.png to look at
node boardpic.js out/board.png                # the board's frame
python sounds.py out/sounds                   # sounds
node sheet.js sheet.png 8 out/flower_*.png    # contact sheet, to look at
```

`out/shop/rects.json` holds x, y, width and height of each part on the shop's 1024 square, y down. In the scene a part's middle is at (x + width/2 - 512, 512 - y - height/2) from the middle of `Picture`. A part that touches the edge of its picture stops the script. `street.png` stands behind all of them: 1536x1024 at (0, -226).

`out/icon_x.png` and `out/person_x.png` are `Icons/x.png` and `People/x.png` in the project. Copy a changed file over the old one, never its `.meta`.
