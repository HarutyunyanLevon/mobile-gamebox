# Art direction

The look of the whole app. What only one game has stands in `games/<game>.md`.

**Must be:** crisp, playful, tangible (you see what can be pressed). **Must not be:** flat grey, photo-like, covered in detail that no phone shows.

## What never changes, whatever the theme

- **Things:** coins, hearts, energy, boosters, trophies, people, the games' icons. Glossy, a thick outline in a dark shade of their own colour, light from above, a soft shadow below.
- **The games' own worlds:** boards, pieces, scenes, backgrounds, maps, albums. Text straight on them stays white, c8f0ff and ffe278.
- **Layout:** every theme's panel, tile, button and bar has the same size and the same place for its words.
- **Meaning:** the main button is the strongest colour on the screen and has a darker lower edge; the second button is a tile; numbers stand in a dark groove; chosen or ready is a bright ring; on is a tick, never colour alone.
- **Numbers over pictures:** light letters with a dark outline.
- **Shared limits:** small text 4.5:1, large text 3:1. Nothing smaller than 34 units on the 1080 wide canvas.

## The four themes

| | Candy (default) | Post office | Garden | Arcade |
|---|---|---|---|---|
| Idea | a sweet shop at night | a counter with stamps and airmail | a sunny bed of leaves | a machine in a dark hall |
| Back | 7a308c to 2c1c60 | c9a678 to 97704a, a postmark, an envelope's flap | a9e3d0 to 5fb58a, hills and leaves | 101a3a to 06080f, a grid and a pink horizon |
| Panel | dark violet, thin lilac line | cream paper with a stamp's teeth and a printed frame | white, thick green rim, a sprig at two corners | near-black navy, glowing cyan line, two corners cut off |
| Main button | pink, glossy | red label with a printed line | brick red pill, lit rim | yellow block with corner marks |
| Chosen | white ring, pink glow | airmail stripes | sunflower ring | pink glow, white corner marks |
| Tick | green disc | green seal with teeth | white flower, a leaf as the tick | magenta plate with cut corners |
| Bar | blue | brass | lime | a row of cyan lamps |
| Shapes | round | nearly square, printed double lines | as round as the height allows | square, corners marked top left and bottom right |
| Light | gloss and glow | none: paper, a soft brown shadow | soft sun from above, green shadow | only what glows; no shadows |
| Words | Poppins Bold | Zilla Slab Bold | Nunito ExtraBold | Chakra Petch Bold |

The fonts are in `Assets/UI/Fonts`, each with its licence (OFL), from github.com/google/fonts. What a game draws on its own pictures and boards stays Poppins in all themes. Every colour for text and pictures: `Tools/Themes/colours.md`, made from `Tools/Themes/themes.js`.

## Icons

- **One colour, tinted by the role Icon:** `close`, `home`, `settings` (`Assets/UI/Icons`), `flag` (tile game), `zoom` (hidden object game), and the pause bars (`white.png`). The new themes use white versions (`Assets/UI/Themes/Art/Icons`); Candy keeps its own pictures, untinted.
- **Never tinted:** everything else. `undo` and `shuffle` are boosters, `quests`, `inventory` and `book` are things. `arrow` of the hidden object game is white already and lies on the scene. The arrows of the album are text.

## Making pictures

- Drawn by code, scripts in `Tools/`, one command, the same bytes each time.
- 100 pixels per unit, bilinear, borders as small as they stay sharp. A whole theme stays under 0.5 megapixel.
- A new theme brings one idea from its world into each of: the panel's edge, the ring of "chosen", the tick. Only other colours is not a theme.
- Judge it in `Tools/Themes/out/mock`: full size, half size, and the smallest sizes of each picture.
