# Colours of the themes

Made by `node colours.js` from `themes.js`; don't edit by hand. In brackets: contrast against the ground, or against the outline.

Candy keeps every value the prefabs have today, so it is not listed.

## Text

| TextRole | Post | Garden | Arcade |
|---|---|---|---|
| Title | 8e2434 on fbf1da (7.6) | 1f7a4a on ffffff (5.3) | 2ee6e6 on 0b1124 (12.1) |
| Body | 3d2a1e on fbf1da (12.1) | 1f4a35 on ffffff (10.1) | d9f7ff on 0b1124 (16.7) |
| Soft | 765337 on fbf1da (6.1) | 4a7560 on ffffff (5.2) | 8fb4d6 on 0b1124 (8.6) |
| Tile | 3d2a1e on efdcb5 (10.1) | 1f4a35 on e5f6e4 (8.9) | d9f7ff on 16213f (14.1) |
| TileSoft | 6b4a30 on efdcb5 (5.9) | 3f6b55 on e5f6e4 (5.4) | 9dbfe0 on 16213f (8.3) |
| TileTitle | 8e2434 on efdcb5 (6.4) | 1f7a4a on e5f6e4 (4.7) | 2ee6e6 on 16213f (10.3) |
| Button | ffffff on b8303f (5.9) | ffffff on c8452f (4.8) | 10131f on f0e545 (14.1) |
| Groove | fff3dc on 5a4030 (8.6) | ffffff on 2c6a4c (6.4) | 2ee6e6 on 03050c (13.2) |
| GrooveSoft | e3c9a0 on 5a4030 (5.9) | c4ecd0 on 2c6a4c (5.0) | 7fa6c9 on 03050c (8.0) |
| Outlined | ffffff, outline 3d2a1e (13.6) | ffffff, outline 1f4a35 (10.1) | ffffff, outline 06080f (20.0) |
| OutlinedAccent | ffd97a, outline 3d2a1e (10.0) | ffe27a, outline 1f4a35 (7.9) | f0e545, outline 06080f (15.2) |
| Art | ffffff on 3d1f54 (13.8) | ffffff on 3d1f54 (13.8) | ffffff on 3d1f54 (13.8) |
| ArtSoft | c8f0ff on 3d1f54 (11.4) | c8f0ff on 3d1f54 (11.4) | c8f0ff on 3d1f54 (11.4) |
| ArtTitle | ffe278 on 3d1f54 (10.8) | ffe278 on 3d1f54 (10.8) | ffe278 on 3d1f54 (10.8) |
| Toast | 3d2a1e on fffaec (13.0) | 1f4a35 on fff8d9 (9.4) | ffffff on 3a1244 (15.6) |
| HubTitle | fff3dc, outline 7f1b2a (9.1) | ffffff, outline 1f7a4a (5.3) | 2ee6e6, outline 06080f (12.9) |

- Art, ArtSoft and ArtTitle stand on pictures that stay the same, so they stay Candy's in all themes. They are also right on Strip and on Curtain.
- Text on a button is always Button, also on a price; text on TileOn is always Toast.
- Every theme has its own font and materials of it in `Assets/UI/Themes/Materials` (the outline's colour above, width 0.24 as in Poppins Outline; HubTitle 0.28 as in Poppins Title).

## Pictures

Panel, Tile, TileOn, Button, Groove, Fill, FillHurry, Check, Backdrop: tint ffffffff, the colour is in the picture. These have no picture of their own (white.png, light.png) or are tinted:

| PictureRole | Post | Garden | Arcade |
|---|---|---|---|
| Shade | 2a1a10a0 | 0e3a2890 | 000000a8 |
| Curtain | 3d2a1eff | 1f4a35ff | 06080fff |
| Strip | 4a3325ff | 1f4a35ff | 0b1124ff |
| StripEdge | b98d5cff | 8fd19aff | 2ee6e6ff |
| Badge | b8303fff | c8452fff | d0319aff |
| Icon | 3d2a1eff | 1f4a35ff | d9f7ffff |

## What differs from the contract

Nothing in the contract's own colours failed, so none was changed. Added: Soft, TileSoft, GrooveSoft, the bars' fills, Toast and the outlines.

Roles that came while the windows were moved over (Count, Spot, Unlit, Track and others) are only in the theme assets, `Assets/UI/Themes/`; `ThemedFilesTests` measures the contrast of every text role.
