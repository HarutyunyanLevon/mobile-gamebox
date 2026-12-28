// node check.js   proves that out/office can be played: see the messages. Run after scene.js.
const assert=require('assert'),fs=require('fs'),{seconds,level,MIN}=require('./scene');const {Resvg}=require('@resvg/resvg-js');
const dir='out/office',S=JSON.parse(fs.readFileSync(`${dir}/scene.json`)),[W,H]=S.size,real=S.things.filter(t=>!t.oddity),thing=n=>S.things.find(t=>t.name===n);
const size=f=>{const b=fs.readFileSync(f);return [b.readUInt32BE(16),b.readUInt32BE(20)];},once=(a,what)=>assert.equal(new Set(a).size,a.length,what+' twice');
once(S.things.map(t=>t.name),'a thing');once(S.layers.map(l=>l.file),'a layer');once(S.parts.map(p=>p.name),'a part');
const COLOURS=[...new Set([...S.things.map(t=>t.colour),'white','brass','pink','grey','red','green','blue','purple'])],colour=RegExp(`\\b(${COLOURS.join('|')}) ?\\b`,'gi');
const named=t=>t.traits.join(' ').match(colour)?.map(w=>w.trim())??[],bare=t=>t.traits.map(x=>x.replace(colour,'')); // a trait must say enough without its colour word
once(S.things.map(t=>t.clue),'a clue');
for(const t of S.things){assert(t.traits.length,t.name);for(const w of named(t))for(const o of S.things)if(o!==t&&o.family&&o.family===t.family)assert(o.colour!==w&&!named(o).includes(w),`${t.name}: ${o.name} is ${w} too`);assert.equal(t.clue.toLowerCase(),[t.colour,...t.traits].join(', ').toLowerCase());
 for(const o of S.things)if(o!==t)assert(!bare(t).every(x=>bare(o).includes(x)),`without colour the clue of ${t.name} fits ${o.name}`);
 for(const o of S.things)assert.equal(t.title===o.title&&t.name!==o.name,!!t.family&&t.family===o.family&&t.name!==o.name,`${t.name} and ${o.name}: title and family differ`);
 assert.deepEqual(size(`${dir}/cards/${t.name}.png`),[512,512]);const px=new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512"><image width="512" height="512" href="data:image/png;base64,${fs.readFileSync(`${dir}/cards/${t.name}.png`).toString('base64')}"/></svg>`).render().pixels;
 for(let i=0;i<512;i++)for(const [x,y] of [[i,0],[i,511],[0,i],[511,i]])assert.equal(px[(y*512+x)*4+3],0,`card ${t.name} is cut`);}
for(const n of [0,1,2,3])assert.deepEqual(size(`out/ui/card_office_${n}.png`),[960,720]);
for(const f of new Set(S.things.map(t=>t.family).filter(Boolean)))assert.deepEqual(size(`out/ui/family_${f}.png`),[256,256]);
const parts=S.parts.map(p=>p.name),known=(l,k,list)=>assert(l[k]==null||list.includes(l[k]),`${l.file}: no ${k} ${l[k]}`);
for(const l of S.layers){known(l,'arrangement',S.arrangements);known(l,'inside',parts);known(l,'part',parts);known(l,'repair',S.repairs);known(l,'needs',S.repairs);known(l,'thing',S.things.map(t=>t.name));
 assert.equal(l.part!=null,l.open!=null,l.file);assert.equal(l.repair!=null,l.done!=null,l.file);assert.deepEqual(size(`${dir}/${l.file}.png`),[l.w,l.h],l.file);if(l.file.startsWith('anim_'))assert(l.px!=null&&l.py!=null,l.file+' has no turning point');
 if(l.thing){assert(l.x>8&&l.y>8&&l.x+l.w<W-8&&l.y+l.h<H-8,l.file+' is cut by the edge');for(const k in MIN)assert(l[k]>=MIN[k],`${l.file} is hard to see: ${k} ${l[k]}`);assert(level(l)!=='UNFAIR'||thing(l.thing).oddity,`${l.file} is unfair: ${seconds(l)} s`);}}
for(const q of S.lights)known(q,'repair',S.repairs);
for(const n of ['drawer','trunk','curtain'])for(const open of [true,false])assert(S.layers.some(l=>l.part===n&&l.open===open),n);
for(const n of S.repairs)assert(S.layers.some(l=>l.repair===n&&l.done)&&S.layers.some(l=>l.repair===n&&!l.done),n);
const hit=(a,b)=>a.x<b.x+b.w&&b.x<a.x+a.w&&a.y<b.y+b.h&&b.y<a.y+a.h;
for(const a of S.arrangements){const all=S.layers.filter(l=>l.thing&&l.arrangement===a),f=all.filter(l=>!thing(l.thing).oddity),n=k=>f.filter(l=>level(l)===k).length;
 assert.deepEqual(f.map(l=>l.thing).sort(),real.map(t=>t.name).sort(),a+' lacks things');assert.equal(all.length-f.length,1,a+' needs one oddity');
 assert(n('easy')>=10&&n('middle')>=10&&n('hard')>=9,`${a}: ${n('easy')} easy, ${n('middle')} middle, ${n('hard')} hard`);
 assert(f.filter(l=>level(l)==='easy'&&!l.inside&&!l.needs).length>=8,a+': too few easy things without parts and repairs');
 for(const p of ['drawer','trunk','curtain']){const k=f.filter(l=>l.inside===p).length;assert(a==='A'?k===(p==='drawer'?1:0):k>=2,`${a}: ${k} in ${p}`);}
 if(a==='A'){const at=n=>f.find(l=>l.thing===n),u=at('umbrella_red');assert(u.x>=1500&&u.x+u.w<=2600&&u.y>=1000&&u.y+u.h<=2300&&level(u)==='easy'&&u.visible>=.99,'the tutorial needs the red umbrella easy and in the middle');assert.equal(at('ticket').inside,'drawer');}
 // the lamp's box is mostly light; the yellow umbrella is behind the suitcase where the tail swings
 const moving=S.layers.filter(l=>l.file.startsWith('anim_')&&(!l.arrangement||l.arrangement===a));assert(moving.length<=6,a+': too much moves');
 for(const m of moving)for(const l of all)if(m.file!=='anim_lamp'&&l.file!=='B_umbrella_yellow')assert(!hit(m,l),`${m.file} lies on ${l.file}`);
 console.log(`${a}: ${n('easy')} easy, ${n('middle')} middle, ${n('hard')} hard; ${f.filter(l=>l.inside).length} in parts, ${f.filter(l=>l.needs).length} need a repair`);}
// a word on the list must not fit fixed clutter
const clutter=fs.readFileSync('office-clutter.js','utf8');for(const x of ['K.find','find.','umbrella(','bowler','topHat','sunhat','beret','K.cap','scarf(','teddy('])assert(!clutter.includes(x),'fixed clutter that could be asked for: '+x);
console.log(`ok: ${S.things.length} things, ${S.layers.length} layers`);
