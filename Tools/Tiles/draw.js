// node draw.js   writes every picture and its .meta into Assets/Games/Tiles/Art, and the hub icon. Stops if a picture is cut at its border, a guid repeats or an atlas is over one page.
const fs=require('fs'),path=require('path'),crypto=require('crypto'),{Resvg}=require('@resvg/resvg-js');
const {svg}=require('./lib'),T=require('./tiles'),P=require('./pieces'),W=require('./town');
const ROOT=path.join(__dirname,'../..'),ART='Assets/Games/Tiles/Art/',FONT={fontFiles:[path.join(ROOT,'Assets/UI/Fonts/Poppins-Bold.ttf')],loadSystemFonts:false};
const guid=p=>crypto.createHash('md5').update('gamebox:'+p).digest('hex'); // from the path, so that it is the same each time
const like=fs.readFileSync(path.join(ROOT,ART,'Faces/01.png.meta'),'utf8'),abs=p=>path.join(ROOT,p);
const put=(p,data)=>{fs.mkdirSync(path.dirname(abs(p)),{recursive:true});fs.writeFileSync(abs(p),data);};
const count={};
function save(p,[w,h,draw,pivot],mayTouch){
 const im=new Resvg(svg(draw,[w,h],false,[w,h]),{font:FONT}).render(),px=im.pixels;
 if(im.width!==w||im.height!==h)throw Error(`${p}: ${im.width} x ${im.height}`);
 if(!mayTouch)for(let y=0;y<h;y++)for(let x=0;x<w;x+=y%(h-1)?w-1:1)if(px[(y*w+x)*4+3]>8)throw Error(`${p} is cut at ${x},${y}`);
 if(Math.max(w,h)>2048)throw Error(`${p} is over 2048, Unity would shrink it`);
 put(p,im.asPng());
 let m=like.replace(/^guid: \w+/m,'guid: '+guid(p)).replace(/spriteID: \w+/,'spriteID: '+guid(p+'#sprite').slice(0,16)+'0800000000000000');
 if(pivot)m=m.replace('alignment: 0','alignment: 9').replace(/spritePivot: .*/,`spritePivot: {x: ${+(pivot[0]/w).toFixed(5)}, y: ${+(1-pivot[1]/h).toFixed(5)}}`);
 put(p+'.meta',m);count[p]=[w,h];}
const folder=p=>put(p+'.meta',fs.readFileSync(abs(ART+'Faces.meta'),'utf8').replace(/^guid: \w+/m,'guid: '+guid(p)));

const stamps=Object.fromEntries(T.kinds.map(k=>['Stamps/'+k,[256,256,T.tile(k),[128,119]]]));
const level={...stamps,...P.level},town=W.town,big={...P.big,...W.big},OPEN=/room|counter|street|town_end|sign|plate/; // these run to their border on purpose
for(const [n,q] of Object.entries({...level,...town,...big}))save(ART+n+'.png',q,OPEN.test(n));
for(const f of ['glow','spark','smoke']){const src='Assets/Games/Match3/Art/Effects/'+f+'.png',p=ART+'Light/'+f+'.png'; // the same light as in match-3
 put(p,fs.readFileSync(abs(src)));put(p+'.meta',like.replace(/^guid: \w+/m,'guid: '+guid(p)).replace(/spriteID: \w+/,'spriteID: '+guid(p+'#sprite').slice(0,16)+'0800000000000000'));level['Light/'+f]=[128,128];}
save('Assets/UI/Icons/tiles.png',P.hub);
const folders=t=>[...new Set(Object.keys(t).map(n=>n.split('/')[0]))];
for(const f of folders({...level,...town,...big}))folder(ART+f);

// Two atlases: the level, and the town with the album. shortcut: the grey Faces stay in the first until nothing shows them; take them out of `old` then.
const atlas=(name,parts)=>{const p=ART+name+'.spriteatlasv2',base=fs.readFileSync(abs(ART+'Tiles.spriteatlasv2'),'utf8');
 put(p,base.replace(/(    packables:\r?\n)(?:    - .*\r?\n)+/,(_,h)=>h+parts.map(f=>`    - {fileID: 102900000, guid: ${guid(ART+f)}, type: 3}\n`).join('')));
 if(name!=='Tiles')put(p+'.meta',fs.readFileSync(abs(ART+'Tiles.spriteatlasv2.meta'),'utf8').replace(/^guid: \w+/m,'guid: '+guid(p)));};
const old=['Faces'];atlas('Tiles',[...old,...folders(level)]);atlas('TilesTown',folders(town));
// Does it fit a page? Rows by height, first row with room; Unity packs at least as well.
const pages=(t,S=2048,pad=4)=>{const page=[];for(const [w,h] of Object.values(t).map(q=>[q[0]+pad,q[1]+pad]).sort((a,b)=>b[1]-a[1]||b[0]-a[0])){let done=false;
  for(const g of page){ // free rectangles, best short side
   let best=-1,s=1e9;g.forEach((r,i)=>{if(r[2]>=w&&r[3]>=h&&Math.min(r[2]-w,r[3]-h)<s){s=Math.min(r[2]-w,r[3]-h);best=i;}});if(best<0)continue;
   const [x,y]=g[best],next=[];for(const [a,b,c,d] of g){if(x>=a+c||x+w<=a||y>=b+d||y+h<=b){next.push([a,b,c,d]);continue;}
    if(x>a)next.push([a,b,x-a,d]);if(x+w<a+c)next.push([x+w,b,a+c-x-w,d]);if(y>b)next.push([a,b,c,y-b]);if(y+h<b+d)next.push([a,y+h,c,b+d-y-h]);}
   g.length=0;g.push(...next.filter((r,i)=>!next.some((o,j)=>j!==i&&o[0]<=r[0]&&o[1]<=r[1]&&o[0]+o[2]>=r[0]+r[2]&&o[1]+o[3]>=r[1]+r[3]&&(j<i||o.join()!==r.join()))));done=true;break;}
  if(!done){page.push([[0,0,S,S]]);const g=page[page.length-1];g.length=0;g.push([w,0,S-w,S],[0,h,S,S-h]);}}
 return page.length;};
const fit=[pages(level),pages(town)];console.log('pages of 2048: level',fit[0],'town',fit[1]);

// Guids: each once in the whole project, and every picture has its meta.
const seen={},walk=d=>fs.readdirSync(d,{withFileTypes:true}).forEach(f=>{const q=path.join(d,f.name);if(f.isDirectory())return walk(q);if(!q.endsWith('.meta'))return;
 const g=/^guid: (\w+)/m.exec(fs.readFileSync(q,'utf8'))[1];if(seen[g])throw Error(`guid ${g} twice: ${q}, ${seen[g]}`);seen[g]=q;});
walk(abs('Assets'));
for(const p in count)if(!fs.existsSync(abs(p+'.meta')))throw Error('no meta: '+p);
if(Math.max(...fit)>1)throw Error('over one page');
console.log(Object.keys(count).length+3,'pictures,',Object.keys(seen).length,'guids, all different, nothing cut');
