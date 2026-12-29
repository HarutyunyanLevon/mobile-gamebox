// node mock.js [out]   one screen of the game, 1080x2340 (mock.png) and at phone size (mock_small.png).
const fs=require('fs'),path=require('path'),{Resvg}=require('@resvg/resvg-js');const {lin,rad,p,line,c,el,rr,at,rng,svg}=require('./lib'),T=require('./tiles');const {st,shine,many}=T;
const OUT=process.argv[2]||'out',UI=path.join(__dirname,'../../Assets/UI'),W=1080,H=2340;fs.mkdirSync(OUT,{recursive:true});
const file=f=>'data:image/png;base64,'+fs.readFileSync(f).toString('base64'),icon=(f,x,y,s)=>`<image x="${x-s/2}" y="${y-s/2}" width="${s}" height="${s}" href="${file(path.join(UI,'Icons',f+'.png'))}"/>`;
const text=(s,x,y,size,fill='#fff',edge='#2a1238',a='middle')=>`<text x="${x}" y="${y}" font-family="Poppins" font-size="${size}" text-anchor="${a}" fill="${fill}" stroke="${edge}" stroke-width="${size*.18}" stroke-linejoin="round" paint-order="stroke">${s}</text>`;

// ---------- the pile. Places in half tiles, a tile is 2 x 2.
const LAYERS=[[[0,0],[2,0],[8,0],[10,0],[0,2],[10,2],[0,4],[4,4],[6,4],[10,4],[4,8],[6,8],[0,10],[4,10],[6,10],[10,10]],
 [[1,1],[3,1],[7,1],[9,1],[1,3],[5,3],[9,3],[1,5],[9,5],[3,7],[7,7],[1,9],[9,9]],
 [[2,2],[4,2],[6,2],[8,2],[4,4],[6,4],[4,6],[6,6],[2,8],[8,8]],[[5,1],[3,3],[7,3],[5,5],[5,7]]];
const over=(a,b)=>Math.abs(a[0]-b[0])<2&&Math.abs(a[1]-b[1])<2;
const pile=LAYERS.flatMap((l,z)=>l.map(a=>({a,z,free:!LAYERS.slice(z+1).flat().some(b=>over(a,b))})));
LAYERS.slice(1).flat().forEach((a,i)=>{const z=LAYERS.findIndex(l=>l.includes(a));if(!LAYERS[z-1].some(b=>over(a,b)))throw Error(`nothing under ${a}`);});
const SHELF=['train','train','cat','pear'],kinds=Object.keys(T.all),left=[];
kinds.forEach((k,i)=>{const n=(i<4?6:3)-SHELF.filter(s=>s===k).length;for(let j=0;j<n;j++)left.push(k);}); // with the shelf, every kind comes in threes
if(left.length!==pile.length||pile.filter(t=>t.free).length<8)throw Error(`${left.length} pictures, ${pile.length} tiles, ${pile.filter(t=>t.free).length} free`);
// A deal that shows many kinds, and the third train.
const open=()=>new Set(pile.map((t,i)=>t.free&&left[i]).filter(Boolean));
for(let seed=1;open().size<9||!open().has('train');seed++){const r=rng(seed);for(let i=left.length-1;i>0;i--){const j=r()*(i+1)|0;[left[i],left[j]]=[left[j],left[i]];}}
const cache={},tile=(k,x,y,step,covered)=>{const s=Math.round(step*256/T.STEP);cache[k+s+covered]??='data:image/png;base64,'+new Resvg(svg(T.tile(k,covered),s,false)).render().asPng().toString('base64');
 return `<image x="${(x-s/2).toFixed(1)}" y="${(y-s*119/256).toFixed(1)}" width="${s}" height="${s}" href="${cache[k+s+covered]}"/>`;}; // 119: the middle of the block

// ---------- the post office
const e='#2a1210',wood=['#8a5232','#5f3420'],dark='#3a1c1a';
const letter=(x,y,w,k,a=0)=>at(rr(-w/2,-w*.62,w,w*.62,4,k,st('#5a3a2a',3))+line(`M${-w/2+3} ${-w*.6}L0 ${-w*.25}L${w/2-3} ${-w*.6}`,'#5a3a2a',3),x,y,1,a);
const parcel=(x,y,w,h,k,b)=>at(rr(-w/2,-h,w,h,6,lin(k),st('#4a2814',5))+rr(-8,-h,16,h,0,b)+rr(-w/2+3,-h*.6,w-6,14,0,b)+p(`M0 ${-h}C-14 ${-h-26} -38 ${-h-20} -30 ${-h-4}ZM0 ${-h}C14 ${-h-26} 38 ${-h-20} 30 ${-h-4}Z`,b,st('#4a1420',4)),x,y);
const backdrop=()=>{const q=rng(5),TOP=446,cell=[154,150];
 let s=rr(0,0,W,H,0,lin(['#8a4348','#5e2a36']))+many(14,i=>rr(i*80+20,0,34,TOP,0,'#fff','opacity=".035"'));
 // the cabinet of pigeonholes: quiet, for the pile lies before it
 s+=rr(-20,TOP,W+40,1080,0,dark)+many(7,j=>many(7,i=>{const x=8+i*153,y=TOP+34+j*152;let t=rr(x,y,139,138,6,lin(['#33181a','#54302a']));
  const n=q()*4|0,col=['#a07a62','#8d6a5c','#94705e','#7d5a58'];
  for(let m=0;m<n;m++)t+=letter(x+44+q()*50,y+134-m*13,78,col[q()*4|0],q()*10-5);
  return t+line(`M${x} ${y+138}H${x+139}`,'#7a4a34',6);}));
 s+=rr(-20,TOP-8,W+40,30,8,lin(['#b5744a','#7a4629']),st(e,6));
 // on top of it
 s+=parcel(120,TOP-10,150,96,['#d9a468','#a8703c'],'#c9384e')+parcel(150,TOP-106,96,60,['#c98f86','#96564e'],'#f0d9a8')+parcel(948,TOP-10,130,112,['#d9a468','#a8703c'],'#3f7f8c')+[0,1,2].map(i=>letter(806+i*10,TOP-12-i*12,100,['#ead3ac','#d9b98c','#f0dfbe'][i],i*3-4)).join('')
  +at(p('M-34 0L-26 -26H26L34 0Z',lin(['#d1454f','#8d2030']),st(e,5))+rr(-7,-52,14,28,3,'#8d2030',st(e,5))+el(0,-56,50,10,lin(['#ffe08a','#c98a2c']),st(e,5)),268+30,TOP-10);
 return s;};
const sign=()=>[-170,170].map(x=>line(`M${540+x} 0V250`,'#2a1210',10)+line(`M${540+x} 0V250`,'#d9a24a',4)).join('')+rr(310,238,460,124,22,lin(['#e8b04a','#a86c20']),st('#4a2410',6))+rr(324,252,432,96,14,lin(['#a52a4a','#74163a']),st('#4a0c22',4))+text('POST OFFICE',540,320,54,'#ffeec2','#4a0c22');
const light=()=>rr(0,0,W,H,0,rad([[0,'#ffcf7a',.42],[.5,'#ffb050',.12],[1,'#ffb050',0]],.18,.08,.55))+rr(0,0,W,H,0,rad([[0,'#1c0818',0],[.62,'#1c0818',.05],[1,'#1c0818',.5]],.5,.42,.72));

// ---------- the counter: shelf, bag, boosters
const SLOT=143,SY=1652;
const counter=()=>rr(-20,1516,W+40,900,0,lin(['#a8683e','#6b3a24']))+rr(-20,1500,W+40,34,8,lin(['#d9965a','#a8683e']),st(e,6))+many(6,i=>line(`M0 ${1800+i*96}H${W}`,'#4a2416',4,'opacity=".35"'));
const shelf=()=>rr(14,SY-94,W-28,190,24,lin(['#c98048','#7a4426']),st(e,7))+shine(`M44 ${SY-83}H${W-44}`,5,.35)+many(7,i=>rr(540+(i-3)*SLOT*1.01-66,SY-74,134,148,12,lin(['#2a1216','#4a2622']),st('#43200f',5)))
 +SHELF.map((k,i)=>tile(k,540+(i-3)*SLOT*1.01,SY+1,130)).join('');
const bag=()=>{const b='#5a2c10',s=st(b,8);return at(el(0,176,128,20,'#1c0818','opacity=".45"')
 +letter(-34,-66,96,'#fff4da',-14)+letter(38,-62,92,'#ffd9de',12)+letter(2,-60,90,'#e2f0ff',-2)
 +p('M-92 -70C-120 40 -134 176 -84 178H84C134 176 120 40 92 -70Q0 -44 -92 -70Z',lin(['#f0c070','#c07f34']),s)+p('M-98 -92Q0 -60 98 -92L96 -54Q0 -22 -96 -54Z',lin(['#d1454f','#8d2030']),st('#4a0c1c',8))
 +rr(-58,14,116,84,8,'#fff4da',st('#8d2030',8))+line('M-52 20L0 62L52 20','#8d2030',8)+shine('M-94 0C-102 50 -106 90 -102 130',10,.4)+line('M-60 -20Q-66 0 -64 10M60 -20Q66 0 64 10',b,5,'opacity=".5"'),540,2035,1.2);};
const button=(x,y,s)=>rr(x-s/2,y-s/2+8,s,s,36,'#1c0818','opacity=".5"')+rr(x-s/2,y-s/2,s,s,36,lin(['#7d52a8','#4a2670']),st('#b98be0',4));
const badge=(x,y,n)=>c(x,y,29,lin(['#ff7aa8','#e0286e']),st('#fff',5))+text(n,x,y+12,34,'#fff','#8c1244');
const undo=(x,y)=>icon2('undo',x,y,122),icon2=(f,x,y,s)=>`<image x="${x-s/2}" y="${y-s/2}" width="${s}" height="${s}" href="${file(path.join(__dirname,'../../Assets/Games/Merge/Art/Icons',f+'.png'))}"/>`;
const small=(x,y,s,a=0)=>`<g transform="translate(${x} ${y}) rotate(${a}) scale(${s/256}) translate(-128 -119)">${T.body()}</g>`;
const takeOut=(x,y)=>small(x-40,y+30,44)+small(x,y+30,44)+small(x+40,y+30,44)+at(p('M0 -46L34 -10H15V20H-15V-10H-34Z',lin(['#8ff08a','#1fa85a']),st('#0c4a2c',7)),x,y-20,.95);
const magnet=(x,y)=>at(p('M-46 40V-8A46 46 0 0 1 46 -8V40H18V-8A18 18 0 0 0 -18 -8V40Z',lin(['#ff7a8a','#d1284a']),st('#5c0c22',7))+rr(-46,24,28,22,2,'#eef0fa',st('#5c0c22',7))+rr(18,24,28,22,2,'#eef0fa',st('#5c0c22',7))+shine('M-32 -14Q-28 -34 -10 -40',6),x,y,1.05,180);
const boosters=()=>[[106,undo,3],[286,takeOut,2],[794,magnet,1],[974,(x,y)=>icon('shuffle',x,y,126),3]].map(([x,f,n])=>button(x,2090,164)+f(x,2090)+badge(x+62,2158,n)).join('');
const bar=()=>button(100,130,124)+icon('home',100,128,88)+rr(400,76,280,108,54,lin(['#5a2f86','#34184f']),st('#b98be0',4))+text('Level 12',540,148,50)+rr(812,84,228,92,30,'#23103a',st('#b98be0',4))+icon('coin',822,130,108)+text('200',954,147,48);

const STEP=166,PX=540-5*STEP/2,PY=560;
const draw=()=>backdrop()+sign()+counter()+light()+`<filter id="soft" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="26"/></filter>`+rr(50,PY-90,980,1040,60,'#14060f','opacity=".3" filter="url(#soft)"')
 +pile.map((t,i)=>tile(left[i],PX+t.a[0]*STEP/2,PY+t.a[1]*STEP/2,STEP,!t.free)).join('')+shelf()+bag()+boosters()+bar();
draw(); // draws the tiles into the cache: svg() inside svg() would mix up the colours
const screen=svg(draw,[W,H],false,[W,H]);
for(const [f,w] of [['mock.png',W],['mock_small.png',360]])fs.writeFileSync(path.join(OUT,f),new Resvg(screen,{fitTo:{mode:'width',value:w},font:{fontFiles:[path.join(UI,'Fonts/Poppins-Bold.ttf')],loadSystemFonts:false}}).render().asPng());
console.log(`${pile.length} tiles, ${pile.filter(t=>t.free).length} free`);
