// The "Lost & Found" office of an old train station. node scene.js office.js
const {lin,rad,p,line,c,el,rr,g,at,rng}=require('./lib');const K=require('./kit');const {E,st,v,d,h,shine,find,sticker,suitcase}=K;
const W=1536,H=2048,INK='#2a1038',SH='#23093a';
let fid=0;
// The same light on everything: from the window, upper left. far 0..1 = how deep in the shade, drop = shadow on what is behind.
const lit=(q,{far=0,drop=[9,12],soft=6,sh=.5,k=1,cool=0}={})=>{const i='L'+fid++,a=1-far*.52,f=n=>n.toFixed(3);
 return `<filter id="${i}" x="-25%" y="-25%" width="160%" height="165%" color-interpolation-filters="sRGB">
<feColorMatrix in="SourceGraphic" type="matrix" values="${f(a)} 0 0 0 ${f(far*.075)} 0 ${f(a*(1-far*.12))} 0 0 ${f(far*.02)} 0 0 ${f(a*(1-far*.02))} 0 ${f(far*.11)} 0 0 0 1 0" result="G"/>
<feMorphology in="SourceAlpha" operator="erode" radius="${3.6*k}" result="N"/><feGaussianBlur in="N" stdDeviation="${4.5*k}" result="B"/><feOffset in="B" dx="${-9*k}" dy="${-10*k}" result="O"/><feComposite in="N" in2="O" operator="out" result="C"/><feFlood flood-color="${SH}" flood-opacity=".5"/><feComposite in2="C" operator="in" result="D"/>
<feOffset in="B" dx="${7*k}" dy="${8*k}" result="P"/><feComposite in="N" in2="P" operator="out" result="Q"/><feFlood flood-color="#ffe3a0" flood-opacity="${f(.5*(1-far*.75))}"/><feComposite in2="Q" operator="in" result="R"/>
<feGaussianBlur in="SourceAlpha" stdDeviation="${soft}"/><feOffset dx="${drop[0]}" dy="${drop[1]}" result="T"/><feFlood flood-color="${SH}" flood-opacity="${sh}"/><feComposite in2="T" operator="in" result="U"/>
<feMerge><feMergeNode in="U"/><feMergeNode in="G"/><feMergeNode in="D"/><feMergeNode in="R"/></feMerge></filter><g filter="url(#${i})">${q}</g>`;};
const blob=(x,y,rx,ry,o=.55)=>el(x,y,rx,ry,rad([[0,SH,o],[.55,SH,o*.75],[1,SH,0]],.5,.5,.5));
const things=[];
// o: r turn, far, find, base = half width of the contact shadow (0 = hangs), up = lies higher than its contact point
const put=(name,draw,x,y,s=1,o={})=>things.push({name,x,y,find:!!o.find,draw:()=>at((o.base?blob(8,-1,o.base*s*1.18,Math.max(9,o.base*s*.2)):'')+lit(at(draw(),0,0,s,o.r||0),o),128,128)});
const seek=(name,x,y,s,o={})=>put(name,find[name],x,y,s,{...o,find:true});
const plain=(name,draw)=>things.push({name,x:0,y:0,draw:()=>at(draw(),128,128)});
// ---------- the room
const WD=['#a35f38','#7c4126','#3c1626'];
const winPath='M70 1000V452Q70 262 280 262Q490 262 490 452V1000Z';
const train=()=>{const R=['#e2506a','#9c2450','#4a1030'];return g(
  p('M-200 40H640V64H-200Z','#5a3a66')+line('M-200 34H640','#e6c0a0',5)
  +rr(318,-112,220,118,10,v(['#4fb0a8','#1f6a78']),st('#123a4c'))+rr(310,-126,236,20,8,v(['#ffe0a0','#d99840']),st('#6b3a20',4))+[338,398,458].map(x=>rr(x,-92,42,42,5,'#fff0b0',st('#123a4c',4))).join('')+line('M318 -30H540','#ffd873',5)
  +rr(200,-150,96,150,8,v(R),st(R[2]))+rr(186,-166,124,22,9,v(['#ffe0a0','#d99840']),st('#6b3a20',4))+rr(220,-128,56,50,6,'#fff0b0',st(R[2],4))+line('M248 -128V-78',R[2],4)
  +rr(30,-104,180,82,34,v(['#5d8ed0','#2a3f86']),st('#151c4c'))+[78,130,178].map(x=>rr(x,-106,10,86,3,'#ffd873',st('#6b3a20',2.5))).join('')
  +p('M56 -102L46 -160H98L88 -102Z',v(['#5b4a80','#2a1c4c']),st('#150c30'))+rr(40,-172,64,16,6,v(['#ffe0a0','#d99840']),st('#6b3a20',4))
  +p('M138 -102Q138 -132 154 -132Q170 -132 170 -102Z',v(['#ffe79a','#dc9a28']),st('#6b3a20',4))+c(24,-66,15,'#fffbe0',st('#6b3a20',4))+c(24,-66,44,rad([[0,'#fff6c0',.8],[1,'#fff6c0',0]],.5,.5,.5))
  +p('M20 -22H300V0H-10Z',v(R),st(R[2]))+[[70,24],[134,24],[198,24],[262,24],[356,18],[404,18],[470,18]].map(([x,r])=>c(x,34-r,r,v(['#ffe0a0','#d08a38']),st('#4a1030'))+c(x,34-r,r*.35,'#4a1030')).join('')+line('M66 12H200','#f4e2ff',7),'translate(96 800) scale(.86)');};
const windowPic=()=>p(winPath,lin([[0,'#6a4aa8'],[.35,'#d86a9c'],[.62,'#ffab7c'],[.8,'#ffe2a0']]))+c(388,640,120,rad([[0,'#fffbe0',1],[.32,'#fff0a8',1],[.36,'#ffe28a',.55],[1,'#ffcf80',0]],.5,.5,.5))
 +'<clipPath id="wc"><path d="'+winPath+'"/></clipPath>'+g(
  el(180,420,90,13,'#f6a6bc','opacity=".6"')+el(400,470,80,11,'#ffc3b0','opacity=".6"')+el(140,540,70,9,'#ffc3a8','opacity=".6"')
  +p('M40 760Q130 640 240 710T520 670V1000H40Z','#a8527e')+p('M40 790Q180 710 300 760T520 740V1000H40Z','#7a3a72')
  +[[90,772,1],[126,784,.7],[452,752,1.1],[486,770,.8]].map(([x,y,s])=>at(p('M0 -74L24 0H-24Z','#57285e')+p('M0 -98L18 -40H-18Z','#57285e'),x,y,s)).join('')
  +(()=>{const L=[[166,622,15],[176,596,22],[202,570,27],[236,556,25],[232,534,32],[276,522,34],[300,494,38],[340,506,34],[356,474,42],[402,482,36],[424,452,42],[470,462,40]];return L.map(([x,y,r])=>c(x+5,y+7,r,'#d98aa8')).join('')+L.map(([x,y,r])=>c(x,y,r,'#ffe3d8')).join('')+L.map(([x,y,r])=>c(x-r*.2,y-r*.24,r*.62,'#fff8ee')).join('');})()+train()
  +rr(40,846,480,160,0,lin(['#c98a6a','#7a4460']))+line('M40 848H520','#ffe2b0',7)+line('M40 872H520','#fff0c8',4,'stroke-dasharray="26 14" opacity=".8"')
  +rr(436,700,10,150,2,'#3c1a44')+p('M424 700H458L450 668H432Z','#fff0b0',st('#3c1a44',4))+c(441,686,40,rad([[0,'#fff2b0',.7],[1,'#fff2b0',0]],.5,.5,.5)),'','clip-path="url(#wc)"');
// shelf boards: y of each floor and x of its walls
const X0=690,X1=1480,ROWS=[[600,[930,1205]],[785,[868,1062,1290]],[965,[985,1245]],[1140,[860,1090,1300]]],TOP=440,T=20;
const shelf=()=>{let q=rr(X0-26,TOP-24,X1-X0+52,760,6,lin(['#8f4f2e','#5a2a24']),st(INK,6)),y0=TOP;
 for(const [y,xs] of ROWS){const e=[X0,...xs,X1];for(let i=0;i<e.length-1;i++){const x=e[i]+(i?T/2:0),w=e[i+1]-(i<e.length-2?T/2:0)-x,hh=y-y0;
   q+=rr(x,y0,w,hh,3,lin(['#2e0f2c','#55243a']),st(INK,5))+p(`M${x} ${y0}H${x+w}L${x+w-16} ${y0+20}H${x+16}Z`,'#1d0824','opacity=".65"')+p(`M${x} ${y0}L${x+16} ${y0+20}V${y-22}L${x} ${y}Z`,'#1d0824','opacity=".55"')+p(`M${x+w} ${y0}L${x+w-16} ${y0+20}V${y-22}L${x+w} ${y}Z`,'#7a3c38','opacity=".55"')+p(`M${x} ${y}L${x+16} ${y-22}H${x+w-16}L${x+w} ${y}Z`,lin(['#74382f','#a05c3a']));}
  q+=rr(X0-4,y,X1-X0+8,T,3,lin(['#c98350','#8a4a2c']),st(INK,4))+line(`M${X0+4} ${y+5}H${X1-4}`,'#ffd9a0',3,'opacity=".5"');
  for(const x of xs)q+=line(`M${x-5} ${y0+4}V${y-3}`,'#ffd9a0',2.5,'opacity=".4"');
  y0=y+T;}
 return q+rr(X0-44,TOP-46,X1-X0+88,30,8,lin(['#d18c56','#8f4e2e']),st(INK,6))+line(`M${X0-34} ${TOP-37}H${X1+30}`,'#ffe3b0',4,'opacity=".55"');};
const board=(a,b,y0,y1,col,o)=>line(`M${a} ${y0}L${b} ${y1}`,col,4,`opacity="${o}"`);
const back=()=>{const r=rng(5);let q=rr(0,0,W,1480,0,lin([[0,'#1d3f58'],[.35,'#2d6c78'],[1,'#235062']]));
 for(let i=0;i<20;i++)q+=rr(i*80+30,60,34,1000,0,'#3f8a90','opacity=".16"');
 for(let i=0;i<20;i++)for(let j=0;j<8;j++)q+=at(p('M0 -13Q9 -4 0 13Q-9 -4 0 -13Z','#8fd0c4','opacity=".16"')+p('M-13 2Q-6 -5 0 6Q6 -5 13 2Q4 12 0 14Q-4 12 -13 2Z','#8fd0c4','opacity=".13"'),i*80+7+(j%2)*0,130+j*120+(i%2)*60);
 q+=c(290,640,620,rad([[0,'#ffc98a',.42],[1,'#ffc98a',0]],.5,.5,.5));
 // wainscot
 q+=rr(0,1040,700,410,0,lin(['#9a5836','#5e2c2a']));for(let i=0;i<9;i++)q+=rr(i*78+8,1078,62,336,5,lin(['#8a4a30','#6a3230']),st('#4a1c26',4))+line(`M${i*78+13} 1083V1404`,'#e09a62',3,'opacity=".4"');
 q+=rr(-10,1030,720,28,6,lin(['#d18c56','#8f4e2e']),st(INK,5))+rr(-10,1404,720,56,0,lin(['#7c4126','#4a1e26']),st(INK,5));
 // ceiling beam and brackets
 q+=rr(-10,-10,W+20,82,0,lin(['#7a4028','#4a1e2a']),st(INK,6))+line('M0 58H1536','#e8a468',4,'opacity=".45"')+rr(0,74,W,46,0,lin([[0,SH,.55],[1,SH,0]]));
 // floor: boards run to one point
 q+=rr(0,1456,W,600,0,lin(['#7a3f30','#b0683f','#8a4a34']));
 for(let i=-14;i<=14;i++){const x=768+i*74,z=768+i*182;q+=board(x,z,1458,2052,'#4a1c26',.6)+board(x+4,z+7,1458,2052,'#f0ac70',.22);
  for(let j=0;j<3;j++){const t=(j+r())/3,y=1458+594*t,k=t;if(r()<.75)q+=line(`M${x+(z-x)*k} ${y}H${x+(z-x)*k+74+108*k}`,'#4a1c26',4,'opacity=".55"');}}
 // window: frame, glass, sill
 q+=`<g>${p('M34 1010V452Q34 226 280 226Q526 226 526 452V1010Z',lin(['#d18c56','#96532f']),st(INK,7))}</g>`+line('M50 990V456Q50 243 280 243','#ffe3b0',5,'opacity=".6"')+windowPic();
 const bar=(D,w)=>line(D,INK,w+7)+line(D,'#b06a3e',w)+line(D,'#e9a868',w*.28,'opacity=".7" transform="translate(-2 -2)"');
 q+=p(winPath,'none',st(INK,7))+bar('M210 1000V478M350 1000V478',13)+bar('M72 478H488M72 740H488',13)+bar('M210 478Q214 380 190 296M350 478Q346 380 370 296',10)+p('M90 960V500L170 500L90 640Z','#fff','opacity=".14"')+p('M380 730L470 570V640L412 730Z','#fff','opacity=".14"');
 q+=shelf();
 return q+rr(X0-26,1160,X1-X0+52,60,0,'#2a1030');};
// ---------- letters of the sign, drawn as lines
const ABC={L:['M0 -50V0H28',34],O:['M22 -50C-4 -50 -4 0 22 0C48 0 48 -50 22 -50Z',50],S:['M32 -42C24 -54 2 -52 3 -37C4 -22 33 -28 33 -13C33 3 8 4 0 -8',40],T:['M0 -50H36M18 -50V0',42],F:['M0 0V-50H29M0 -26H24',35],U:['M0 -50V-18C0 5 36 5 36 -18V-50',44],N:['M0 0V-50L36 0V-50',44],D:['M0 0V-50H10C44 -50 44 0 10 0Z',42],'&':['M42 0L8 -36C2 -46 12 -52 19 -50C30 -46 24 -36 14 -28C-4 -16 0 0 14 0C28 0 36 -10 38 -22',48],' ':['',18]};
const word=(t,x,y,s,col,w)=>{let q='',a=0;for(const ch of t){const [D,n]=ABC[ch];if(D)q+=line(D,col,w,`transform="translate(${a} 0)"`);a+=n+10;}return at(g(q,`translate(${-(a-10)/2} 25)`),x,y,s);};
const sign=()=>line('M-250 -200V-60M250 -200V-60','#1d0824',10)+line('M-250 -200V-60M250 -200V-60','#e0a040',4,'stroke-dasharray="9 7"')+rr(-318,-66,636,132,26,v('must'),st('#5c2f0a',7))+rr(-300,-49,600,98,16,lin(['#a83058','#6e1a48']),st('#5c2f0a',5))+word('LOST & FOUND',0,3,.88,'#3c0a2c',21)+word('LOST & FOUND',0,-1,.88,'#fff0c4',12)+[[-284,0],[284,0]].map(([x,y])=>c(x,y,7,v('brass'),st('#5c2f0a',3))).join('')+shine('M-292 -58H120',5,.6);
const poster=(w,hh,a,b,art)=>rr(0,0,w,hh,3,'#fff0d0',st('#6b3a20',5))+rr(9,9,w-18,hh-18,2,lin([a,b]))+art+c(w/2,7,5,'#e0487c',st('#6e1238',2.5));
// ---------- back to front
// on the wall between window and shelf
put('clock',()=>K.clock(82),594,356,.74,{drop:[14,18],soft:9});
put('poster1',()=>poster(118,150,'#ffcf8a','#e0688a',p('M9 118L45 70L70 100L88 80L109 110V141H9Z','#6a3f8c')+c(82,48,15,'#fff3c0')+line('M18 128H100','#fff0d0',5)),534,484,.98,{r:-4,far:.12,drop:[5,7],sh:.4});
put('poster2',()=>poster(100,130,'#8fd8cc','#3a8f98',at(rr(-26,-40,52,46,8,'#c2355c')+rr(-18,-32,36,18,3,'#fff0b0')+c(-14,10,7,'#3c1a44')+c(14,10,7,'#3c1a44'),50,66)+line('M20 100H80M30 112H70','#fff0d0',5)),572,592,1,{r:3,far:.12,drop:[5,7],sh:.4});
plain('rail',()=>lit(rr(520,762,150,24,7,v('wood'),st(E('wood')))+[545,595,645].map(x=>line(`M${x} 776V792Q${x} 802 ${x+10} 798`,'#74430c',9)+line(`M${x} 776V792Q${x} 802 ${x+10} 798`,'#f0bd52',4)).join(''),{drop:[5,8]}));
put('coat',()=>K.coat('plum',330),600,802,.8,{far:.12,r:2,drop:[13,14]});
seek('pocket_watch',650,798,.98,{drop:[9,12],r:-3});
// shelf top
const on=(n,f,x,y,s,o)=>put(n,f,x,y,s,{base:46,...o});
on('case_top1',()=>suitcase(230,120,'blue',{sticker:sticker.round(4,-42,'red',-12),strap:'tan'}),812,396,1,{base:112});
on('hatbox1',()=>K.hatbox(140,74,'rasp','cream'),1012,396,1,{base:72});
on('hatbox2',()=>K.hatbox(116,56,'teal','cream'),1008,312,1,{base:0,r:-3});
on('maps',K.maps,1130,396,.86,{base:44});
on('gramophone',K.gramophone,1268,396,.98,{base:62});
on('fern',()=>K.plant(5),1420,398,.72,{base:32});
// row 1
on('hat_box3',()=>K.hatbox(130,54,'plum','cream'),770,598,1,{far:.42,base:70});
on('bowler',()=>K.bowler('dark'),768,536,.8,{far:.38,base:0,r:-5});
on('beret',()=>K.beret('red'),872,597,.82,{far:.4,base:50});
on('case_r1',()=>suitcase(176,98,'must',{strap:'brown',corners:0,sticker:sticker.flag(4,-34,8)}),1040,598,1,{far:.42,base:88});
seek('camera',1142,599,.86,{far:.22,base:48,r:0});
on('globe',K.globe,1278,598,.9,{far:.4,base:40});
seek('violin',1396,597,.9,{far:.2,r:20,base:0,drop:[10,8]});
on('bottleA',()=>K.bottle('green',92),1346,598,.8,{far:.45,base:24});
// row 2
on('books1',()=>K.booksUp([[24,104,'red'],[30,124,'teal'],[22,112,'must'],[28,96,'plum'],[24,118,'brick'],[24,104,'blue',-14]]),700,784,1,{far:.42});
on('ballA',()=>K.ball(42,'teal','cream'),916,784,1,{far:.42,base:38});
on('ballB',()=>K.ball(30,'must','rasp'),1022,784,1,{far:.46,base:28});
put('rubber_duck',find.duck,974,785,.84,{far:.2,base:42,find:true});
on('boots',()=>K.boots('must'),1118,783,.98,{far:.4,base:54});
on('boots2',()=>K.boots('red'),1212,783,.86,{far:.46,base:50});
on('basket',()=>K.yarn(27,'rasp',-34,-82)+K.yarn(30,'teal',18,-88)+K.yarn(22,'must',52,-80)+K.weave(150,74),1386,784,1,{far:.38,base:74});
// row 3
on('parcel1',()=>K.parcel(120,104),756,964,1,{far:.42,base:62,r:0});
on('parcel2',()=>K.parcel(90,60,'kraft','teal'),842,964,1,{far:.36,base:46});
seek('toy_train',915,964,.8,{far:.24,base:58});
on('vaseA',()=>K.vase('blue'),1040,964,.98,{far:.42,base:34});
on('bottleB',()=>K.bottle('plum',104),1100,962,1,{far:.46,base:26});
seek('snow_globe',1174,964,.88,{far:.24,base:42});
on('case_r3',()=>suitcase(190,84,'teal',{strap:'tan',corners:0}),1366,964,1,{far:.42,base:94});
on('parcel3',()=>K.parcel(70,34,'kraft','rasp'),1408,878,1,{far:.42,r:0});
// row 4, mostly behind the counter
on('bpA',()=>K.backpack('green'),774,1150,.9,{far:.42,base:54});
on('cbA',()=>K.carpetBag('rasp','must'),970,1150,.82,{far:.42,base:70});
on('books2',()=>K.books([[120,26,'teal'],[136,28,'red',4],[116,24,'must',-6],[124,26,'plum',2]]),1194,1146,1,{far:.42,base:62});
on('scarf1',()=>K.scarf('must','rasp',140),1240,606,.92,{base:0,far:.1,r:2});
on('ivy',()=>K.ivy([[0,0],[34,46],[22,110],[44,180],[30,250],[48,310]],1.05,4),1454,392,1,{base:0});
on('ivyB',()=>K.ivy([[0,0],[-20,26],[-12,62]],.9,9),1400,392,1,{base:0});
put('sign',sign,850,150,1,{drop:[12,18],soft:10});
// window sill
plain('sill',()=>lit(rr(14,992,536,34,8,v('wood'),st(INK,6))+line('M26 1000H530','#ffe3b0',5,'opacity=".7"'),{drop:[6,14]}));
on('cactus',()=>K.plant(4),108,1000,.62,{base:28});
on('monstera',()=>K.plant(6),452,1002,.86,{base:36});
seek('paper_crane',290,1000,.92,{base:40});
// floor behind the pile: umbrellas
on('standB',()=>K.standBack(138,160),426,1560,1,{base:80});
for(const [k,x,r,L] of [['rasp',392,-15,330],['must',420,-3,352],['blue',444,7,322],['green',470,19,340]])on('umb_'+k,()=>K.umbrella(k,L),x,1530,1,{r,base:0});
on('stand',()=>K.stand(138,160),426,1560,1,{base:0});
// ---------- the counter
plain('counter',()=>{const L=556,TY=1168,FY=1252,B=1640;let q=blob(1050,B,560,40,.8);
 q+=p(`M${L+26} ${TY+20}H${W+20}V${B}H${L+26}Z`,lin(['#a45c34','#6a302c']),st(INK,7));
 for(let i=0;i<4;i++){const x=L+66+i*236;q+=rr(x,FY+74,206,B-FY-146,8,lin(['#7f4229','#6b3230']),st('#4a1a26',5))+rr(x+20,FY+94,166,B-FY-186,6,lin(['#b56a3e','#8a4832']),st('#5c2428',4))+line(`M${x+27} ${B-104}V${FY+101}H${x+176}`,'#ffcf90',4,'opacity=".5"');}
 q+=rr(L+20,B-46,W,46,0,lin(['#6a302c','#40162a']),st(INK,6));
 q+=p(`M${L+34} ${TY}H${W+20}V${FY}H${L-6}Z`,lin(['#a9663e','#e0a064']),st(INK,6));
 q+=[[700,1190,240],[1000,1212,300],[620,1232,160],[1290,1196,200],[1230,1238,260]].map(([x,y,w])=>line(`M${x} ${y}q${w/2} -8 ${w} 0`,'#8a4a2c',3,'opacity=".4"')).join('');
 q+=rr(L-14,FY-2,W,30,8,lin(['#f0b272','#a25c36']),st(INK,6))+line(`M${L} ${FY+7}H${W}`,'#fff0c8',5,'opacity=".65"')+rr(L+28,FY+32,W,26,0,lin([[0,SH,.55],[1,SH,0]]));
 return q;});
on('banker',K.banker,642,1226,1.02,{base:52});
on('case_cat',()=>suitcase(300,74,'rasp',{lid:.62,handle:0,straps:0}),884,1236,1,{base:150});
on('blanket',()=>p('M-140 -4Q-150 -24 -120 -26H120Q150 -24 140 -4Q120 14 92 26Q60 8 24 22Q-10 34 -40 14Q-90 30 -140 -4Z',v('cream'),st(E('cream')))+line('M-128 -6Q-90 14 -44 0Q-6 18 26 8Q64 -4 94 12Q116 2 130 -8',K.PAL.teal[1],6)+line('M-126 -16H126',K.PAL.teal[1],4),884,1170,1.04,{base:0});
on('cat',K.cat,884,1162,1.02,{base:110});
on('ledger',()=>K.books([[150,26,'blue'],[136,22,'must',4]]),1100,1238,1,{base:78});
seek('teacup',1104,1190,1,{base:0});
on('typewriter',K.typewriter,1250,1236,1,{base:94});
on('phone',K.phone,1396,1240,.94,{base:62});
on('flowers',K.flowers,1476,1246,.94,{base:36});
on('bell',()=>p('M-36 -10C-36 -54 36 -54 36 -10Z',v('brass'),st(E('brass')))+rr(-44,-12,88,14,6,v('wood'),st(E('wood')))+c(0,-46,7,v('brass'),st(E('brass'),4))+shine('M-22 -26Q-16 -36 -6 -38',5,.8),742,1262,.92,{base:38});
seek('glasses',1146,1270,1.27,{base:0,drop:[5,7],r:-4});
// notice on the counter's front
put('notice',()=>rr(0,0,120,150,4,'#fff3d6',st('#7a4a26',4.5))+rr(16,18,88,16,3,'#c2355c')+line('M18 52H100M18 70H92M18 88H98M18 106H70','#c39a72',5)+at(rr(-14,-14,28,22,4,'#23908b'),88,126)+c(60,6,6,'#f0b43c',st('#7d4a0c',2.5)),1190,1352,1,{r:3,drop:[5,7],sh:.4});
// ---------- the floor in front
plain('rug',()=>{const X=890,Y=1800;return blob(X+8,Y+10,470,128,.5)+el(X,Y,440,112,lin(['#8a2450','#c23a66']),st('#4a0c30',7))+el(X,Y,404,99,'none','stroke="#ffd98a" stroke-width="9"')+el(X,Y,350,82,lin(['#2b7f86','#1f5f70']),st('#4a0c30',5))+el(X,Y,316,72,'none','stroke="#fff0c8" stroke-width="4" stroke-dasharray="16 12"')+el(X,Y,210,46,lin(['#d84c74','#a82c58']),st('#4a0c30',5))+el(X,Y,170,35,'none','stroke="#ffd98a" stroke-width="5"')+Array.from({length:12},(_,i)=>{const a=i*Math.PI/6;return at(p('M0 -9L15 0L0 9L-15 0Z','#ffd98a'),X+263*Math.cos(a),Y+59*Math.sin(a));}).join('');});
plain('pool',()=>{const f=(u,w)=>[470+u*150+w*230,1674+w*250].map(Math.round).join(' ');let q='';for(let i=0;i<3;i++)for(let j=0;j<2;j++){const a=i+.05,b=i+.93,t=j/2+.02,z=j/2+.47;q+=`M${f(a,t)}L${f(b,t)}L${f(b,z)}L${f(a,z)}Z`;}return `<filter id="pb"><feGaussianBlur stdDeviation="3"/></filter><g filter="url(#pb)">${p(q,lin([[0,'#ffe596',.55],[1,'#ffc46a',.3]]))}</g>`;});
seek('mouse',1138,1668,.96,{base:36,far:.12});
on('gcase',()=>K.guitarCase('plum'),1040,1672,.98,{r:8,base:74,drop:[18,8],soft:9});
// left pile
on('trunk',()=>suitcase(390,150,'brown',{lid:.68,strap:'must',sticker:sticker.flag(-60,-62,-8)+sticker.round(40,-58,'teal',10)}),206,1880,1,{base:200});
on('pile2',()=>suitcase(320,104,'teal',{lid:.6,sticker:sticker.star(20,-34,8)}),190,1734,1,{base:0,r:-2});
on('pile3',()=>suitcase(256,86,'must',{lid:.6,strap:'brown',handle:0}),206,1628,1,{base:0,r:3});
on('sunhat',()=>K.sunhat('rasp'),282,1538,.96,{base:0,r:7});
put('teddy_bear',find.teddy,142,1546,1.12,{base:46,find:true});
on('scarf2',()=>K.scarf('rasp','cream',170),66,1630,1,{base:0,r:4});
on('tag1',()=>K.tag(0,0,0,1.25),330,1664,1,{base:0,r:-10,drop:[4,5]});
seek('ticket',318,1820,1.08,{base:0,r:-14,drop:[5,6]});
on('ballC',()=>K.ball(48,'red','cream'),462,1846,1,{base:46});
// right: the porter's trolley
plain('trolley_back',()=>lit(line('M1500 1880V1420Q1500 1384 1464 1384H1454','#74430c',20)+line('M1500 1880V1420Q1500 1384 1464 1384H1454','#f0bd52',9),{}));
on('tr_case1',()=>suitcase(300,170,'plum',{sticker:sticker.round(0,-108,'must',12)+sticker.flag(-26,-60,-10)+sticker.star(34,-48)}),1330,1856,1,{base:0});
on('tr_case2',()=>suitcase(236,96,'red',{lid:.6,strap:'cream'}),1340,1685,1,{base:110,r:-3});
on('cap',K.cap,1296,1576,.92,{base:0,r:-8});
on('cage',K.cage,1424,1580,.86,{base:60});
on('tr_bag',()=>K.carpetBag('teal','must'),1200,1858,.94,{base:0});
plain('trolley',()=>blob(1330,1930,260,26,.7)+lit(rr(1096,1854,420,30,8,v('wood'),st(INK,6))+line('M1108 1862H1500','#ffe3b0',4,'opacity=".6"')+[1156,1452].map(x=>c(x,1908,30,v('dark'),st('#1d1236',6))+c(x,1908,15,v('brass'),st(E('brass'),4))+c(x,1908,4,'#74430c')).join(''),{}));
seek('whistle',1290,1962,.98,{base:44,far:.16,r:-4,drop:[5,7]});
seek('binoculars',1158,1968,.92,{base:52});
seek('roller_skate',640,1700,1,{base:52});
seek('key',452,1690,1.06,{r:74,base:0,drop:[4,5]});
// open suitcase in front
on('ball2',()=>K.ball(34,'must','plum'),856,1968,1,{base:34});
on('open_back',K.openBack,650,2016,1,{base:178});
on('cloth1',()=>K.cloth(140,58,'teal','cream'),586,1942,1,{base:0,r:-5});
on('cloth2',()=>K.cloth(120,52,'must','cream'),712,1944,1,{base:0,r:6});
on('sock',()=>K.sock('plum','must'),742,1912,.8,{base:0,r:18});
seek('mitten',636,1948,.96,{r:-12,base:0,drop:[6,8]});
on('open_front',K.openFront,650,2016,1,{base:0});
on('scarf3',()=>K.scarf('blue','cream',74),540,1938,1,{base:0,r:5});
seek('feather',344,1968,1.05,{base:0,drop:[5,7]});
// ---------- the light over everything
plain('light',()=>`<filter id="bl" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="16"/></filter>`
 +`<g filter="url(#bl)">${p('M110 330L210 300L900 1760L560 1800Z',lin([[0,'#ffd98a',.36],[.6,'#ffc266',.17],[1,'#ffdc90',0]]))}${p('M350 300L470 400L1290 1700L1010 1760Z',lin([[0,'#ffd98a',.3],[.6,'#ffc266',.14],[1,'#ffdc90',0]]))}</g>`
 +c(642,1100,250,rad([[0,'#fff0a8',.34],[.4,'#ffd670',.14],[1,'#ffd670',0]],.5,.5,.5))
 +(()=>{const r=rng(11);let q='';for(let i=0;i<46;i++){const t=r();q+=c(200+t*760+r()*220,360+t*1250+r()*120,1.6+r()*2.6,'#fff3c8',`opacity="${(.25+r()*.5).toFixed(2)}"`);}return q;})()
 +rr(0,0,W,H,0,rad([[0,'#1c0638',0],[.6,'#1c0638',.03],[1,'#1c0638',.58]],.46,.52,.72)));
module.exports={name:'office',size:[W,H],back,things};
if(require.main===module)console.log(things.length,'things,',things.filter(t=>t.find).length,'to find');
