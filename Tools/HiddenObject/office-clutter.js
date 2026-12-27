// Everything in the office that never changes, from the wall to the front. [x, what, size, how deep in the shade (.5 = the back row of a shelf)]
const {lin,rad,p,line,c,el,rr,g,at}=require('./lib');const K=require('./kit'),C=require('./clutter');const {E,P,st,v,h,shine,sticker,suitcase}=K;const {many}=require('./finds');
module.exports=({on,put,plain,sh,poster1,poster2,poster3,notice,sign,lit,blob,INK,SH,wood3,word})=>{
const cs=(w,H,k,o)=>()=>suitcase(w,H,k,o),up=l=>()=>at(K.booksUp(l),-l.reduce((n,b)=>n+b[0]+1,0)/2,0),flat=l=>()=>K.books(l),bot=(k,H)=>()=>K.bottle(k,H),box=(...a)=>()=>K.hatbox(...a),par=(...a)=>()=>K.parcel(...a),I=(k)=>()=>C.shop(k),V=k=>()=>K.vase(k),B=k=>()=>K.boots(k),call=(n,...a)=>()=>C[n](...a);
// ---------- hanging from the ceiling and on the walls
put('plane',()=>line('M-20 -70L-6 -190M70 -70L56 -190','#e0b070',3.5)+at(C.plane(),0,0,1,-7),245,250,1.12,{z:1300,drop:[22,30],soft:10,sh:.35});
put('sign',sign,2010,205,1.08,{z:1800,drop:[14,22],soft:10});
put('kite',C.kite,1440,250,1.02,{z:1100,r:14,drop:[10,14]});
put('por1',()=>C.portrait('teal'),2540,362,1.1,{z:1100,r:-3,drop:[6,9]});put('sea1',C.seascape,2690,330,.95,{z:1100,r:2,drop:[6,9]});
put('por2',()=>C.portrait('plum'),1240,1690,1,{z:1100,far:.1,drop:[6,9]});
plain('rail',1300,()=>lit(rr(988,1096,308,28,8,v('wood'),st(E('wood')))+line('M1000 1103H1280','#ffd9a0',3.5,'opacity=".5"')+[1030,1096,1170,1246].map(x=>line(`M${x} 1112V1132Q${x} 1146 ${x+13} 1140`,'#74430c',11)+line(`M${x} 1112V1132Q${x} 1146 ${x+13} 1140`,'#f0bd52',5)).join(''),{drop:[5,9]}));
put('coat1',()=>K.coat('plum',330),1034,1146,1.02,{z:1310,r:2,far:.08,drop:[13,14]});put('coat2',()=>K.coat('must',300),1246,1144,1,{z:1311,r:-2,far:.12,drop:[13,14]});
plain('ladder',1950,()=>{const a=[2560,1664],b=[2646,392],w=104,n=9;let q='';for(let i=1;i<n;i++){const t=i/n,x=a[0]+(b[0]-a[0])*t,y=a[1]+(b[1]-a[1])*t;q+=line(`M${x} ${y}h${w}`,E('wood'),19)+line(`M${x} ${y-1}h${w}`,P('wood')[0],10);}for(const d of [0,w])q+=line(`M${a[0]+d} ${a[1]}L${b[0]+d} ${b[1]}`,E('wood'),27)+line(`M${a[0]+d} ${a[1]}L${b[0]+d} ${b[1]}`,'#b87040',18)+line(`M${a[0]+d-4} ${a[1]}L${b[0]+d-4} ${b[1]}`,'#f0b272',4,'opacity=".7"');return lit(q,{drop:[20,16],soft:8});});
// the board over the door, and what hangs beside it
plain('doorboard',1500,()=>lit(rr(3400,470,660,26,6,wood3(),st(INK,6))+line('M3412 478H4046','#ffe3b0',4,'opacity=".6"')+[3470,3990].map(x=>p(`M${x-9} 496H${x+9}V548Q${x} 560 ${x-9} 548Z`,v('wood'),st(E('wood'),4))).join(''),{drop:[8,18],soft:8}));
for(const [x,f,s=1,r=0] of [[3462,C.milkCan,1],[3560,box(130,64,'plum','cream','must'),1],[3668,C.trophy,1.1],[3768,()=>C.sled(),0.01],[3790,C.radio,1.05],[3900,C.bottleShip,.9],[4005,call('jug','cream'),1]])if(s>.1)on(f,x,468,s,{r,z:1510,base:44,far:.06});
put('skis',C.skis,4040,1420,1.16,{z:1400,far:.12,drop:[16,12]});put('snow',()=>C.racket('rasp'),3992,1480,1,{z:1401,r:-7,far:.12,drop:[12,12]});
put('poster3',poster3,3978,1540,.9,{z:1400,far:.16,r:2,drop:[5,7],sh:.4});
on(C.broom,4048,2150,1.25,{z:2140,r:3,base:34,far:.14});
// ---------- on top of the shelf
sh(514,[[1372,cs(230,118,'teal',{sticker:sticker.star(4,-42,8)}),.92,.05],[1530,box(136,74,'must','cream'),1,.05],[1600,()=>C.lantern('red'),.92,.05],[1700,C.sewing,.95,.05],[1846,K.gramophone,.92,.05],[1960,()=>K.vase('rasp'),.95,.05],[2052,K.globe,.98,.05],[2160,call('files',['plum','teal','red']),.9,.05],[2290,C.accordion,.95,.05],[2420,()=>K.plant(5),.8,.05],[2510,C.trophy,.95,.05]]);
put('top1',box(116,54,'rasp','cream','teal'),1526,427,1,{z:1701,base:0,r:-3,far:.05});
put('ivy',()=>K.ivy([[0,0],[34,46],[22,110],[44,180],[30,250],[48,310],[36,380]],1.1,4),2696,520,1,{z:1960,base:0,far:.1});put('ivyB',()=>K.ivy([[0,0],[-20,26],[-12,62],[-30,120]],.95,9),2660,520,1,{z:1960,base:0,far:.1});
put('ivyC',()=>K.ivy([[0,0],[-26,40],[-14,100],[-34,170],[-22,240]],1,6),1300,522,1,{z:1710,base:0,far:.08});
// ---------- the shelf
const R=[780,985,1190,1395,1610];
sh(R[0],[ // hats' boxes and music | toys | travel | instruments
 [1370,box(120,70,'plum','cream'),1,.52],[1480,box(130,96,'teal','must'),1,.52],[1590,C.drum,1,.5],[1400,call('robot','teal'),.92],
 [1700,C.house,1.05,.5],[1800,C.nut,.9,.5],[1932,call('horse'),.62,.5],[1746,C.blocks,.9],[1880,C.top,1.05],[1968,C.football,.86],
 [2080,cs(150,120,'brown',{strap:'must',corners:0}),1,.52],[2260,cs(150,100,'red',{strap:'cream',corners:0}),1,.52],[2168,C.telescope,.86,.5],[2080,C.mirror,.001],[2290,call('cushion','teal'),.85],
 [2395,C.tuba,.66,.5],[2520,C.accordion,.8,.52],[2640,C.drum,.95,.5],[2452,C.trumpet,.9],[2610,C.shell,.8]].filter(a=>a[2]>.1));
sh(R[1],[ // books | parcels | bottles | boots | wool
 [1400,up([[24,130,'red'],[30,150,'teal'],[22,138,'must'],[28,120,'plum'],[24,146,'brick'],[26,132,'blue']]),1,.5],[1512,up([[28,140,'green'],[24,150,'rasp'],[30,126,'cream']]),1,.5],[1500,flat([[104,24,'plum'],[96,22,'must',4],[108,26,'teal',-3]]),1],
 [1640,par(120,120),1,.5],[1756,par(110,92,'kraft','teal'),1,.5],[1612,()=>C.parcel34(82,56,46,'cream','rasp'),1],[1800,par(74,52,'cream','blue'),1],
 [1910,bot('green',122),1,.5],[1965,bot('plum',134),1,.5],[2022,V('blue'),1.05,.5],[2090,bot('must',116),1,.5],[1900,call('jar','rasp'),.86],[2114,call('jug','cream'),.86],
 [2215,B('must'),1,.48],[2330,B('red'),1,.48],[2390,call('shoes','brown'),.86],[2212,call('shoes','plum'),.84],
 [2490,call('linen',['blue','cream','rasp','must','teal']),.98,.5],[2620,()=>K.yarn(27,'rasp',-34,-82)+K.yarn(30,'teal',18,-88)+K.yarn(22,'must',52,-80)+K.weave(150,74),.95,.45]]);
sh(R[2],[ // kitchen | machines | paper | glass
 [1350,V('teal'),1.05,.5],[1430,call('teapot','rasp'),1,.48],[1540,call('jug','teal'),1,.5],[1640,C.milkCan,1,.5],[1395,call('jar','must',0),.8],[1590,C.candle,1],
 [1770,C.radio,1,.5],[1890,C.fan,.98,.48],[1945,call('alarm','red'),.98],[1832,call('lantern','teal'),.78],
 [2030,call('files',['red','teal','must','plum']),1,.5],[2180,call('papers',9),1,.5],[2320,call('files',['blue','brick']),1,.5],[2090,call('letters','rasp'),.9],[2350,C.stamp,1],[2270,C.ink,.86],
 [2440,V('must'),1,.5],[2524,bot('blue',128),1,.5],[2590,C.mirror,.98,.46],[2665,bot('green',110),1,.5],[2560,call('jar','teal'),.86]]);
sh(R[3],[ // games | cloth | cases | toys | plants
 [1370,C.abacus,.95,.5],[1484,C.rocket,.98,.5],[1346,C.chess,.88],[1500,C.cards,.95],
 [1610,call('linen',['rasp','cream','teal','plum','must','blue']),1,.5],[1740,call('roll','teal'),.95,.5],[1838,call('cushion','rasp'),.95,.5],[1742,call('roll','must','rasp'),.82],
 [1990,cs(170,112,'green',{strap:'tan',corners:0,sticker:sticker.flag(0,-36,8)}),1,.5],[2130,cs(110,130,'plum',{strap:'must',corners:0}),1,.5],[2140,par(88,50,'kraft','red'),1],
 [2270,call('boat','red'),1,.5],[2380,I('ribbon_5'),.72,.5],[2440,call('nut'),.82,.5],[2330,C.pinwheel,.9],[2250,()=>K.ball(28,'must','rasp'),1],
 [2540,()=>K.plant(6),.7,.45],[2640,I('honey_4'),.72,.46],[2560,I('can'),.52]]);
sh(R[4],[ // mostly behind what stands on the counter
 [1370,()=>K.backpack('green'),1.05,.5],[1500,()=>K.carpetBag('rasp','must'),.95,.5],[1660,()=>K.backpack('blue'),1,.5],[1740,V('plum'),.9,.5],
 [1850,flat([[120,26,'teal'],[136,28,'red',4],[116,24,'must',-6],[124,26,'plum',2]]),1,.5],[1980,call('files',['must','rasp','teal']),1,.5],[2058,bot('must',110),1,.5],
 [2190,()=>C.crate(150,96,40),1,.5],[2350,()=>K.carpetBag('teal','must'),.95,.5],[2480,cs(150,110,'blue',{strap:'tan',corners:0}),1,.5],[2630,()=>K.backpack('rasp'),1,.5]]);
// ---------- the window
on(()=>K.plant(4),262,1476,.8,{z:1515,base:28});on(I('plant_7'),420,1484,.92,{z:1515,base:32});
on(()=>K.plant(6),770,1480,.82,{z:1490,base:34});on(()=>K.vase('teal'),900,1480,1,{z:1490,base:34});on(()=>C.boat('must'),610,1480,.9,{z:1489,base:46});
// ---------- the bench and what waits on it
plain('bench',2100,()=>{let q=blob(500,2216,500,34,.7),leg=x=>line(`M${x} 1650V2210M${x} 1950H${x+44}V2210`,'#1d1236',26)+line(`M${x} 1650V2210M${x} 1950H${x+44}V2210`,'#5d4a80',12)+line(`M${x+4} 2060Q${x+40} 2060 ${x+40} 2100`,'#1d1236',9)+line(`M${x} 1800Q${x+76} 1800 ${x+66} 1880Q${x+56} 1916 ${x+34} 1890`,'#1d1236',19)+line(`M${x} 1800Q${x+76} 1800 ${x+66} 1880Q${x+56} 1916 ${x+34} 1890`,'#5d4a80',8);
 q+=[1650,1722,1794].map((y,i)=>rr(66,y,866,54,8,wood3(),st(INK,6))+C.grain(90,y+6,820,42,i+41,'#5c2418',.45)+line(`M80 ${y+9}H916`,'#ffe3b0',4,'opacity=".5"')).join('');
 q+=p('M70 1894H930L956 1952H44Z',lin(['#a9663e','#dc9a62']),st(INK,6))+C.grain(80,1900,840,46,55,'#6b3020',.45)+rr(40,1950,920,26,6,lin(['#f0b272','#a25c36']),st(INK,6))+line('M54 1958H944','#fff0c8',4,'opacity=".6"');
 return lit(q+leg(80)+leg(882),{drop:[12,16],soft:8});});
on(()=>K.carpetBag('plum','must'),190,1942,1.05,{z:2104,base:70});on(call('cushion','teal'),850,1946,1.15,{z:2104,base:56,r:-6});on(()=>K.backpack('green'),610,1942,1.2,{z:2103,base:56});on(call('papers',4),745,1944,.9,{z:2104,base:44});
on(call('duffel','brick','cream'),250,2222,1.05,{z:2110,base:96,far:.42});on(()=>C.crate(150,120,50),470,2214,1,{z:2110,base:80,far:.45});on(B('teal'),640,2220,1.1,{z:2110,base:60,far:.4});on(()=>K.weave(140,90),800,2214,1,{z:2110,base:70,far:.44});
// ---------- between bench and counter
on(()=>C.mannequin('cream'),1072,2330,1.62,{z:2240,base:40});
on(C.bucket,1168,2352,1.05,{z:2352,base:36});
// ---------- on the counter
on(K.banker,1300,1744,1.12,{z:2004,base:52});on(call('files',['blue','rasp']),1420,1706,.95,{z:2002,base:44});on(flat([[150,26,'blue'],[136,22,'must',4]]),1500,1764,1,{z:2010,base:78});
put('blanket',()=>p('M-140 -4Q-150 -24 -120 -26H120Q150 -24 140 -4Q120 14 92 26Q60 8 24 22Q-10 34 -40 14Q-90 30 -140 -4Z',v('cream'),st(E('cream')))+line('M-128 -6Q-90 14 -44 0Q-6 18 26 8Q64 -4 94 12Q116 2 130 -8',K.PAL.teal[1],6)+line('M-126 -16H126',K.PAL.teal[1],4),1690,1752,1.05,{z:2005,base:0});
on(K.typewriter,1990,1756,1.08,{z:2010,base:94});on(K.phone,2170,1760,1.02,{z:2010,base:62});on(C.stamp,2262,1766,1,{z:2011,base:30});on(C.ink,1868,1734,.95,{z:2003,base:30});
on(call('letters','teal'),2330,1764,1,{z:2010,base:50});on(K.flowers,2400,1740,1,{z:2003,base:36});
on(C.stoveTop,2560,1758,1,{z:2005,base:70});put('kettle',C.kettle,2560,1704,1,{z:2006,base:0});on(call('teapot','teal'),2690,1764,.98,{z:2010,base:50});
plain('anim_steam',2290,()=>`<filter id="sf" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="7"/></filter><g filter="url(#sf)" opacity=".62">`+[[2650,1580,13],[2662,1548,18],[2650,1510,23],[2670,1468,27],[2652,1424,25],[2672,1384,19],[2660,1354,12]].map(([x,y,r])=>c(x,y,r,'#fff4ea')).join('')+'</g>',{turn:[2650,1596]});
on(()=>p('M-36 -10C-36 -54 36 -54 36 -10Z',v('brass'),st(E('brass')))+rr(-44,-12,88,14,6,v('wood'),st(E('wood')))+c(0,-46,7,v('brass'),st(E('brass'),4))+shine('M-22 -26Q-16 -36 -6 -38',5,.8),1400,1766,1,{z:2012,base:38});
// the counter's front
put('notice',notice,2480,2008,1.1,{z:2002,r:3,drop:[5,7],sh:.4});
plain('washline',2002,()=>lit(C.cord(1270,1836,1740,1836,34)+at(K.sock('plum','must'),1330,1950,.98,8)+at(K.sock('teal','cream'),1690,1950,.98,-6)+[1330,1690].map(x=>rr(x-6,1848,12,30,3,v('tan'),st(E('tan'),3))).join(''),{drop:[10,12]}));
// ---------- the floor before the counter
on(()=>K.guitarCase('plum'),1236,2440,1.3,{r:-9,base:70,z:2420,drop:[18,10],soft:9});
on(()=>C.crate(150,120,90),2140,2440,1.05,{z:2430,base:100});on(call('roll','rasp'),2150,2316,1,{z:2431,base:0});
on(C.bicycle,2490,2470,1.08,{z:2470,base:0,drop:[16,8]});
plain('rug',2360,()=>{const X=2090,Y=2690;return blob(X+8,Y+12,690,190,.5)+el(X,Y,650,170,lin(['#8a2450','#c23a66']),st('#4a0c30',8))+many(44,i=>{const a=i*Math.PI/22;return line(`M${X+652*Math.cos(a)} ${Y+171*Math.sin(a)}l${12*Math.cos(a)} ${7*Math.sin(a)}`,'#ffd98a',6);})+el(X,Y,600,152,'none','stroke="#ffd98a" stroke-width="11"')+el(X,Y,520,126,lin(['#2b7f86','#1f5f70']),st('#4a0c30',6))+el(X,Y,474,112,'none','stroke="#fff0c8" stroke-width="5" stroke-dasharray="20 14"')+el(X,Y,310,70,lin(['#d84c74','#a82c58']),st('#4a0c30',6))+el(X,Y,254,54,'none','stroke="#ffd98a" stroke-width="6"')+many(14,i=>{const a=i*Math.PI/7;return at(p('M0 -13L22 0L0 13L-22 0Z','#ffd98a',st('#4a0c30',3))+c(0,0,4,'#c23a66'),X+392*Math.cos(a),Y+90*Math.sin(a));})+many(6,i=>{const a=i*Math.PI/3;return at(p('M0 -11Q14 -8 18 0Q14 8 0 11Q-14 8 -18 0Q-14 -8 0 -11Z','#ffd98a'),X+150*Math.cos(a),Y+30*Math.sin(a));})+at(p('M0 -20L30 0L0 20L-30 0Z','#2b7f86',st('#ffd98a',5)),X,Y);});
plain('pool',2361,()=>{const f=(u,w)=>[1560+u*240+w*330,2520+w*330].map(Math.round).join(' ');let q='';for(let i=0;i<3;i++)for(let j=0;j<2;j++){const a=i+.05,b=i+.93,t=j/2+.02,z=j/2+.47;q+=`M${f(a,t)}L${f(b,t)}L${f(b,z)}L${f(a,z)}Z`;}return `<filter id="pb"><feGaussianBlur stdDeviation="4"/></filter><g filter="url(#pb)">${p(q,lin([[0,'#ffe596',.42],[1,'#ffc46a',.22]]))}</g>`;});
on(()=>C.trunk(250,140,'blue',{strap:'must',sticker:sticker.star(0,-50,8)}),1500,2452,1.08,{z:2430,base:130});on(()=>C.parcel34(130,76,70,'kraft','rasp'),1480,2300,1.05,{z:2431,base:0});on(par(78,46,'cream','teal'),1500,2212,1,{z:2432,base:0,r:-4});
on(()=>C.milkCan(),1690,2430,1.2,{z:2425,base:46});on(call('sack','cream','#c2355c'),1810,2440,1.12,{z:2436,base:76});on(()=>K.maps(),1950,2440,1.3,{z:2437,base:44});
on(C.chair,2860,2530,1.36,{z:2520,base:60});on(flat([[120,26,'teal'],[130,28,'red',4],[110,24,'must',-6]]),2856,2404,1.05,{z:2521,base:0});
on(box(150,84,'rasp','cream'),3080,2330,1.15,{z:2300,base:80});on(box(130,66,'teal','must','rasp'),3074,2214,1.1,{z:2301,base:0,r:-2});
on(C.radio,2890,2210,1.05,{z:2180,base:72});on(()=>C.jar('teal'),3180,2380,1.15,{z:2340,base:36});
on(()=>C.portrait('brick'),1760,2350,1.5,{z:2345,r:-5,base:44});on(C.seascape,1990,2342,1.3,{z:2344,r:3,base:66});
on(()=>C.fan(),720,2330,1.15,{z:2260,base:44});on(call('files',['plum','must','teal']),860,2320,1.05,{z:2250,base:60});on(()=>C.alarm('must'),600,2360,1,{z:2300,base:36});
on(()=>C.crate(150,96,80,'must'),330,2400,1.15,{z:2380,base:90});on(call('teapot','plum'),330,2262,1.05,{z:2381,base:0});on(C.candle,205,2440,1.1,{z:2440,base:30});
// ---------- the pile on the left
on(C.horse,800,2560,1.32,{z:2560,base:120});
on(()=>C.trunk(430,190,'brown',{strap:'must',sticker:sticker.flag(-60,-72,-8)+sticker.round(50,-64,'teal',10)}),250,2960,1.08,{z:2900,base:250});
on(()=>C.trunk(330,130,'teal',{sticker:sticker.star(20,-44,8)}),230,2756,1.08,{z:2901,base:0,r:-1.5});
on(cs(280,100,'must',{lid:.6,strap:'brown',handle:0,sticker:sticker.flag(10,-36,6)}),236,2616,1.08,{z:2902,base:0,r:2});
on(()=>K.carpetBag('rasp','cream'),540,2900,1.2,{z:2905,base:84,r:4});on(()=>K.tag(0,0,0,1.25),420,2792,1.1,{z:2903,base:0,r:-10,drop:[4,5]});
on(()=>C.barrel(),60,2520,1.15,{z:2600,base:66});
on(()=>K.ball(54,'red','cream'),668,2968,1.15,{z:2968,base:50});on(C.rope,790,2900,1.15,{z:2890,base:60});
on(()=>C.crate(200,140,120),900,3010,1.15,{z:2980,base:130});on(I('flower_8'),900,2848,.94,{z:2981,base:0});
on(C.easel,1010,2790,1.75,{z:2700,base:60});on(()=>C.bucket('teal'),1130,2836,1.15,{z:2810,base:36});
on(()=>K.weave(150,84),620,2700,1.2,{z:2690,base:74});on(()=>K.yarn(30,'rasp',-34,0)+K.yarn(34,'teal',22,-6)+K.yarn(24,'must',60,4),620,2596,1.15,{z:2689,base:0});
on(call('jug','cream'),560,2560,1.15,{z:2566,base:40});on(call('lantern','red'),470,2560,1.35,{z:2570,base:40});
on(cs(210,84,'rasp',{lid:.6,strap:'cream',sticker:sticker.flag(0,-32,6)}),1290,3036,1.2,{z:3005,base:104});on(call('robot','teal'),1230,2934,1.15,{z:3006,base:0,r:-4});on(C.shell,1376,2936,1,{z:3006,base:0});
on(flat([[150,30,'plum'],[160,32,'teal',5],[140,28,'red',-8],[150,30,'must',4]]),3010,3040,1.2,{z:3004,base:80});on(call('alarm','teal'),3010,2896,1.15,{z:3005,base:0});
on(()=>K.weave(170,100),3270,3040,1.2,{z:3003,base:86});on(()=>C.pinwheel(),3210,2960,1.35,{z:3002,base:0,r:-14});on(()=>C.boat('red'),3300,2948,1.05,{z:3002,base:0,r:8});
on(()=>K.ball(40,'blue','must'),3440,3040,1.2,{z:3012,base:36});
// ---------- before the rug
on(C.picnic,1840,3000,1.22,{z:2990,base:80});on(call('cushion','must'),2060,3020,1.2,{z:2995,base:64,r:-5});on(C.drum,2380,3016,1.2,{z:3000,base:70});
on(call('duffel','teal','cream'),2620,2990,1.2,{z:2985,base:104});on(C.football,2790,3030,1.1,{z:3010,base:44});
// ---------- the trolley
plain('trolley_back',2740,()=>lit(line('M3640 2740V2130Q3640 2084 3594 2084H3574','#74430c',27)+line('M3640 2740V2130Q3640 2084 3594 2084H3574','#f0bd52',13),{drop:[14,10]}));
on(()=>C.trunk(360,200,'plum',{strap:'cream',sticker:sticker.round(0,-128,'must',12)+sticker.flag(-26,-60,-10)+sticker.star(44,-48)}),3380,2716,1.05,{z:2750,base:0});
on(()=>C.trunk(290,116,'red',{strap:'cream'}),3350,2492,1.05,{z:2752,base:120,r:-1.5});
on(cs(230,88,'blue',{lid:.6,strap:'tan'}),3330,2342,1.08,{z:2754,base:0,r:2});
on(()=>K.carpetBag('green','must'),3080,2720,1.15,{z:2756,base:0});on(K.cage,3580,2494,1.05,{z:2756,base:60});
plain('trolley',2760,()=>blob(3320,2836,400,34,.7)+lit(rr(2960,2716,720,42,8,v('wood'),st(INK,7))+C.grain(2976,2722,690,30,77,'#5c2418',.5)+line('M2976 2726H3660','#ffe3b0',5,'opacity=".6"')+[3060,3560].map(x=>c(x,2796,44,v('dark'),st('#1d1236',8))+c(x,2796,25,'none',st('#cfc2ea',4))+many(6,i=>line('M0 0V-24','#cfc2ea',4,`transform="translate(${x} 2796) rotate(${i*60})"`))+c(x,2796,10,v('brass'),st(E('brass'),4))).join(''),{drop:[12,14]}));
// ---------- the door corner
on(()=>K.standBack(150,190),3420,2330,1,{z:2320,base:86});on(()=>C.cane('brown'),3380,2300,1.25,{z:2321,r:-12,base:0});on(C.net,3400,2300,1.3,{z:2321,r:-5,base:0});on(()=>C.cane('dark',1),3440,2300,1.2,{z:2321,r:6,base:0});on(C.hockey,3452,2310,1.18,{z:2321,r:13,base:0});
on(()=>K.stand(150,190,'must'),3420,2330,1,{z:2330,base:0});
on(()=>C.crate(190,130,110),3850,2350,1.1,{z:2340,base:120});on(C.milkCan,4010,2330,1.2,{z:2341,base:46});on(()=>C.parcel34(120,84,70,'kraft','teal'),3830,2196,1.05,{z:2342,base:0});on(par(96,56,'cream','rasp'),3856,2082,1,{z:2343,base:0,r:-3});
on(()=>C.sack('cream'),4000,2560,1.35,{z:2560,base:80});on(()=>C.sack('kraft','#2f6a9c'),3850,2610,1.2,{z:2610,base:80});
on(()=>C.trunk(330,180,'green',{strap:'tan',sticker:sticker.round(20,-60,'red',-10)+sticker.star(-50,-70,8)}),3890,3010,1.12,{z:3000,base:200});
on(()=>C.crate(170,110,90),3880,2784,1.05,{z:3001,base:0});on(C.tuba,3640,3030,1.12,{z:3010,base:60,r:-6});
on(()=>K.plant(5),3870,2626,.95,{z:3002,base:0});
on(()=>K.vase('blue'),3700,2330,1.5,{z:2325,base:34});on(I('flower_8'),3700,2200,1,{z:2324,base:0});on(()=>K.ball(36,'must','plum'),3760,2480,1.1,{z:2480,base:32});
on(call('letters','teal'),3160,2968,1.15,{z:2900,base:50});on(call('shoes','brown'),2760,2600,1.25,{z:2590,base:50});
// ---------- the wardrobe: on it and in it (all behind the boarded doors)
on(cs(220,110,'brick',{strap:'cream',sticker:sticker.flag(0,-40,-8)}),3200,602,1,{z:1520,base:100});on(box(140,72,'blue','cream'),2905,612,1,{z:1520,base:70});on(call('roll','plum','must'),3066,596,1.05,{z:1521,base:60});on(call('duffel','teal','cream'),3220,496,.9,{z:1522,base:0});
const w=(f,x,y,s,o)=>on(f,x,y,s,{z:1600,far:.34,...o});
w(box(130,74,'teal','cream','rasp'),2910,952,1);w(call('linen',['cream','rasp','blue']),3180,952,1);
[['brick',2890,300],['blue',2976,330],['green',3150,290],['cream',3250,320]].forEach(([k,x,L],i)=>put('hung'+i,()=>K.coat(k,L),x,1016,1.05,{z:1601,far:.4,r:i%2?2:-2,drop:[12,10]}));
w(B('brown'),2890,1592,1);w(call('shoes','red'),3230,1594,1);w(call('linen',['teal','must','plum','cream']),2900,1792,1);w(call('cushion','rasp'),3226,1792,1);w(cs(200,120,'plum',{strap:'must',corners:0}),2960,2026,1);w(()=>K.weave(150,90),3200,2026,1);
};
