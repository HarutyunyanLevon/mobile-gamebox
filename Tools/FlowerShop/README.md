The scripts that made the flower shop's pictures and sounds (`Assets/Games/Merge/Art`, `Assets/Games/Merge/Sounds`).

```
npm install
node draw.js flowers.js items.js board.js     # items, icons, people -> out/
mkdir -p out/shop && node shop.js             # shop parts -> out/shop/
node boardpic.js out/board.png                # the board's frame
python sounds.py <folder>                     # sounds
node sheet.js sheet.png 8 out/flower_*.png    # contact sheet, to look at
```

`out/icon_x.png` and `out/person_x.png` are `Icons/x.png` and `People/x.png` in the project. Copy a changed file over the old one, never its `.meta`.
