// node mock.js [folder]   every theme as the Settings window on the hub, 1080x1920, and at half size. Words in Poppins until the themes' own fonts are there.
const fs = require('fs'), path = require('path'), { canvas, svg, read, png, draw, half } = require('./paint.js'), { theme, candy, back, icons } = require('./draw.js');
const OUT = process.argv[2] || path.join(__dirname, 'out/mock'), ICONS = path.join(__dirname, '../../Assets/UI/Icons'); fs.mkdirSync(OUT, { recursive: true });
const white = icons(), pic = n => read(`${ICONS}/${n}.png`), fixed = Object.fromEntries(['coin', 'heart', 'inventory', 'quests', 'close', 'home', 'settings'].map(n => [n, pic(n)])), all = [candy(), ...['Post', 'Garden', 'Arcade'].map(theme)];
const shots = all.map(t => read(path.join(__dirname, 'out', t.name, 'preview.png')));
for (const t of all) {
  const p = canvas(1080, 1920), words = []; draw(p, t.backdrop, [0, 0, 1080, 1920]);
  const say = (s, x, y, size, role, a = 'middle') => { const [c, , line] = t.text[role]; words.push(`<text x="${x}" y="${y + size * .35}" font-family="Poppins" font-weight="700" font-size="${size}" text-anchor="${a}" fill="#${c}" ${line ? `stroke="#${line}" stroke-width="${size * .2}" stroke-linejoin="round" paint-order="stroke"` : ''}>${s}</text>`); };
  const ico = (n, x, y, s) => t.icons ? draw(p, white[n], [x, y, s, s], { tint: t.tints.Icon }) : draw(p, fixed[n], [x, y, s, s]);
  const put = (n, ...r) => back(t, n, p, r);
  put('groove', 70, 60, 250, 84); draw(p, fixed.heart, [30, 46, 110, 110]); say('5', 180, 102, 50, 'Groove'); say('12:04', 255, 102, 34, 'GrooveSoft');
  put('groove', 770, 60, 270, 84); draw(p, fixed.coin, [720, 50, 104, 104]); say('200', 930, 102, 50, 'Groove');
  say('Mobile Gamebox', 540, 235, 110, 'HubTitle');
  put('panel', 130, 340, 820, 1180); say('Settings', 540, 425, 72, 'Title'); put('tile', 826, 360, 104, 104); ico('close', 837, 371, 82);
  ['Sound', 'Vibration', 'Reduce motion'].forEach((s, i) => { const y = 510 + i * 124; say(s, 200, y + 52, 54, 'Body', 'start'); put('groove', 740, y, 130, 104); if (i < 2) put('check', 753, y, 104, 104); });
  say('Theme', 200, 905, 40, 'Soft', 'start');
  shots.forEach((s, i) => { if (all[i] === t) put('tile_on', 179 + i * 182, 939, 176, 176); draw(p, s, [197 + i * 182, 957, 140, 140]); });
  put('tile', 180, 1150, 720, 150); say('Win 5 levels', 210, 1188, 44, 'Tile', 'start'); put('groove', 210, 1230, 400, 48); put('fill', 216, 1236, 250, 36); say('3 / 5', 410, 1254, 34, 'Outlined'); say('Daily', 760, 1225, 36, 'TileSoft');
  put('tile', 190, 1345, 340, 130); say('Leave', 360, 1410, 52, 'Tile'); put('button', 550, 1345, 340, 130); say('Go on', 720, 1410, 52, 'Button');
  put('tile_on', 110, 1590, 860, 120); say('New quest', 540, 1650, 42, 'Toast');
  put('tile', 220, 1750, 150, 150); ico('home', 236, 1766, 118); put('tile', 390, 1750, 150, 150); ico('settings', 406, 1766, 118); put('tile', 560, 1750, 150, 150); draw(p, fixed.inventory, [576, 1766, 118, 118]);
  put('groove', 740, 1800, 300, 40); put('fill_hurry', 746, 1806, 120, 28);
  draw(p, svg(1080, 1920, words.join('')), [0, 0, 1080, 1920]);
  fs.writeFileSync(`${OUT}/${t.name}.png`, png(p)); fs.writeFileSync(`${OUT}/${t.name}_half.png`, png(half(p)));
  // the smallest and the largest of each picture, as they are in the app
  const q = canvas(1080, 1500), at = (n, x, y, w, h, grow) => draw(q, t.art[n], [x - grow, y - grow, w + 2 * grow, h + 2 * grow], t.how[n]); draw(q, t.backdrop, [0, 0, 1080, 1500]);
  at('panel', 70, 50, 940, 170, 32); at('button', 110, 90, 220, 92, 32); at('button', 360, 85, 270, 100, 32); at('button', 660, 72, 300, 130, 32);
  at('panel', 70, 260, 700, 330, 32); at('button', 110, 300, 620, 190, 32); at('tile', 800, 260, 104, 104, 32); at('tile', 920, 260, 108, 108, 32); at('tile_on', 800, 400, 150, 70, 32); at('tile_on', 800, 500, 190, 190, 32);
  at('tile', 70, 640, 450, 450, 32); at('groove', 120, 980, 280, 64, 32); at('groove', 560, 720, 480, 48, 32); [6, 40, 133, 300].forEach((w, i) => { at('groove', 560, 790 + i * 60, 480, 40, 32); at(i % 2 ? 'fill' : 'fill_hurry', 566, 796 + i * 60, w, 28, 32); });
  at('groove', 560, 1040, 330, 34, 12); at('fill', 564, 1044, 200, 26, 20); at('tile_on', 70, 1130, 336, 222, 32); at('tile_on', 440, 1130, 600, 120, 32); at('check', 440, 1280, 46, 46, 0); at('check', 520, 1270, 130, 130, 0); at('groove', 700, 1290, 280, 116, 32);
  fs.writeFileSync(`${OUT}/${t.name}_sizes.png`, png(q));
}
