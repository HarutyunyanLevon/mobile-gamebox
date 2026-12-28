// node scene.js file...   a picture made of many things, cut into layers for Unity, with how well each thing can be found.
// A file exports { name, size: [w,h], dp, arrangements, repairs, parts: [names], lights, things, back: () => svg, light: () => svg, items }.
// An item = { name, z, draw: () => svg in scene pixels, and conditions: arrangement, inside, part + open, repair + done, needs; thing; px, py }.
// Items are drawn by z, then in the order of the file. An item without conditions is fixed: it becomes part of back,
// or of an over layer if it lies on something that can change. light() lies over everything and is baked into every layer.
// out/<name>.png is arrangement A. out/<name>/ has one PNG per layer, cards/ and scene.json (docs/gamedev/games/hidden-object.md, 0b).
const {Worker,isMainThread,parentPort}=require('worker_threads'),{createHash}=require('crypto'),fs=require('fs'),os=require('os');
const {deflateSync,crc32}=require('zlib');const {svg,g}=require('./lib');
const CACHE='out/.cache';
// shortcut: first guesses for "too hard to see", change them after somebody has played
const MIN={visible:.4,contrast:.08,dp:18};
// ---------- in the workers: SVG to pixels, pixels to PNG
function png(px,w,h,rgb){ // premultiplied RGBA to PNG; each row takes the filter with the smallest sum
  const n=rgb?3:4,raw=Buffer.alloc((w*n+1)*h),row=new Uint8Array(w*n),last=new Uint8Array(w*n),tries=[1,2].map(()=>new Uint8Array(w*n));
  for(let y=0,i=0;y<h;y++){
    for(let x=0,o=0;x<w;x++,i+=4,o+=n){const a=px[i+3];for(let k=0;k<3;k++)row[o+k]=a?a===255?px[i+k]:Math.min(255,Math.round(px[i+k]*255/a)):0;if(!rgb)row[o+3]=a;}
    const sum=[0,0];for(let o=0;o<w*n;o++){const s=tries[0][o]=row[o]-(o<n?0:row[o-n]),u=tries[1][o]=row[o]-last[o];sum[0]+=Math.abs(s<<24>>24);sum[1]+=Math.abs(u<<24>>24);}
    const f=sum[1]<sum[0]?1:0;raw[y*(w*n+1)]=f+1;raw.set(tries[f],y*(w*n+1)+1);last.set(row);}
  const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),n=Buffer.alloc(4),e=Buffer.alloc(4);n.writeUInt32BE(d.length);e.writeUInt32BE(crc32(b));return Buffer.concat([n,b,e]);};
  const head=Buffer.alloc(13);head.writeUInt32BE(w,0);head.writeUInt32BE(h,4);head[8]=8;head[9]=rgb?2:6;
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',head),chunk('IDAT',deflateSync(raw,{level:7})),chunk('IEND',Buffer.alloc(0))]);
}
const edges=(px,w,h,min=3)=>{let l=w,t=h,r=-1,b=-1;for(let y=0;y<h;y++)for(let x=0;x<w;x++)if(px[(y*w+x)*4+3]>min){if(x<l)l=x;if(x>r)r=x;if(y<t)t=y;b=y;}return r<0?null:[l,t,r,b];};
function render(text,vx,vy,vw,vh,scale){const {Resvg}=require('@resvg/resvg-js');
  return new Resvg(text.replace(/width="[\d.]+" height="[\d.]+" viewBox="[^"]*"/,`width="${Math.round(vw*scale)}" height="${Math.round(vh*scale)}" viewBox="${vx} ${vy} ${vw} ${vh}"`)).render();}
// Finds the box of a drawing on a small picture first, then draws only that box.
function box(text,W,H,pad=24){const S=8,small=render(text,-W/8,-H/8,W*1.25,H*1.25,1/S).pixels,w=Math.round(W*1.25/S),e=edges(small,w,Math.round(H*1.25/S),0);
  if(!e)return null;return [e[0]*S-W/8-pad,e[1]*S-H/8-pad,(e[2]+1)*S-W/8+pad,(e[3]+1)*S-H/8+pad];}
const jobs={
  draw({text,W,H,key}){const file=`${CACHE}/${key}`;
    if(fs.existsSync(file)){const b=fs.readFileSync(file),[x,y,w,h]=new Int32Array(b.buffer.slice(b.byteOffset,b.byteOffset+16));return {x,y,w,h,px:new Uint8Array(b.subarray(16))};}
    const q=box(text,W,H);if(!q)throw Error('nothing drawn: '+text.slice(-200));
    const x0=Math.max(0,q[0]),y0=Math.max(0,q[1]),x1=Math.min(W,q[2]),y1=Math.min(H,q[3]);if(x1<=x0||y1<=y0)throw Error('drawn outside the scene');
    const vw=x1-x0,vh=y1-y0,px=render(text,x0,y0,vw,vh,1).pixels,e=edges(px,vw,vh);
    const w=e[2]-e[0]+1,h=e[3]-e[1]+1,cut=new Uint8Array(w*h*4);for(let y=0;y<h;y++){const o=((y+e[1])*vw+e[0])*4;cut.set(px.subarray(o,o+w*4),y*w*4);}
    fs.writeFileSync(`${file}.${process.pid}`,Buffer.concat([Buffer.from(new Int32Array([x0+e[0],y0+e[1],w,h]).buffer),cut]));fs.renameSync(`${file}.${process.pid}`,file);
    return {x:x0+e[0],y:y0+e[1],w,h,px:cut};},
  // a square picture with the whole drawing in it, margin px on each side
  card({text,file,size,margin}){const q=box(text,1024,1024,8),e=q&&edges(render(text,q[0],q[1],q[2]-q[0],q[3]-q[1],1).pixels,q[2]-q[0],q[3]-q[1]);
    const w=e[2]-e[0]+1,h=e[3]-e[1]+1,d=Math.max(w,h)*size/(size-2*margin);fs.writeFileSync(file,render(text,q[0]+e[0]+w/2-d/2,q[1]+e[1]+h/2-d/2,d,d,size/d).asPng());},
  save({file,px,w,h,rgb,half}){if(half){const W=w>>1,H=h>>1,o=new Uint8Array(W*H*4);for(let y=0;y<H;y++)for(let x=0;x<W;x++)for(let c=0;c<4;c++){const i=(y*2*w+x*2)*4+c;o[(y*W+x)*4+c]=(px[i]+px[i+4]+px[i+w*4]+px[i+w*4+4]+2)>>2;}fs.writeFileSync(half,png(o,W,H,rgb));}
    if(file)fs.writeFileSync(file,png(px,w,h,rgb));}};
if(!isMainThread)parentPort.on('message',({id,type,...a})=>{try{const out=jobs[type](a);parentPort.postMessage({id,out},out?[out.px.buffer]:[]);}catch(e){parentPort.postMessage({id,error:e.message});}});
function pool(){const wait=new Map(),queue=[];let next=0;
  const feed=w=>{const j=queue.shift();if(j)w.postMessage(j);else w.idle=true;};
  const crew=Array.from({length:Math.min(12,os.availableParallelism())},()=>{const w=new Worker(__filename);w.idle=true;w.on('message',m=>{const p=wait.get(m.id);wait.delete(m.id);feed(w);m.error?p[1](Error(m.error)):p[0](m.out);});return w;});
  return {run:(type,a)=>new Promise((y,n)=>{const id=next++;wait.set(id,[y,n]);queue.push({id,type,...a});const w=crew.find(w=>w.idle);if(w){w.idle=false;feed(w);}}),end:()=>Promise.all(crew.map(w=>w.terminate()))};}
// ---------- layers
function over(out,W,x0,y0,h,a){ // draws layer a on the picture out, whose corner is x0 y0
  for(let y=Math.max(y0,a.y);y<Math.min(y0+h,a.y+a.h);y++)for(let x=Math.max(x0,a.x),i=((y-a.y)*a.w+x-a.x)*4,o=((y-y0)*W+x-x0)*4,z=Math.min(x0+W,a.x+a.w);x<z;x++,i+=4,o+=4){
    const al=a.px[i+3];if(!al)continue;if(al===255){out[o]=a.px[i];out[o+1]=a.px[i+1];out[o+2]=a.px[i+2];out[o+3]=255;continue;}
    const k=255-al;for(let c=0;c<4;c++)out[o+c]=a.px[i+c]+((out[o+c]*k+127)/255|0);}}
const mix=(layers,x,y,w,h)=>{const out=new Uint8ClampedArray(w*h*4);for(const a of layers)over(out,w,x,y,h,a);return out;};
function bake(a,L){for(let y=Math.max(a.y,L.y);y<Math.min(a.y+a.h,L.y+L.h);y++)for(let x=Math.max(a.x,L.x);x<Math.min(a.x+a.w,L.x+L.w);x++){
  const i=((y-a.y)*a.w+x-a.x)*4,o=((y-L.y)*L.w+x-L.x)*4,al=a.px[i+3],k=255-L.px[o+3];if(al)for(let c=0;c<3;c++)a.px[i+c]=Math.min(al,Math.round((L.px[o+c]*al+a.px[i+c]*k)/255));}}
function touch(a,b){let n=0;for(let y=Math.max(a.y,b.y);y<Math.min(a.y+a.h,b.y+b.h);y+=2)for(let x=Math.max(a.x,b.x);x<Math.min(a.x+a.w,b.x+b.w);x+=2)
  if(a.px[((y-a.y)*a.w+x-a.x)*4+3]>30&&b.px[((y-b.y)*b.w+x-b.x)*4+3]>30&&++n>12)return true;return false;}
function join(a,b){const x=Math.min(a.x,b.x),y=Math.min(a.y,b.y),w=Math.max(a.x+a.w,b.x+b.w)-x,h=Math.max(a.y+a.h,b.y+b.h)-y;return {x,y,w,h,px:mix([a,b],x,y,w,h)};}
const isChanging=t=>t.thing||t.arrangement||t.inside||t.part||t.repair||t.needs||t.name.startsWith('anim_');
// Which layers are seen. open and done are lists of names.
const shown=(l,{arrangement,open,done})=>(!l.arrangement||l.arrangement===arrangement)&&(!l.inside||open.includes(l.inside))&&(!l.part||l.open===open.includes(l.part))&&(!l.repair||l.done===done.includes(l.repair))&&(!l.needs||done.includes(l.needs));
// ---------- how hard a thing is to find: section 7 of the design
const seconds=l=>10*(30/l.dp)*(.8/l.visible)*Math.sqrt(.3/l.contrast)*(1+.2*l.alike);
const level=l=>{const s=seconds(l);return s<8?'easy':s<18?'middle':s<=35?'hard':'UNFAIR';};
function measure(layers,a,unit){const i=layers.indexOf(a),near=layers.filter(b=>b!==a&&b.x<a.x+a.w&&a.x<b.x+b.w&&b.y<a.y+a.h&&a.y<b.y+b.h||b===a),k=near.indexOf(a);
  const top=mix(near.slice(k+1),a.x,a.y,a.w,a.h),full=mix(near,a.x,a.y,a.w,a.h),without=mix(near.filter(b=>b!==a),a.x,a.y,a.w,a.h);
  let all=0,seen=0,diff=0,l=a.w,r=0,t=a.h,b=0;
  for(let y=0;y<a.h;y++)for(let x=0;x<a.w;x++){const o=(y*a.w+x)*4,al=a.px[o+3]/255,v=al*(1-top[o+3]/255);all+=al;seen+=v;
    if(v>.5){l=Math.min(l,x);r=Math.max(r,x);t=Math.min(t,y);b=Math.max(b,y);}
    if(v)diff+=v*(Math.abs(full[o]-without[o])+Math.abs(full[o+1]-without[o+1])+Math.abs(full[o+2]-without[o+2]))/765/al;}
  const round=n=>Math.round(n*100)/100;
  return {visible:round(seen/all),contrast:round(seen?diff/seen:0),dp:Math.max(0,Math.round(Math.sqrt(Math.max(0,r-l)*Math.max(0,b-t))*unit))};}
async function build(scene){
  const {name,size,dp,arrangements,repairs,lights,things}=scene,[W,H]=size,dir=`out/${name}`,crew=pool(),start=Date.now();
  fs.rmSync(dir,{recursive:true,force:true});fs.mkdirSync(`${dir}/cards`,{recursive:true});fs.mkdirSync(`${dir}/view`,{recursive:true});fs.mkdirSync(CACHE,{recursive:true});
  const used=new Set(),draw=async t=>{const text=svg(t.draw,size,false,size),key=createHash('sha1').update(`${W}x${H}`+text).digest('hex');used.add(key);return {...t,...await crew.run('draw',{text,W,H,key}).catch(e=>{throw Error(`${t.name}: ${e.message}`);})};};
  const items=scene.items.map((t,i)=>({...t,i})).sort((a,b)=>a.z-b.z||a.i-b.i);
  const [room,sun,...drawn]=await Promise.all([{name:'room',draw:scene.back},{name:'sun',draw:scene.light},...items].map(draw));
  const back={name:'back',x:0,y:0,w:W,h:H,px:mix([room],0,0,W,H)},lifted=[];let fixed=0;
  for(const t of drawn){
    if(isChanging(t)){lifted.push(t);continue;}
    fixed++;const m=lifted.findLastIndex(b=>touch(t,b));
    if(m<0){over(back.px,W,0,0,H,t);continue;}
    // Join it with an over layer above the last thing it touches, if that does not make a big empty layer.
    let best=null,cost=t.w*t.h*1.1+40000;for(let j=m;j<lifted.length;j++){const b=lifted[j];if(isChanging(b))continue;
      const w=Math.max(b.x+b.w,t.x+t.w)-Math.min(b.x,t.x),h=Math.max(b.y+b.h,t.y+t.h)-Math.min(b.y,t.y),grow=w*h-b.w*b.h;if(grow<cost){cost=grow;best=b;}}
    if(best)Object.assign(best,join(best,t));else lifted.push({name:'over',x:t.x,y:t.y,w:t.w,h:t.h,px:t.px});}
  lifted.filter(a=>!isChanging(a)).forEach((a,i)=>a.name=`over${i}`);
  const layers=[back,...lifted];for(const a of layers)if(!a.name.startsWith('anim_'))bake(a,sun);
  // measured in the state with only what the thing needs, and with everything open and repaired: the harder one counts
  const parts=scene.parts,unit=dp/W,family=Object.fromEntries(things.map(t=>[t.name,t.family])),mid=a=>[a.x+a.w/2,a.y+a.h/2];
  for(const a of layers)if(a.thing){
    a.alike=family[a.thing]?layers.filter(b=>b!==a&&b.thing&&b.arrangement===a.arrangement&&family[b.thing]===family[a.thing]&&Math.hypot(mid(a)[0]-mid(b)[0],mid(a)[1]-mid(b)[1])*unit<120).length:0;
    const states=[{open:a.inside?[a.inside]:[],done:a.needs?[a.needs]:[]},{open:parts,done:repairs}].map(s=>measure(layers.filter(l=>shown(l,{arrangement:a.arrangement,...s})),a,unit));
    Object.assign(a,states.sort((p,q)=>seconds({...q,alike:0})-seconds({...p,alike:0}))[0]);}
  // the box to tap: a closed part, and the cat, which lies elsewhere in each arrangement
  const area=a=>({x:a.x,y:a.y,w:a.w,h:a.h});
  const boxes=parts.map(n=>({name:n,...area(layers.find(l=>l.part===n&&l.open===false))}));
  const cats=layers.filter(l=>/^[A-Z]_cat$/.test(l.name));if(cats.length)boxes.push({name:'cat',...area(cats[0]),at:cats.map(l=>({arrangement:l.arrangement,...area(l)}))});
  const KEYS=['thing','arrangement','inside','part','open','repair','done','needs','x','y','w','h','px','py','visible','contrast','dp','alike'];
  const rows=layers.map(a=>({file:a.name,...Object.fromEntries(KEYS.filter(k=>k!=='px'&&a[k]!=null).map(k=>[k,a[k]])),...(a.turn?{px:a.turn[0],py:a.turn[1]}:{})}));
  if(new Set(rows.map(r=>r.file)).size<rows.length)throw Error('two layers share a name: '+rows.map(r=>r.file).filter((f,i,a)=>a.indexOf(f)<i));
  fs.writeFileSync(`${dir}/scene.json`,JSON.stringify({name,size,dp,arrangements,parts:boxes,repairs,lights,things:things.map(({draw,...t})=>t),layers:rows},null,1));
  const busy=layers.map(a=>crew.run('save',{file:`${dir}/${a.name}.png`,px:a.px,w:a.w,h:a.h,rgb:a===back}));
  for(const t of things)busy.push(crew.run('card',{text:svg(()=>g(t.draw(),'translate(512 700)'),1024,false,1024),file:`${dir}/cards/${t.name}.png`,size:512,margin:21}));
  for(const arrangement of arrangements)for(const [state,open,done] of [['',[],[]],['_open',parts,repairs]]){
    const px=mix(layers.filter(l=>shown(l,{arrangement,open,done})),0,0,W,H);busy.push(crew.run('save',{file:arrangement==='A'&&!state?`out/${name}.png`:null,half:`${dir}/view/${arrangement}${state}.png`,px,w:W,h:H,rgb:true}));}
  // the first arrangement with 0, 1, 2, ... repairs, for the scene's card
  for(let i=0;i<=repairs.length;i++)busy.push(crew.run('save',{half:`${dir}/view/repairs${i}.png`,px:mix(layers.filter(l=>shown(l,{arrangement:arrangements[0],open:[],done:repairs.slice(0,i)})),0,0,W,H),w:W,h:H,rgb:true}));
  await Promise.all(busy);await crew.end();
  for(const f of fs.readdirSync(CACHE))if(!used.has(f))fs.rmSync(`${CACHE}/${f}`);
  const seen=a=>layers.filter(l=>shown(l,{arrangement:a,open:parts,done:repairs}));
  console.log(`${name}: ${drawn.length} drawings (${fixed} fixed), ${layers.length} layers with ${(layers.reduce((n,a)=>n+a.w*a.h,0)/W/H).toFixed(2)} times the scene's pixels, ${((Date.now()-start)/1000).toFixed(1)} s`);
  for(const a of arrangements){const f=rows.filter(r=>r.dp&&r.arrangement===a&&!things.find(t=>t.name===r.thing).oddity),n=k=>f.filter(r=>level(r)===k).length,s=seen(a);
    console.log(`${a}: ${f.length} to find, ${n('easy')} easy, ${n('middle')} middle, ${n('hard')} hard, ${n('UNFAIR')} unfair; at most ${s.length} layers with ${(s.reduce((n,a)=>n+a.w*a.h,0)/W/H).toFixed(2)} times the pixels`);}
  if(process.env.LIST)for(const r of rows.filter(r=>r.dp).sort((p,q)=>seconds(p)-seconds(q)))console.log(`  ${r.file}${r.inside?' in '+r.inside:''}: ${seconds(r).toFixed(1)} s ${level(r)}, visible ${r.visible} contrast ${r.contrast} ${r.dp} dp alike ${r.alike}`);
  return rows;}
module.exports={build,seconds,level,MIN};
if(isMainThread&&require.main===module)(async()=>{for(const f of process.argv.slice(2))await build(require(require('path').resolve(f)));})().catch(e=>{console.error(e);process.exit(1);});
