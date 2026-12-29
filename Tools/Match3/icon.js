// node icon.js   writes the game's icon on the hub: three of its candies with the outline of the other icons.
const fs=require('fs'),path=require('path');const {save}=require('./lib');
const ASSETS=path.join(__dirname,'../../Assets'),INK='#3b1463';
const candy=(name,x,y,s)=>`<g transform="translate(${x} ${y}) scale(${s}) translate(-102 -110)"><g filter="url(#ink)"><image width="204" height="204" href="data:image/png;base64,${fs.readFileSync(path.join(ASSETS,`Games/Match3/Art/Pieces/gem_${name}.png`)).toString('base64')}"/></g></g>`;
// The candies bring a soft shadow of their own: only what is solid gets the outline.
const icon=()=>`<filter id="ink" x="-10%" y="-10%" width="120%" height="120%" color-interpolation-filters="sRGB"><feComponentTransfer in="SourceAlpha" result="A"><feFuncA type="linear" slope="8" intercept="-6.6"/></feComponentTransfer><feMorphology in="A" operator="dilate" radius="6" result="F"/><feGaussianBlur in="F" stdDeviation="1" result="S"/><feComponentTransfer in="S" result="O"><feFuncA type="linear" slope="2.2" intercept="-.6"/></feComponentTransfer><feFlood flood-color="${INK}"/><feComposite in2="O" operator="in" result="I"/><feMerge><feMergeNode in="I"/><feMergeNode in="SourceGraphic"/></feMerge></filter>`
 +candy('yellow',126,80,.88)+candy('blue',176,164,.88)+candy('red',78,164,.91);
save(path.join(ASSETS,'UI/Icons/candy.png'),icon,256);
