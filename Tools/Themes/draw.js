// Draws the pictures of the themes into out/ and writes pictures.json. 1 px = 1 canvas unit (100 pixels per unit).
// The visible shape starts 32 px inside every picture that sits under a "Back" with size delta 64, like Candy's: layouts stay where they are.
const fs = require('fs'), path = require('path'), { canvas, svg, read, png, draw, half } = require('./paint.js'), themes = require('./themes.js');
const OUT = path.join(__dirname, 'out'), I = 32;

// ---- shapes
const rect = (x, y, w, h, r, fill, e = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="#${fill}" ${e}/>`;
const ring = (x, y, w, h, r, c, t, e = '') => `<rect x="${x + t / 2}" y="${y + t / 2}" width="${w - t}" height="${h - t}" rx="${Math.max(0, r - t / 2)}" fill="none" stroke="#${c}" stroke-width="${t}" ${e}/>`; // a line inside the edge
const way = (d, c, t, e = '') => `<path d="${d}" fill="none" stroke="#${c}" stroke-width="${t}" stroke-linecap="round" stroke-linejoin="round" ${e}/>`;
const filter = (id, w, h, inner) => `<filter id="${id}" filterUnits="userSpaceOnUse" x="0" y="0" width="${w}" height="${h}" color-interpolation-filters="sRGB">${inner}</filter>`;
const shadow = (w, h, c, dy, sd, a) => filter('shadow', w, h, `<feDropShadow dx="0" dy="${dy}" stdDeviation="${sd}" flood-color="#${c}" flood-opacity="${a}"/>`);
const blur = (id, w, h, sd) => filter(id, w, h, `<feGaussianBlur stdDeviation="${sd}"/>`);
// A leaf from (0,0) to the right, `l` long
const leaf = (x, y, l, turn, c, vein) => `<g transform="translate(${x} ${y}) rotate(${turn}) scale(${l / 40})"><path d="M0 0C8 -17 28 -17 40 0C28 13 8 13 0 0Z" fill="#${c}"/><path d="M4 0H30" stroke="#${vein}" stroke-width="3" stroke-linecap="round"/></g>`;
// A sheet of stamps: bites every 20 px. Window sizes in steps of 20 end on a whole tooth.
function perforated(x, y, w, h, r = 6, step = 20) {
  let d = `M${x} ${y}`; const a = `A${r} ${r} 0 0 0 `;
  for (let p = step / 2; p < w; p += step) d += `H${x + p - r}${a}${x + p + r} ${y}`; d += `H${x + w}`;
  for (let p = step / 2; p < h; p += step) d += `V${y + p - r}${a}${x + w} ${y + p + r}`; d += `V${y + h}`;
  for (let p = step / 2; p < w; p += step) d += `H${x + w - p + r}${a}${x + w - p - r} ${y + h}`; d += `H${x}`;
  for (let p = step / 2; p < h; p += step) d += `V${y + h - p + r}${a}${x} ${y + h - p - r}`; return d + 'Z';
}
const cut = (x, y, w, h, k) => `M${x + k} ${y}H${x + w}V${y + h - k}L${x + w - k} ${y + h}H${x}V${y + k}Z`; // top left and bottom right are cut off
const corners = (x, y, w, h, l, c, t) => way(`M${x} ${y + l}V${y}H${x + l}M${x + w} ${y + h - l}V${y + h}H${x + w - l}`, c, t).replace('round', 'square');

// ---- pictures. [width, height, border L B R T, type, body]
const slice = (border, [mw, mh], body, type = 'sliced') => { const [L, B, R, T] = [border].flat().length > 1 ? border : [border, border, border, border], W = L + R + mw, H = T + B + mh; return { W, H, border: [L, B, R, T], type, body: body(W, H, W - 2 * I, H - 2 * I) }; };

const Post = c => ({
  panel: slice(52, [160, 160], (W, H, w, h) => { const d = perforated(I, I, w, h);
    return `<defs>${shadow(W, H, c.shadow, 7, 6, .42)}<clipPath id="in"><path d="${d}"/></clipPath></defs><path d="${d}" fill="#${c.panel}" filter="url(#shadow)"/>`
      + `<path d="${d}" fill="none" stroke="#${c.line}" stroke-width="3" clip-path="url(#in)"/>` + ring(I + 13, I + 13, w - 26, h - 26, 2, c.line, 6); }, 'tiled'),
  tile: slice(54, [8, 8], (W, H, w, h) => `<defs>${shadow(W, H, c.shadow, 4, 3.5, .38)}</defs>` + rect(I, I, w, h, 18, c.tile, 'filter="url(#shadow)"') + ring(I, I, w, h, 18, c.edge, 5) + ring(I + 9, I + 9, w - 18, h - 18, 10, c.edge, 2)),
  // the edge of an airmail envelope
  tile_on: slice(60, [80, 80], (W, H, w, h) => `<defs>${filter('glow', W, H, `<feGaussianBlur stdDeviation="7"/>`)}<pattern id="air" width="40" height="40" patternUnits="userSpaceOnUse"><rect width="40" height="40" fill="#${c.on}"/>`
      + [[0, c.main], [20, c.blue]].map(([p, q]) => [-40, 0, 40].map(s => `<path d="M${p + s} 0h11l-40 40h-11Z" fill="#${q}"/>`).join('')).join('') + `</pattern></defs>`
      + rect(I - 3, I - 3, w + 6, h + 6, 20, 'ffe2a0', 'filter="url(#glow)"') + rect(I, I, w, h, 18, c.ink) + `<rect x="${I + 2.5}" y="${I + 2.5}" width="${w - 5}" height="${h - 5}" rx="15.5" fill="url(#air)"/>` + rect(I + 15, I + 15, w - 30, h - 30, 7, c.on), 'tiled'),
  button: slice([60, 72, 60, 60], [8, 8], (W, H, w, h) => `<defs>${shadow(W, H, c.shadow, 6, 5, .42)}</defs>` + rect(I, I, w, h, 24, c.mainEdge, 'filter="url(#shadow)"') + rect(I, I, w, h - 12, 24, c.main) + ring(I + 8, I + 8, w - 16, h - 28, 17, 'ffd9c0', 2.5, 'opacity=".55"')),
  groove: slice(52, [8, 8], (W, H, w, h) => rect(I, I, w, h, 18, c.edge) + rect(I + 3, I + 3, w - 6, h - 6, 15, c.grooveDark) + rect(I + 3, I + 8, w - 6, h - 11, 12, c.groove)),
  ...fills(c, 42, (W, H, w, h, q) => rect(I, I, w, h, 8, q) + rect(I, I, w, 6, 3, 'ffffff', 'opacity=".38"') + rect(I + 1, I + h - 5, w - 2, 4, 2, c.shadow, 'opacity=".22"')),
  check: seal(c, `<path d="${Array.from({ length: 48 }, (_, k) => { const a = (k - .5) * Math.PI / 24, r = k % 2 ? 56 : 62; return `${k ? 'L' : 'M'}${(68 + r * Math.cos(a)).toFixed(2)} ${(68 + r * Math.sin(a)).toFixed(2)}`; }).join('')}Z" fill="#${c.panel}" stroke="#${c.panel}" stroke-width="2" stroke-linejoin="round" filter="url(#shadow)"/><circle cx="68" cy="68" r="51" fill="#${c.good}"/><circle cx="68" cy="68" r="44" fill="none" stroke="#${c.panel}" stroke-width="2.5" opacity=".75"/>` + way('M45 70L61 86L92 52', c.panel, 13)),
});

const Garden = c => ({
  panel: slice(128, [8, 8], (W, H, w, h) => { const sprig = `${way(`M${I + 8} ${I + 84}C${I + 10} ${I + 44} ${I + 44} ${I + 10} ${I + 84} ${I + 8}`, '5fae6c', 5)}` + leaf(I + 12, I + 64, 34, 20, '5fae6c', 'c9efc0') + leaf(I + 27, I + 36, 40, 45, '7cc47f', 'd8f5d0') + leaf(I + 62, I + 13, 34, 70, '5fae6c', 'c9efc0') + leaf(I + 15, I + 56, 30, -112, '7cc47f', 'd8f5d0') + leaf(I + 54, I + 16, 30, -158, '7cc47f', 'd8f5d0');
    return `<defs>${shadow(W, H, c.shadow, 8, 7, .32)}</defs>` + rect(I, I, w, h, 96, c.panel, 'filter="url(#shadow)"') + ring(I, I, w, h, 96, c.line, 18) + sprig + `<g transform="rotate(180 ${W / 2} ${H / 2})">${sprig}</g>`; }),
  tile: slice(84, [8, 8], (W, H, w, h) => `<defs>${shadow(W, H, c.shadow, 4, 4, .28)}</defs>` + rect(I, I, w, h, 50, c.edge, 'filter="url(#shadow)"') + rect(I + 6, I + 6, w - 12, h - 15, 44, c.tile)),
  tile_on: slice(84, [8, 8], (W, H, w, h) => `<defs>${blur('glow', W, H, 7)}</defs>` + rect(I - 4, I - 4, w + 8, h + 8, 54, 'ffe57a', 'filter="url(#glow)"') + rect(I, I, w, h, 50, c.sun) + rect(I + 11, I + 11, w - 22, h - 25, 39, c.on)),
  button: slice([84, 94, 84, 82], [8, 8], (W, H, w, h) => `<defs>${shadow(W, H, c.shadow, 7, 6, .34)}<linearGradient id="rim" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity=".55"/><stop offset=".4" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>` + rect(I, I, w, h, 52, c.mainEdge, 'filter="url(#shadow)"') + rect(I, I, w, h - 12, 52, c.main) + `<rect x="${I + 7}" y="${I + 7}" width="${w - 14}" height="${h - 26}" rx="45" fill="none" stroke="url(#rim)" stroke-width="5"/>`),
  groove: slice(58, [8, 8], (W, H, w, h) => rect(I, I, w, h, 26, c.line) + rect(I + 4, I + 4, w - 8, h - 8, 22, c.grooveDark) + rect(I + 4, I + 10, w - 8, h - 14, 16, c.groove)),
  ...fills(c, 46, (W, H, w, h, q) => rect(I, I, w, h, 14, q) + rect(I + 10, I + 5, w - 20, 6, 3, 'ffffff', 'opacity=".5"')),
  // a flower with a leaf for a tick
  check: seal(c, `<g filter="url(#shadow)">${Array.from({ length: 8 }, (_, k) => `<circle cx="${(68 + 41 * Math.cos(k * Math.PI / 4)).toFixed(2)}" cy="${(68 + 41 * Math.sin(k * Math.PI / 4)).toFixed(2)}" r="21" fill="#ffffff"/>`).join('')}</g><circle cx="68" cy="68" r="47" fill="#${c.good}"/>` + way('M44 68L60 86', 'ffffff', 12) + `<path d="M55 90C54 64 72 44 98 41C100 66 84 88 58 92Z" fill="#ffffff"/>`),
});

const Arcade = c => ({
  panel: slice(116, [8, 8], (W, H, w, h) => { const d = cut(I, I, w, h, 66), e = cut(I + 3, I + 3, w - 6, h - 6, 64.24);
    return `<defs>${blur('in', W, H, 20)}${blur('out', W, H, 6)}<clipPath id="shape"><path d="${d}"/></clipPath></defs>` + `<path d="${d}" fill="#${c.line}" opacity=".4" filter="url(#out)"/><path d="${d}" fill="#${c.panel}"/>`
      + `<g clip-path="url(#shape)"><path d="${d}" fill="none" stroke="#${c.line}" stroke-width="44" opacity=".34" filter="url(#in)"/></g>` + `<path d="${e}" fill="none" stroke="#${c.line}" stroke-width="6" stroke-linejoin="miter"/>`
      + way(`M${I + 4} ${I + 42}L${I + 42} ${I + 4}M${W - I - 4} ${H - I - 42}L${W - I - 42} ${H - I - 4}`, c.good, 7).replace('round', 'butt'); }),
  tile: slice(56, [8, 8], (W, H, w, h) => rect(I, I, w, h, 9, c.edge) + rect(I + 4, I + 4, w - 8, h - 8, 6, c.tile) + corners(I + 2, I + 2, w - 4, h - 4, 18, c.line, 4)),
  tile_on: slice(64, [8, 8], (W, H, w, h) => `<defs>${blur('glow', W, H, 7)}${blur('in', W, H, 7)}<clipPath id="shape"><rect x="${I}" y="${I}" width="${w}" height="${h}" rx="9"/></clipPath></defs>` + rect(I - 3, I - 3, w + 6, h + 6, 12, c.pink, 'filter="url(#glow)" opacity=".85"') + rect(I, I, w, h, 9, c.on)
    + `<g clip-path="url(#shape)">${ring(I, I, w, h, 9, c.pink, 10, 'filter="url(#in)" opacity=".7"')}</g>` + ring(I, I, w, h, 9, c.pink, 7) + corners(I + 3.5, I + 3.5, w - 7, h - 7, 20, 'ffffff', 7)),
  button: slice([60, 70, 60, 60], [8, 8], (W, H, w, h) => `<defs>${blur('glow', W, H, 7)}</defs>` + rect(I, I, w, h, 9, c.main, 'filter="url(#glow)" opacity=".45"') + rect(I, I, w, h, 9, c.mainEdge) + rect(I, I, w, h - 12, 9, c.main) + corners(I + 10, I + 10, w - 20, h - 32, 13, '10131f', 4)),
  groove: slice(48, [8, 8], (W, H, w, h) => rect(I, I, w, h, 7, '1b7f8c') + rect(I + 3, I + 3, w - 6, h - 6, 4, c.groove)),
  // a row of lamps: 12 on, 4 off, repeated and never stretched
  ...fills(c, [48, 42, 44, 42], (W, H, w, h, q) => `<defs>${blur('glow', W, H, 5)}</defs>` + rect(I, I, w, h, 3, q, 'filter="url(#glow)" opacity=".5"') + Array.from({ length: (w + 4) / 16 }, (_, k) => rect(I + k * 16, I, 12, h, 2, q) + rect(I + k * 16, I, 12, 5, 2, 'ffffff', 'opacity=".55"')).join(''), [64, 8], 'tiled'),
  check: seal(c, `<defs>${blur('glow', 136, 136, 2)}</defs><path d="${cut(7, 7, 122, 122, 26)}" fill="#${c.good}" filter="url(#glow)" opacity=".8"/><path d="${cut(8, 8, 120, 120, 26)}" fill="#${c.good}"/><path d="${cut(13, 13, 110, 110, 24)}" fill="none" stroke="#ffb3e4" stroke-width="5"/>` + way('M42 70L60 88L96 50', 'ffffff', 14).replace(/round/, 'square').replace('round', 'miter')),
});
function fills(c, border, body, mid = [8, 8], type) { const f = q => slice(border, mid, (W, H, w, h) => body(W, H, w, h, q), type); return { fill: f(c.fill), fill_hurry: f(c.hurry) }; }
function seal(c, body) { return { W: 136, H: 136, border: [0, 0, 0, 0], type: 'simple', body: `<defs>${shadow(136, 136, c.shadow, 1, 1.5, .5)}</defs>${body}` }; }

// ---- backdrop: 270x480, the gradient counted in fractions and broken up by seeded noise of one step, so no bands show when it is stretched over the screen
const BW = 270, BH = 480;
const motif = {
  Post: () => { const m = ['6b4420', 2]; let s = `<g opacity=".22">`; for (const r of [17, 34, 37]) s += `<circle cx="222" cy="60" r="${r}" fill="none" stroke="#${m[0]}" stroke-width="${r === 34 ? 1 : 2}"/>`;
    for (let k = 0; k < 5; k++) s += way(Array.from({ length: 48 }, (_, x) => `${x ? 'L' : 'M'}${x * 4 - 8} ${(44 + k * 8 + 2.6 * Math.sin(x * .75)).toFixed(2)}`).join(''), m[0], 1.6);
    return s + '</g>' + `<path d="M0 480V352L135 430L270 352V480Z" fill="#5a3a1c" opacity=".16"/><path d="M0 352L135 430L270 352" fill="none" stroke="#fff0d0" stroke-width="2" opacity=".28"/>`; },
  Garden: () => `<g fill="#ffffff">${[[40, 50, 34, .2], [86, 22, 18, .16], [238, 96, 46, .14], [214, 30, 20, .2], [14, 140, 22, .12]].map(([x, y, r, o]) => `<circle cx="${x}" cy="${y}" r="${r}" opacity="${o}"/>`).join('')}</g>`
    + `<path d="M0 398C60 360 120 372 170 392S240 404 270 380V480H0Z" fill="#2f8f55" opacity=".3"/>` + `<g opacity=".6">${[[20, 436, 52, -80], [20, 436, 44, -124], [20, 436, 42, -36], [250, 424, 56, -98], [250, 424, 44, -54], [250, 424, 46, -142]].map(l => leaf(...l, '2a8a58', '5fb58a')).join('')}</g>` + `<path d="M0 440C50 420 90 446 150 440S230 410 270 426V480H0Z" fill="#3f9a6a"/>`,
  Arcade: () => { let s = `<defs><radialGradient id="sky" cx=".5" cy=".5" r=".5"><stop offset="0" stop-color="#d0319a" stop-opacity=".5"/><stop offset="1" stop-color="#d0319a" stop-opacity="0"/></radialGradient><linearGradient id="far" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2ee6e6" stop-opacity=".1"/><stop offset="1" stop-color="#2ee6e6" stop-opacity=".45"/></linearGradient><clipPath id="floor"><rect y="392" width="270" height="88"/></clipPath></defs><ellipse cx="135" cy="392" rx="190" ry="52" fill="url(#sky)"/><rect y="392" width="270" height="88" fill="#070b18"/><g clip-path="url(#floor)" stroke="url(#far)" stroke-width="1.4">`;
    for (let k = -9; k <= 9; k++) s += `<path d="M${135 + k * 9} 388L${135 + k * 62} 484" fill="none"/>`; s += '</g>'; [0, 5, 13, 26, 46, 74].forEach((y, k) => s += `<path d="M0 ${393 + y}H270" stroke="#2ee6e6" stroke-width="1.4" opacity="${(.5 - k * .04).toFixed(2)}"/>`);
    const r = rng(7); for (let k = 0; k < 34; k++) { const o = (.25 + r() * .5).toFixed(2); s += `<circle cx="${(r() * 268).toFixed(1)}" cy="${(r() * 340).toFixed(1)}" r="1.5" fill="#${k % 4 ? 'd9f7ff' : '2ee6e6'}" opacity="${o}"/>`; } return s; },
};
function rng(s) { return () => (s = Math.imul(s ^ s >>> 15, 2246822519) + 0x9e3779b9 | 0, ((s ^ s >>> 13) >>> 0) / 4294967296); }
function backdrop(name, c) {
  // soft, because it is shown four times as large. Drawn 8 px wider on each side: a blur fades at the edge of what it is given
  const M = 8, W2 = BW + 2 * M, H2 = BH + 2 * M, wide = svg(W2, H2, `<defs>${blur('soft', W2, H2, .8)}</defs><g filter="url(#soft)"><g transform="scale(${W2 / BW} ${H2 / BH})">${motif[name]()}</g></g>`), over = canvas(BW, BH);
  for (let y = 0; y < BH; y++) over.px.set(wide.px.subarray(((y + M) * W2 + M) * 4, ((y + M) * W2 + M + BW) * 4), y * BW * 4);
  const r = rng(11), [a, b] = c.back.map(h => [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16)));
  for (let y = 0, i = 0; y < BH; y++) for (let x = 0; x < BW; x++, i += 4) { const n = r() - r(), q = 1 - over.px[i + 3] / 255; for (let k = 0; k < 3; k++) over.px[i + k] = Math.max(0, Math.min(255, (a[k] + (b[k] - a[k]) * y / (BH - 1)) * q + over.px[i + k] + n)); over.px[i + 3] = 255; }
  return over;
}

// ---- white icons for the role Icon, in the same box as Candy's. 128 px: no screen shows them above 125 units.
const W = 'ffffff', icon = body => svg(128, 128, `<g transform="scale(.5)">${body}</g>`);
const icons = {
  close: way('M70 70L186 186M186 70L70 186', W, 46),
  home: `<path fill-rule="evenodd" d="M128 24L238 122C244 130 240 138 231 138H212V214Q212 226 200 226H56Q44 226 44 214V138H25C16 138 12 130 18 122ZM106 226H150V160Q150 150 140 150H116Q106 150 106 160Z" fill="#${W}"/>`,
  settings: `<mask id="hole"><rect width="256" height="256" fill="#fff"/><circle cx="128" cy="128" r="36" fill="#000"/></mask><g mask="url(#hole)"><circle cx="128" cy="128" r="84" fill="#${W}"/>${Array.from({ length: 8 }, (_, k) => `<path d="M106 62L110 24Q111 18 117 18H139Q145 18 146 24L150 62Z" fill="#${W}" transform="rotate(${k * 45} 128 128)"/>`).join('')}</g>`,
  flag: way('M52 28V232', W, 22) + `<path d="M76 42C112 20 142 66 226 42Q232 40 230 47L216 92L232 142Q234 149 227 151C148 172 118 128 76 148Z" fill="#${W}"/>`,
  zoom: `<circle cx="106" cy="106" r="74" fill="none" stroke="#${W}" stroke-width="26"/>` + way('M106 74V138M74 106H138', W, 22) + way('M172 172L222 222', W, 40),
};

// ---- a theme as a picture for Settings: a mini window without words
const CANDY = path.join(__dirname, '../../Assets/UI/Art'), cp = (border, tiled) => ({ border, ppu: 150, tiled });
const candy = () => ({ name: 'Candy', art: Object.fromEntries(['panel', 'tile', 'tile_on', 'button', 'groove', 'fill', 'fill_hurry', 'check'].map(n => [n, read(`${CANDY}/${n}.png`)])), backdrop: read(`${CANDY}/dusk.png`),
  how: { panel: cp([130, 130, 130, 130]), tile: cp([104, 104, 104, 104]), tile_on: cp([104, 104, 104, 104]), button: cp([112, 112, 112, 112]), groove: cp([67, 67, 67, 67]), fill: cp([59, 59, 59, 59]), fill_hurry: cp([59, 59, 59, 59]), check: {} },
  text: { Title: ['ffe278'], Body: ['ffffff'], Soft: ['c8f0ff'], Tile: ['ffffff'], TileSoft: ['dcc9f7'], TileTitle: ['ffe278'], Button: ['ffffff'], Groove: ['ffffff'], GrooveSoft: ['c8f0ff'], Outlined: ['ffffff', '', '2c1054'], OutlinedAccent: ['ffe278', '', '2c1054'], Toast: ['ffffff'], HubTitle: ['ffffff', '', 'e22478'] } });
const back = (t, n, to, [x, y, w, h]) => draw(to, t.art[n], n === 'check' ? [x, y, w, h] : [x - I, y - I, w + 64, h + 64], t.how[n]);
function preview(t) {
  const p = canvas(600, 600); draw(p, t.backdrop, [0, 0, 600, 600]);
  back(t, 'panel', p, [60, 60, 480, 480]); back(t, 'tile', p, [112, 196, 376, 124]); back(t, 'groove', p, [356, 208, 108, 100]); back(t, 'check', p, [362, 210, 96, 96]); back(t, 'button', p, [140, 356, 320, 124]);
  const bar = (x, y, w, h, c) => rect(x, y, w, h, h / 2, c);
  draw(p, svg(600, 600, bar(200, 116, 200, 34, t.text.Title[0]) + bar(150, 246, 160, 24, t.text.Tile[0]) + bar(230, 400, 140, 26, t.text.Button[0])), [0, 0, 600, 600]);
  const mask = svg(600, 600, rect(8, 8, 584, 584, 56, 'ffffff')); for (let i = 0; i < p.px.length; i++) p.px[i] *= mask.px[i | 3] / 255; return half(p);
}

// ---- everything into out/
const ROLE = { panel: 'Panel', tile: 'Tile', tile_on: 'TileOn', button: 'Button', groove: 'Groove', fill: 'Fill', fill_hurry: 'FillHurry', check: 'Check', backdrop: 'Backdrop', preview: 'ThemeAsset.Preview' };
const MAKE = { Post, Garden, Arcade };
const theme = name => { const c = themes[name].c, made = MAKE[name](c), art = {}, how = {}; for (const [n, m] of Object.entries(made)) { art[n] = svg(m.W, m.H, m.body); how[n] = { border: m.border, tiled: m.type === 'tiled', type: m.type }; } return { name, art, how, backdrop: backdrop(name, c), text: themes[name].text, tints: themes[name].tints, icons: true }; };
const iconArt = () => Object.fromEntries(Object.entries(icons).map(([n, b]) => [n, icon(b)]));
module.exports = { theme, candy, back, icons: iconArt };

// The parts between the borders must be plain along the way they stretch, or go on without a seam where they repeat.
function steady(name, { width: w, height: h, px }, [L, B, R, T], type) {
  const gap = type === 'tiled' ? [w - L - R, h - T - B] : [1, 1], same = (a, b) => { for (let k = 0; k < 4; k++) if (Math.abs(px[a * 4 + k] - px[b * 4 + k]) > 3) throw Error(`${name}: pixel ${a % w},${a / w | 0} is not like ${b % w},${b / w | 0}`); };
  for (let y = 0; y < h; y++) for (let x = L; x + gap[0] < w - R + (type === 'tiled' ? 1 : 0); x++) same(y * w + x, y * w + x + gap[0]);
  for (let x = 0; x < w; x++) for (let y = T; y + gap[1] < h - B + (type === 'tiled' ? 1 : 0); y++) same(y * w + x, (y + gap[1]) * w + x);
}
if (require.main === module) {
  const table = [], put = (folder, n, p, role, { border = [0, 0, 0, 0], type = 'simple' } = {}) => {
    let worst = 0; for (let y = 0; y < p.height; y++) for (let x = 0; x < p.width; x++) if (!x || !y || x === p.width - 1 || y === p.height - 1) worst = Math.max(worst, p.px[(y * p.width + x) * 4 + 3]);
    if (role !== 'Backdrop' && worst > 12) throw Error(`${folder}/${n}: alpha ${worst} on its border`);
    if (type !== 'simple') steady(`${folder}/${n}`, p, border, type);
    fs.mkdirSync(`${OUT}/${folder}`, { recursive: true }); fs.writeFileSync(`${OUT}/${folder}/${n}.png`, png(p));
    table.push({ file: `${folder}/${n}.png`, role, size: [p.width, p.height], border, pixelsPerUnit: 100, type, compression: role === 'Backdrop' ? 'none' : 'normal' });
  };
  fs.rmSync(OUT, { recursive: true, force: true });
  for (const t of [candy(), ...Object.keys(MAKE).map(theme)]) {
    if (t.name !== 'Candy') { for (const n in t.art) put(t.name, n, t.art[n], ROLE[n], t.how[n]); put(t.name, 'backdrop', t.backdrop, 'Backdrop'); }
    put(t.name, 'preview', preview(t), ROLE.preview);
    console.log(t.name, (table.filter(r => r.file.startsWith(t.name)).reduce((s, r) => s + r.size[0] * r.size[1], 0) / 1e6).toFixed(2), 'megapixels');
  }
  for (const [n, p] of Object.entries(iconArt())) put('Icons', n, p, 'Icon');
  fs.writeFileSync(`${__dirname}/pictures.json`, '{\n  "border": "left, bottom, right, top in pixels, as in spriteBorder x y z w",\n  "pictures": [\n' + table.map(r => '    ' + JSON.stringify(r)).join(',\n') + '\n  ]\n}\n');
}
