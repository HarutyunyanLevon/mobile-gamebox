// Every colour of the themes, once. Pictures, mock and colours.md are made from it.
// text: [colour, what it stands on, outline]. The ground is a key of `c`, or a list of them.
const ART = { Art: ['ffffff', 'art'], ArtSoft: ['c8f0ff', 'art'], ArtTitle: ['ffe278', 'art'] }; // the games keep their own pictures, so these never change

module.exports = {
  Post: {
    c: { back: ['c9a678', '97704a'], panel: 'fbf1da', line: 'b98d5c', tile: 'efdcb5', edge: 'c9a678', ink: '3d2a1e', title: '8e2434', on: 'fffaec', groove: '5a4030', grooveDark: '452f22',
      main: 'b8303f', mainEdge: '7f1b2a', good: '3f7d5a', fill: 'e3a53a', hurry: 'f2705a', shadow: '2a1a10', blue: '2f5d8a', strip: '4a3325', curtain: '3d2a1e', art: '3d1f54' },
    tints: { Shade: '2a1a10a0', Curtain: '3d2a1eff', Strip: '4a3325ff', StripEdge: 'b98d5cff', Badge: 'b8303fff', Icon: '3d2a1eff' },
    text: { Title: ['8e2434', 'panel'], Body: ['3d2a1e', 'panel'], Soft: ['765337', 'panel'], Tile: ['3d2a1e', 'tile'], TileSoft: ['6b4a30', 'tile'], TileTitle: ['8e2434', 'tile'],
      Button: ['ffffff', 'main'], Groove: ['fff3dc', 'groove'], GrooveSoft: ['e3c9a0', 'groove'], Outlined: ['ffffff', 'outline', '3d2a1e'], OutlinedAccent: ['ffd97a', 'outline', '3d2a1e'],
      ...ART, Toast: ['3d2a1e', 'on'], HubTitle: ['fff3dc', 'outline', '7f1b2a'] },
  },
  Garden: {
    c: { back: ['a9e3d0', '5fb58a'], panel: 'ffffff', line: '8fd19a', tile: 'e5f6e4', edge: '9ad8a6', ink: '1f4a35', title: '1f7a4a', on: 'fff8d9', groove: '2c6a4c', grooveDark: '21553c',
      main: 'c8452f', mainEdge: '932d1c', good: '2f8f55', fill: 'b4e35a', hurry: 'ff9a70', shadow: '0e3a28', sun: 'f2b531', strip: '1f4a35', curtain: '1f4a35', art: '3d1f54' },
    tints: { Shade: '0e3a2890', Curtain: '1f4a35ff', Strip: '1f4a35ff', StripEdge: '8fd19aff', Badge: 'c8452fff', Icon: '1f4a35ff' },
    text: { Title: ['1f7a4a', 'panel'], Body: ['1f4a35', 'panel'], Soft: ['4a7560', 'panel'], Tile: ['1f4a35', 'tile'], TileSoft: ['3f6b55', 'tile'], TileTitle: ['1f7a4a', 'tile'],
      Button: ['ffffff', 'main'], Groove: ['ffffff', 'groove'], GrooveSoft: ['c4ecd0', 'groove'], Outlined: ['ffffff', 'outline', '1f4a35'], OutlinedAccent: ['ffe27a', 'outline', '1f4a35'],
      ...ART, Toast: ['1f4a35', 'on'], HubTitle: ['ffffff', 'outline', '1f7a4a'] },
  },
  Arcade: {
    c: { back: ['101a3a', '06080f'], panel: '0b1124', line: '2ee6e6', tile: '16213f', edge: '24507a', ink: 'd9f7ff', title: '2ee6e6', on: '3a1244', groove: '03050c', grooveDark: '03050c',
      main: 'f0e545', mainEdge: 'a39a1a', good: 'd0319a', fill: '2ee6e6', hurry: 'ff5a3c', shadow: '000000', pink: 'ff5cc4', strip: '0b1124', curtain: '06080f', art: '3d1f54' },
    tints: { Shade: '000000a8', Curtain: '06080fff', Strip: '0b1124ff', StripEdge: '2ee6e6ff', Badge: 'd0319aff', Icon: 'd9f7ffff' },
    text: { Title: ['2ee6e6', 'panel'], Body: ['d9f7ff', 'panel'], Soft: ['8fb4d6', 'panel'], Tile: ['d9f7ff', 'tile'], TileSoft: ['9dbfe0', 'tile'], TileTitle: ['2ee6e6', 'tile'],
      Button: ['10131f', 'main'], Groove: ['2ee6e6', 'groove'], GrooveSoft: ['7fa6c9', 'groove'], Outlined: ['ffffff', 'outline', '06080f'], OutlinedAccent: ['f0e545', 'outline', '06080f'],
      ...ART, Toast: ['ffffff', 'on'], HubTitle: ['2ee6e6', 'outline', '06080f'] },
  },
};
