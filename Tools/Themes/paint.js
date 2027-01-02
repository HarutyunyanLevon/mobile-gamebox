// Pixels: reads and writes PNG, and lays a 9-slice out the way Unity's Image does (stretched or tiled, borders squeezed when the rect is too small).
const { Resvg } = require('@resvg/resvg-js'), fs = require('fs'), zlib = require('zlib'), path = require('path');
const FONT = path.join(__dirname, '../../Assets/UI/Fonts/Poppins-Bold.ttf');
const canvas = (w, h) => ({ width: w, height: h, px: new Float32Array(w * h * 4) }); // premultiplied, 0..255
const fromSvg = s => { const r = new Resvg(s, { font: { fontFiles: [FONT], loadSystemFonts: false, defaultFontFamily: 'Poppins' } }).render(); return { width: r.width, height: r.height, px: Float32Array.from(r.pixels) }; };
const svg = (w, h, body) => fromSvg(`<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${body}</svg>`);
const read = f => { const b = fs.readFileSync(f), w = b.readUInt32BE(16), h = b.readUInt32BE(20); return svg(w, h, `<image width="${w}" height="${h}" href="data:image/png;base64,${b.toString('base64')}"/>`); };

function png(p) {
  const { width: w, height: h, px } = p, raw = Buffer.alloc(h * (w * 4 + 1));
  for (let y = 0, i = 0, o = 0; y < h; y++) { o++; for (let x = 0; x < w; x++, i += 4) { const a = px[i + 3]; for (let k = 0; k < 3; k++) raw[o++] = a ? Math.min(255, Math.round(px[i + k] * 255 / a)) : 0; raw[o++] = Math.round(a); } }
  const part = (t, d) => { const b = Buffer.concat([Buffer.from(t), d]), n = Buffer.alloc(4), c = Buffer.alloc(4); n.writeUInt32BE(d.length); c.writeUInt32BE(zlib.crc32(b)); return Buffer.concat([n, b, c]); };
  const head = Buffer.alloc(13); head.writeUInt32BE(w, 0); head.writeUInt32BE(h, 4); head.set([8, 6, 0, 0, 0], 8);
  return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), part('IHDR', head), part('IDAT', zlib.deflateSync(raw, { level: 9 })), part('IEND', Buffer.alloc(0))]);
}

// Where a pixel of the rect lies in the picture, along one axis.
function axis(size, pic, lo, hi, tiled) {
  const k = Math.min(1, size / (lo + hi || 1)), a = lo * k, b = hi * k, mid = pic - lo - hi;
  return v => v < a ? v / k : v >= size - b ? pic - (size - v) / k : lo + (tiled ? (v - a) % mid : (v - a) / (size - a - b) * mid);
}
// pic, rect in canvas units, { border: [L, B, R, T] in px, ppu, tiled, tint: 'rrggbbaa' }
function draw(to, pic, [x, y, w, h], { border: [L, B, R, T] = [0, 0, 0, 0], ppu = 100, tiled = false, tint = 'ffffffff' } = {}) {
  const u = 100 / ppu, s = [0, 2, 4, 6].map(i => parseInt((tint + 'ff').slice(i, i + 2), 16) / 255);
  const X = axis(w / u, pic.width, L, R, tiled), Y = axis(h / u, pic.height, T, B, tiled), W = pic.width, H = pic.height, lim = (v, m) => Math.max(0, Math.min(m, v));
  for (let j = Math.max(0, Math.floor(y)); j < Math.min(to.height, y + h); j++) for (let i = Math.max(0, Math.floor(x)); i < Math.min(to.width, x + w); i++) {
    const sx = lim(X(lim(i + .5 - x, w) / u) - .5, W - 1), sy = lim(Y(lim(j + .5 - y, h) / u) - .5, H - 1), x0 = sx | 0, y0 = sy | 0, x1 = Math.min(W - 1, x0 + 1), y1 = Math.min(H - 1, y0 + 1), fx = sx - x0, fy = sy - y0;
    const at = k => (pic.px[(y0 * W + x0) * 4 + k] * (1 - fx) + pic.px[(y0 * W + x1) * 4 + k] * fx) * (1 - fy) + (pic.px[(y1 * W + x0) * 4 + k] * (1 - fx) + pic.px[(y1 * W + x1) * 4 + k] * fx) * fy;
    const o = (j * to.width + i) * 4, a = at(3) * s[3];
    for (let k = 0; k < 3; k++) to.px[o + k] = at(k) * s[k] * s[3] + to.px[o + k] * (1 - a / 255);
    to.px[o + 3] = a + to.px[o + 3] * (1 - a / 255);
  }
}
const half = p => { const q = canvas(p.width >> 1, p.height >> 1); for (let y = 0; y < q.height; y++) for (let x = 0; x < q.width; x++) for (let k = 0; k < 4; k++) { const i = (y * 2 * p.width + x * 2) * 4 + k, n = p.width * 4; q.px[(y * q.width + x) * 4 + k] = (p.px[i] + p.px[i + 4] + p.px[i + n] + p.px[i + n + 4]) / 4; } return q; };
module.exports = { canvas, svg, read, png, draw, half };
