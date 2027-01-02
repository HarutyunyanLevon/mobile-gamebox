// Checks the contrast of every text and writes colours.md. Small text needs 4.5, large text (Title, HubTitle, Outlined) 3.
const fs = require('fs'), themes = require('./themes.js');
const light = h => [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16) / 255).map(v => v <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4).reduce((s, v, i) => s + v * [.2126, .7152, .0722][i], 0);
const contrast = (a, b) => { const [x, y] = [light(a), light(b)].sort((p, q) => q - p); return (x + .05) / (y + .05); };
const LARGE = ['Title', 'HubTitle', 'Outlined', 'OutlinedAccent'], names = Object.keys(themes), rows = [], low = [];
for (const role of Object.keys(themes.Post.text)) rows.push(`| ${role} | ` + names.map(n => { const { c, text } = themes[n], [col, on, line] = text[role], v = contrast(col, line || c[on]);
  if (v < (LARGE.includes(role) ? 3 : 4.5)) low.push(`${n} ${role} ${v.toFixed(2)}`); return line ? `${col}, outline ${line} (${v.toFixed(1)})` : `${col} on ${c[on]} (${v.toFixed(1)})`; }).join(' | ') + ' |');
for (const n of names) for (const [a, b, min, what] of [['panel', 'tile', 1.1, 'tile on panel'], ['groove', 'fill', 3, 'bar fill'], ['groove', 'hurry', 3, 'hurry fill'], ['tile', 'ink', 4.5, 'icon'], ['strip', 'art', 0, '']]) { const { c } = themes[n], v = contrast(c[a], c[b]); if (v < min) low.push(`${n} ${what} ${v.toFixed(2)}`); }
for (const n of names) for (const r of ['Art', 'ArtSoft', 'ArtTitle']) for (const g of ['strip', 'curtain']) { const v = contrast(themes[n].text[r][0], themes[n].c[g]); if (v < 4.5) low.push(`${n} ${r} on ${g} ${v.toFixed(2)}`); }
if (low.length) throw Error('Too little contrast: ' + low.join('; '));
const sprites = 'Panel, Tile, TileOn, Button, Groove, Fill, FillHurry, Check, Backdrop';
fs.writeFileSync(`${__dirname}/colours.md`, `# Colours of the themes

Made by \`node colours.js\` from \`themes.js\`; don't edit by hand. In brackets: contrast against the ground, or against the outline.

Candy keeps every value the prefabs have today, so it is not listed.

## Text

| TextRole | ${names.join(' | ')} |
|---|${names.map(() => '---|').join('')}
${rows.join('\n')}

- Art, ArtSoft and ArtTitle stand on pictures that stay the same, so they stay Candy's in all themes. They are also right on Strip and on Curtain.
- Text on a button is always Button, also on a price; text on TileOn is always Toast.
- Outlined needs a font material per theme (the outline's colour above, width 0.24 as in Poppins Outline; HubTitle 0.28 as in Poppins Title).

## Pictures

${sprites}: tint ffffffff, the colour is in the picture. These have no picture of their own (white.png, light.png) or are tinted:

| PictureRole | ${names.join(' | ')} |
|---|${names.map(() => '---|').join('')}
${Object.keys(themes.Post.tints).map(r => `| ${r} | ${names.map(n => themes[n].tints[r]).join(' | ')} |`).join('\n')}

## What differs from the contract

Nothing in the contract's own colours failed, so none was changed. Added: Soft, TileSoft, GrooveSoft, the bars' fills, Toast and the outlines.
`);
console.log('contrast ok');
