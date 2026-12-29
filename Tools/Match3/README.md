The scripts that made the match-3 bonuses without a colour, the colour ball and some effects (`Assets/Games/Match3/Art`).

```
npm install
npm run all             # everything into out/, and out/mock.png and out/mock_small.png: a full board to judge it on
npm run install-art     # the same, and copies the pictures into the project (never a .meta)
```

- `bonuses.js`: rockets, bomb, butterfly, colour ball. `x_light` is what lights up on `x`, drawn additively over it.
- `effects.js`: `noise` (tiles, every grey equally often, so a dissolve runs evenly), `smoke`, `spark`, `shard`.
- `icon.js`: the icon on the hub, `Assets/UI/Icons/candy.png`, from three gems of the game.
- `rocket_half` points right. Its middle (without the flame) is the middle of the picture. In a whole rocket the halves sit 42 of 204 units from the middle of the cell, the left one turned by 180 degrees.
- A picture that touches its border stops `draw.js`.
