// The lost property office of a small station: "Where's My Umbrella?". node scene.js office.js
// Order of the file: the room, what can change (parts, repairs, lamps, cat, movement), fixed clutter from the wall to the front, the places of the things.
const {lin,rad,p,line,c,el,rr,g,at,rng,lit}=require('./lib');const K=require('./kit'),C=require('./clutter');const {E,P,st,v,d,h,shine,sticker,suitcase}=K;
const {things,by,many,clip}=require('./finds');
const W=4096,H=3072,INK='#2a1038',SH='#23093a';
const blob=(x,y,rx,ry,o=.55)=>el(x,y,rx,ry,rad([[0,SH,o],[.55,SH,o*.75],[1,SH,0]],.5,.5,.5));
const items=[];
// Something at x,y. o: r turn, far 0..1 in the shade, base = half width of the contact shadow (0 = none), z = its place in the order (else y), and conditions
const put=(name,draw,x,y,s=1,{r=0,base=0,far=0,drop=[8,11],soft=5,sh=.5,z=y,...o}={})=>items.push({name,z,...o,draw:()=>at((base?blob(8,-1,base*s*1.18,Math.max(9,base*s*.2)):'')+lit(at(draw(),0,0,s,r),{far,drop,soft,sh}),x,y)});
const plain=(name,z,draw,o={})=>items.push({name,z,...o,draw});
const wood3=lin.bind(null,['#d18c56','#8f4e2e']);
// ---------- the room
const winPath='M120 1470V600Q120 330 520 330Q920 330 920 600V1470Z';
const train=()=>{const R=['#e2506a','#9c2450','#4a1030'];return g(
  p('M-200 40H640V64H-200Z','#5a3a66')+line('M-200 34H640','#e6c0a0',5)
  +rr(318,-112,220,118,10,v(['#4fb0a8','#1f6a78']),st('#123a4c'))+rr(310,-126,236,20,8,v(['#ffe0a0','#d99840']),st('#6b3a20',4))+[338,398,458].map(x=>rr(x,-92,42,42,5,'#fff0b0',st('#123a4c',4))).join('')+line('M318 -30H540','#ffd873',5)
  +rr(200,-150,96,150,8,v(R),st(R[2]))+rr(186,-166,124,22,9,v(['#ffe0a0','#d99840']),st('#6b3a20',4))+rr(220,-128,56,50,6,'#fff0b0',st(R[2],4))+line('M248 -128V-78',R[2],4)
  +rr(30,-104,180,82,34,v(['#5d8ed0','#2a3f86']),st('#151c4c'))+[78,130,178].map(x=>rr(x,-106,10,86,3,'#ffd873',st('#6b3a20',2.5))).join('')
  +p('M56 -102L46 -160H98L88 -102Z',v(['#5b4a80','#2a1c4c']),st('#150c30'))+rr(40,-172,64,16,6,v(['#ffe0a0','#d99840']),st('#6b3a20',4))
  +p('M138 -102Q138 -132 154 -132Q170 -132 170 -102Z',v(['#ffe79a','#dc9a28']),st('#6b3a20',4))+c(24,-66,15,'#fffbe0',st('#6b3a20',4))+c(24,-66,44,rad([[0,'#fff6c0',.8],[1,'#fff6c0',0]],.5,.5,.5))
  +p('M20 -22H300V0H-10Z',v(R),st(R[2]))+[[70,24],[134,24],[198,24],[262,24],[356,18],[404,18],[470,18]].map(([x,r])=>c(x,34-r,r,v(['#ffe0a0','#d08a38']),st('#4a1030'))+c(x,34-r,r*.35,'#4a1030')).join('')+line('M66 12H200','#f4e2ff',7),'translate(96 800) scale(.86)');};
const cloud=(L)=>L.map(([x,y,r])=>c(x+5,y+7,r,'#d98aa8')).join('')+L.map(([x,y,r])=>c(x,y,r,'#ffe3d8')).join('')+L.map(([x,y,r])=>c(x-r*.2,y-r*.24,r*.62,'#fff8ee')).join('');
const sky=(id,path,x0,y0,s,inner)=>p(path,lin([[0,'#6a4aa8'],[.35,'#d86a9c'],[.62,'#ffab7c'],[.8,'#ffe2a0']]))+`<clipPath id="${id}"><path d="${path}"/></clipPath><g clip-path="url(#${id})">${g(inner,`translate(${x0} ${y0}) scale(${s})`)}</g>`;
const hills=()=>p('M-40 760Q130 640 240 710T520 670T900 700V1000H-40Z','#a8527e')+p('M-40 790Q180 710 300 760T520 740T900 780V1000H-40Z','#7a3a72')+[[90,772,1],[126,784,.7],[452,752,1.1],[486,770,.8]].map(([x,y,s])=>at(p('M0 -74L24 0H-24Z','#57285e')+p('M0 -98L18 -40H-18Z','#57285e'),x,y,s)).join('');
const sun=(x,y)=>c(x,y,120,rad([[0,'#fffbe0',1],[.32,'#fff0a8',1],[.36,'#ffe28a',.55],[1,'#ffcf80',0]],.5,.5,.5));
const platform=()=>rr(-40,846,960,220,0,lin(['#c98a6a','#7a4460']))+line('M-40 848H900','#ffe2b0',7)+line('M-40 872H900','#fff0c8',4,'stroke-dasharray="26 14" opacity=".8"');
const windowPic=()=>sky('wc',winPath,55,-150,1.62,el(180,440,90,13,'#f6a6bc','opacity=".6"')+el(420,400,80,11,'#ffc3b0','opacity=".6"')+el(140,540,70,9,'#ffc3a8','opacity=".6"')+sun(330,560)+hills()
  +cloud([[166,622,15],[176,596,22],[202,570,27],[236,556,25],[232,534,32],[276,522,34],[300,494,38],[340,506,34],[356,474,42],[402,482,36],[424,452,42],[470,462,40],[520,440,46]])+train()+platform()
  +rr(436,700,10,150,2,'#3c1a44')+p('M424 700H458L450 668H432Z','#fff0b0',st('#3c1a44',4))+c(441,686,40,rad([[0,'#fff2b0',.7],[1,'#fff2b0',0]],.5,.5,.5)));
const bar=(D,w)=>line(D,INK,w+8)+line(D,'#b06a3e',w)+line(D,'#e9a868',w*.28,'opacity=".7" transform="translate(-2 -2)"');
const windowAll=()=>p('M78 1480V600Q78 288 520 288Q962 288 962 600V1480Z',wood3(),st(INK,8))+line('M96 1460V604Q96 308 520 306','#ffe3b0',6,'opacity=".6"')+windowPic()+p(winPath,'none',st(INK,8))
  +bar('M386 1470V620M654 1470V620',15)+bar('M122 620H918M122 1010H918',15)+bar('M386 620Q390 460 350 352M654 620Q650 460 690 352',11)+p('M150 1000V640L270 640L150 840Z','#fff','opacity=".14"')+p('M690 990L900 700V840L770 990Z','#fff','opacity=".14"');
// shelf: the floor of each row, and the walls between
const X0=1310,X1=2700,TOP=560,T=20,ROWS=[[780,[1640,2010,2330]],[985,[1560,1850,2160,2430]],[1190,[1700,1980,2390]],[1395,[1530,1890,2200,2480]],[1610,[1760,2100]]];
const shelf=()=>{let q=rr(X0-30,TOP-24,X1-X0+60,1200,6,lin(['#8f4f2e','#5a2a24']),st(INK,6)),y0=TOP;
 for(const [y,xs] of ROWS){const e=[X0,...xs,X1];for(let i=0;i<e.length-1;i++){const x=e[i]+(i?T/2:0),w=e[i+1]-(i<e.length-2?T/2:0)-x,hh=y-y0;
   q+=rr(x,y0,w,hh,3,lin(['#331233','#5c2a40']),st(INK,5))+C.grain(x+24,y0+24,w-48,hh-60,x+y,'#1d0824',.35)+p(`M${x} ${y0}H${x+w}L${x+w-18} ${y0+24}H${x+18}Z`,'#1d0824','opacity=".6"')+p(`M${x} ${y0}L${x+18} ${y0+24}V${y-26}L${x} ${y}Z`,'#1d0824','opacity=".5"')+p(`M${x+w} ${y0}L${x+w-18} ${y0+24}V${y-26}L${x+w} ${y}Z`,'#7a3c38','opacity=".55"')+p(`M${x} ${y}L${x+18} ${y-26}H${x+w-18}L${x+w} ${y}Z`,lin(['#74382f','#a86440']));}
  q+=rr(X0-4,y,X1-X0+8,T,3,lin(['#c98350','#8a4a2c']),st(INK,4))+line(`M${X0+4} ${y+5}H${X1-4}`,'#ffd9a0',3,'opacity=".5"');
  for(const x of xs)q+=line(`M${x-5} ${y0+4}V${y-3}`,'#ffd9a0',2.5,'opacity=".4"');
  y0=y+T;}
 return q+rr(X0-50,TOP-48,X1-X0+100,32,8,wood3(),st(INK,6))+line(`M${X0-40} ${TOP-39}H${X1+36}`,'#ffe3b0',4,'opacity=".55"');};
const wainscot=(a,b)=>{let q=rr(a,1510,b-a,580,0,lin(['#9a5836','#5e2c2a']));for(let x=a+10;x<b-20;x+=96)q+=rr(x,1560,78,490,6,lin(['#8a4a30','#6a3230']),st('#4a1c26',4))+line(`M${x+6} 1566V2044`,'#e09a62',3,'opacity=".4"')+(x%5?line(`M${x+30} 1590C${x+40} 1700 ${x+22} 1820 ${x+36} 2020M${x+52} 1640C${x+44} 1760 ${x+60} 1880 ${x+50} 2000`,'#4a1c26',2.2,'opacity=".3"'):'');
 return q+rr(a-10,1498,b-a+20,30,6,wood3(),st(INK,5))+rr(a-10,2068,b-a+20,66,0,lin(['#7c4126','#4a1e26']),st(INK,5));};
const doorPic=()=>{const x=3500,w=440;let q=rr(x-44,592,w+88,1540,8,wood3(),st(INK,7))+rr(x-6,640,w+12,1492,2,'#2a1038')+rr(x,646,w,1484,4,lin(['#a8323f','#6e1a38']),st(INK,5))+line(`M${x+10} 2110V660H${x+w-10}`,'#ffb0a0',4,'opacity=".5"');
 const glass=`M${x+50} 1330V800Q${x+50} 710 ${x+w/2} 710Q${x+w-50} 710 ${x+w-50} 800V1330Z`;
 q+=p(glass,'none',st('#4a0f28',22))+sky('dg',glass,x-30,60,1.35,sun(330,620)+hills()+cloud([[60,560,30],[96,548,36],[140,560,30]])+platform()+rr(130,590,16,270,2,'#3c1a44')+rr(230,590,16,270,2,'#3c1a44')+p('M-40 590H700V560L-40 520Z','#4a2250')+line('M-40 592H700','#ffd873',4));
 q+=bar(`M${x+w/2} 712V1330M${x+52} 1010H${x+w-52}`,12)+p(`M${x+70} 990V800L${x+150} 800Z`,'#fff','opacity=".16"');
 q+=[[1400,250],[1710,360]].map(([y,hh])=>rr(x+48,y,w-96,hh,6,lin(['#8a2440','#5c1430']),st('#4a0f28',5))+line(`M${x+56} ${y+hh-10}V${y+8}H${x+w-60}`,'#ff9a90',3.5,'opacity=".35"')).join('')+rr(x+130,1482,180,54,8,v('brass'),st(E('brass')))+rr(x+146,1498,148,16,4,'#4a2a08');
 q+=c(x+w-26,1420,20,v('brass'),st(E('brass')))+c(x+w-31,1414,6,'#fff6d0')+rr(x-44,2112,w+88,30,4,lin(['#8a4a2c','#5a2a24']),st(INK,5));
 return q+at(rr(-66,-30,132,60,8,v('cream'),st(E('cream')))+word('OPEN',0,0,.6,'#2f7a4a',10),x+w/2,1118,1,-4)+line(`M${x+w/2-50} 1092L${x+w/2} 1052L${x+w/2+50} 1086`,'#7a5634',4);};
const wardrobeIn=()=>{const x=2830,w=480;let q=rr(x-24,630,w+48,1530,8,lin(['#7d4a8a','#4a2664']),st(INK,7))+p(`M${x-50} 640Q${x+w/2} 560 ${x+w+50} 640V672H${x-50}Z`,lin(['#a874b8','#6a3a84']),st(INK,6))+line(`M${x-30} 650Q${x+w/2} 580 ${x+w+20} 648`,'#f0c8ff',5,'opacity=".5"')
  +rr(x,700,w,1330,4,lin(['#2e1238','#4c2450']),st(INK,6));
 for(let i=0;i<6;i++)q+=line(`M${x+40+i*80} 712V2020`,'#1d0824',4,'opacity=".4"');
 for(const y of [960,1600,1800])q+=p(`M${x} ${y}L${x+20} ${y-30}H${x+w-20}L${x+w} ${y}Z`,'#8a5290')+rr(x-2,y,w+4,20,3,lin(['#b884c4','#7a4490']),st(INK,4));
 q+=line(`M${x+6} 1010H${x+w-6}`,'#74430c',16)+line(`M${x+6} 1008H${x+w-6}`,'#f0bd52',7);
 return q+rr(x-30,2040,w+60,120,6,lin(['#8a549a','#532a70']),st(INK,6))+rr(x,2064,w,70,6,'none',st('#c69ad4',4)+' opacity=".5"');};
const back=()=>{const r=rng(5);let q=rr(0,0,W,2140,0,lin([[0,'#1d3f58'],[.35,'#2d6c78'],[1,'#235062']]));
 for(let i=0;i<52;i++)q+=rr(i*80+30,90,34,1430,0,'#3f8a90','opacity=".16"');
 for(let i=0;i<52;i++)for(let j=0;j<11;j++)q+=at(p('M0 -13Q9 -4 0 13Q-9 -4 0 -13Z','#8fd0c4','opacity=".16"')+p('M-13 2Q-6 -5 0 6Q6 -5 13 2Q4 12 0 14Q-4 12 -13 2Z','#8fd0c4','opacity=".13"'),i*80+7,190+j*120+(i%2)*60);
 q+=c(540,900,1000,rad([[0,'#ffc98a',.42],[1,'#ffc98a',0]],.5,.5,.5));
 q+=wainscot(0,1340)+wainscot(2680,W);
 q+=rr(-10,-10,W+20,112,0,lin(['#7a4028','#4a1e2a']),st(INK,7))+C.grain(0,10,W,70,4,'#2a0c1c',.4)+line(`M0 86H${W}`,'#e8a468',5,'opacity=".45"')+rr(0,105,W,60,0,lin([[0,SH,.55],[1,SH,0]]));
 q+=rr(0,2130,W,950,0,lin(['#7a3f30','#b0683f','#8a4a34']));
 for(let i=-30;i<=30;i++){const x=2048+i*96,z=2048+i*205,B=(a,b,col,o)=>line(`M${a} 2132L${b} 3076`,col,4,`opacity="${o}"`);q+=B(x,z,'#4a1c26',.6)+B(x+4,z+7,'#f0ac70',.22);
  for(let j=0;j<4;j++){const t=(j+r())/4,y=2130+942*t,a=x+(z-x)*t,b=96+109*t;if(r()<.7)q+=line(`M${a} ${y}H${a+b}`,'#4a1c26',4,'opacity=".55"');
   if(r()<.6){const m=a+b*(.25+r()*.5),u=t+.05+r()*.08,Y=2130+942*u;q+=line(`M${m} ${y+12}L${m+(m-2048)*(u-t)*.7} ${Y}`,'#5c2622',2.4,'opacity=".35"');}}}
 q+=rr(0,2134,W,70,0,lin([[0,SH,.5],[1,SH,0]]));
 return q+windowAll()+shelf()+doorPic()+wardrobeIn();};
// ---------- letters, drawn as lines
const ABC={L:['M0 -50V0H28',34],O:['M22 -50C-4 -50 -4 0 22 0C48 0 48 -50 22 -50Z',50],S:['M32 -42C24 -54 2 -52 3 -37C4 -22 33 -28 33 -13C33 3 8 4 0 -8',40],T:['M0 -50H36M18 -50V0',42],F:['M0 0V-50H29M0 -26H24',35],U:['M0 -50V-18C0 5 36 5 36 -18V-50',44],N:['M0 0V-50L36 0V-50',44],D:['M0 0V-50H10C44 -50 44 0 10 0Z',42],P:['M0 0V-50H14C38 -50 38 -22 14 -22H0',36],E:['M28 0H0V-50H28M0 -26H24',35],'&':['M42 0L8 -36C2 -46 12 -52 19 -50C30 -46 24 -36 14 -28C-4 -16 0 0 14 0C28 0 36 -10 38 -22',48],' ':['',18]};
const word=(t,x,y,s,col,w)=>{let q='',a=0;for(const ch of t){const [D,n]=ABC[ch];if(D)q+=line(D,col,w,`transform="translate(${a} 0)"`);a+=n+10;}return at(g(q,`translate(${-(a-10)/2} 25)`),x,y,s);};
const sign=()=>line('M-250 -200V-60M250 -200V-60','#1d0824',10)+line('M-250 -200V-60M250 -200V-60','#e0a040',4,'stroke-dasharray="9 7"')+rr(-318,-66,636,132,26,v('must'),st('#5c2f0a',7))+rr(-300,-49,600,98,16,lin(['#a83058','#6e1a48']),st('#5c2f0a',5))+word('LOST & FOUND',0,3,.88,'#3c0a2c',21)+word('LOST & FOUND',0,-1,.88,'#fff0c4',12)+[[-284,0],[284,0]].map(([x,y])=>c(x,y,7,v('brass'),st('#5c2f0a',3))).join('')+shine('M-292 -58H120',5,.6);
const poster=(w,hh,a,b,art)=>rr(0,0,w,hh,3,'#fff0d0',st('#6b3a20',5))+rr(9,9,w-18,hh-18,2,lin([a,b]))+art+c(w/2,7,5,'#e0487c',st('#6e1238',2.5));
const poster1=()=>poster(118,150,'#ffcf8a','#e0688a',p('M9 118L45 70L70 100L88 80L109 110V141H9Z','#6a3f8c')+c(82,48,15,'#fff3c0')+line('M18 128H100','#fff0d0',5));
const poster2=()=>poster(100,130,'#8fd8cc','#3a8f98',at(rr(-26,-40,52,46,8,'#c2355c')+rr(-18,-32,36,18,3,'#fff0b0')+c(-14,10,7,'#3c1a44')+c(14,10,7,'#3c1a44'),50,66)+line('M20 100H80M30 112H70','#fff0d0',5));
const poster3=()=>poster(124,156,'#a8d8ff','#5a86d0',p('M9 110Q40 90 62 108T115 100V147H9Z','#2f6a9c')+p('M42 104H92L82 122H50Z','#e2506a')+p('M66 100V58L92 98Z','#fff6e2')+c(32,40,12,'#fff3c0'));
const notice=()=>rr(0,0,120,150,4,'#fff3d6',st('#7a4a26',4.5))+rr(16,18,88,16,3,'#c2355c')+line('M18 52H100M18 70H92M18 88H98M18 106H70','#c39a72',5)+at(rr(-14,-14,28,22,4,'#23908b'),88,126)+c(60,6,6,'#f0b43c',st('#7d4a0c',2.5));
// ---------- the counter
const CL=1215,CR=2770,CT=1668,CF=1772,CB=2330;
plain('counter',2000,()=>{let q=blob((CL+CR)/2,CB,860,44,.8)+rr(CL+20,CT+20,CR-CL-40,CB-CT-20,2,lin(['#a45c34','#6a302c']),st(INK,7));
 for(let i=0;i<6;i++){const x=CL+50+i*245,w=230;q+=rr(x,2000,w,268,8,lin(['#7f4229','#6b3230']),st('#4a1a26',5))+rr(x+18,2018,w-36,232,6,lin(['#b56a3e','#8a4832']),st('#5c2428',4))+C.grain(x+30,2030,w-60,205,i+3,'#6b3020',.35)+line(`M${x+25} 2240V2025H${x+w-28}`,'#ffcf90',4,'opacity=".5"');}
 q+=rr(CL+44,1826,CR-CL-88,150,8,lin(['#a05c36','#824430']),st('#4a1a26',5))+C.grain(CL+60,1836,CR-CL-120,130,9,'#5c2824',.35)+line(`M${CL+54} 1966V1836H${CR-60}`,'#ffcf90',4,'opacity=".4"');
 q+=rr(CL+10,CB-48,CR-CL-20,48,0,lin(['#6a302c','#40162a']),st(INK,6));
 q+=p(`M${CL+36} ${CT}H${CR-36}L${CR+8} ${CF}H${CL-8}Z`,lin(['#a9663e','#e0a064']),st(INK,6))+C.grain(CL+50,CT+14,CR-CL-100,CF-CT-26,21,'#7a3c22',.4);
 return q+rr(CL-18,CF-2,CR-CL+36,32,8,lin(['#f0b272','#a25c36']),st(INK,6))+line(`M${CL-4} ${CF+8}H${CR+2}`,'#fff0c8',5,'opacity=".65"')+rr(CL+22,CF+34,CR-CL-44,28,0,lin([[0,SH,.55],[1,SH,0]]));});
// ---------- parts that open. The brass handle is the sign for it.
const DX=1990,face=(w,H)=>rr(-w/2,0,w,H,8,lin(['#d08a54','#9a5434']),st(INK,6))+rr(-w/2+16,14,w-32,H-28,5,'none',st('#6b3020',4))+C.grain(-w/2+26,20,w-52,H-40,13,'#6b3020',.4)+line(`M${-w/2+10} 8H${w/2-14}`,'#ffe0a8',4,'opacity=".6"')+C.handle(0,H*.42,1.15);
plain('drawer_closed',2001,()=>at(lit(face(400,138),{drop:[4,6]}),DX,1832),{part:'drawer',open:false});
plain('drawer_open',2001,()=>at(blob(0,300,250,40,.45)+p('M-200 -2H200L226 130H-226Z',lin(['#3a1628','#7a4032']),st(INK,6))+p('M-200 -2H200L206 24H-206Z','#1d0824','opacity=".6"')+line('M-198 0L-222 128M198 0L222 128','#c98350',8)
  +at(C.linen(['cream','teal']),-140,124,.95)+at(C.letters('rasp'),0,122,1)+at(C.papers(6),130,126,.95),DX,1832),{part:'drawer',open:true});
plain('drawer_open_front',2003,()=>at(lit(face(462,158),{drop:[10,16],soft:9}),DX,1952),{part:'drawer',open:true});
const TX=1440,TY=2880,lock=()=>C.handle(0,-104,1.25);
plain('trunk_closed',TY,()=>at(blob(10,0,310,44,.7)+lit(p('M-240 -190Q-240 -270 -180 -270H180Q240 -270 240 -190Z',lin(['#c98048','#8a4a26']),st(INK,6))+rr(-248,-194,496,194,10,lin(['#a86238','#6d3420']),st(INK,6))+C.grain(-230,-180,460,170,17,'#43180f',.45)+C.grain(-190,-258,380,56,18,'#5c2814',.4)
  +[-160,160].map(x=>rr(x-17,-270,34,270,3,v('brown'),st(E('brown')))+many(5,i=>c(x,-252+i*56,5,'#f0bd52',st(E('brass'),2.5)))).join('')+rr(-254,-204,508,24,5,v('brass'),st(E('brass')))+lock()+sticker.star(-90,-60,10)+sticker.flag(88,-56,-8)+shine('M-170 -258H110',5,.45),{drop:[12,14],soft:8}),TX,TY),{part:'trunk',open:false});
plain('trunk_open',TY,()=>at(blob(10,0,310,44,.7)+lit(p('M-240 -196L-226 -452Q-222 -480 -190 -480H190Q222 -480 226 -452L240 -196Z',lin(['#8a4a26','#5a2a1a']),st(INK,6))+p('M-214 -200L-202 -440Q-198 -456 -180 -456H180Q198 -456 202 -440L214 -200Z',lin(['#3f9a94','#1f5f68']),st('#0e4a52'))+many(24,i=>at(p('M0 -9L8 0L0 9L-8 0Z','#bff0e4','opacity=".3"'),-168+i%8*48,-420+(i>>3)*56))+rr(-120,-330,240,14,4,v('must'),st(E('must'),4))+at(K.sticker.round(0,0,'red'),-150,-270,1.1)
  +rr(-236,-200,472,100,2,'#2a0c1c',st(INK,6))+at(C.roll('plum','must'),-60,-190,1,-6)+at(C.linen(['rasp','cream','teal','must']),-150,-126,1.25)+at(C.cushion('blue'),30,-134,1.15)+at(C.linen(['teal','plum','cream','blue']),160,-126,1.1)),TX,TY),{part:'trunk',open:true});
plain('trunk_open_front',TY+3,()=>at(lit(rr(-248,-168,496,168,10,lin(['#a86238','#6d3420']),st(INK,6))+C.grain(-230,-156,460,146,17,'#43180f',.45)+[-160,160].map(x=>rr(x-17,-168,34,168,3,v('brown'),st(E('brown')))+many(3,i=>c(x,-138+i*50,5,'#f0bd52',st(E('brass'),2.5)))).join('')+rr(-254,-178,508,22,5,v('brass'),st(E('brass')))+lock()+sticker.star(-90,-60,10)+sticker.flag(88,-56,-8),{drop:[12,14],soft:8}),TX,TY),{part:'trunk',open:true});
// curtain of the lower half of the window, on a rod
const folds=(a,b,y0,y1,n,pinch=0)=>{const w=(b-a)/n;let D=`M${a} ${y0}`,q='';D+=`H${b}L${b-pinch*.2} ${y1}`;for(let i=n;i>0;i--)D+=`q${-w*.5} 26 ${-w} 0`;D+='Z';q=p(D,lin(['#d9486a','#a32450','#7c1844']),st('#4a0c30',6));
  for(let i=0;i<n;i++){const x=a+w*(i+.5);q+=p(`M${x+w*.1} ${y0+4}Q${x+w*.3} ${(y0+y1)/2} ${x+w*.12} ${y1+6}H${x+w*.44}Q${x+w*.5} ${(y0+y1)/2} ${x+w*.42} ${y0+4}Z`,'#4a0c30','opacity=".34"')+line(`M${x-w*.22} ${y0+20}Q${x-w*.12} ${(y0+y1)/2} ${x-w*.24} ${y1-14}`,'#ffb0bc',5,'opacity=".32"');}
  for(let j=0;j<Math.floor((y1-y0-60)/96);j++)for(let i=0;i<n;i++)q+=at(p('M0 -11L9 0L0 11L-9 0Z','#ffd98a','opacity=".6"'),a+w*(i+.5)-w*.12,y0+60+j*96+(i%2)*46);
  return q+line(`M${a+4} ${y1-26}${'q'+w*.5+' 22 '+w+' 0 '.repeat(1)}${Array(n-1).fill(`q${w*.5} 22 ${w} 0`).join('')}`,'#ffd98a',8);};
const rings=(a,b,n)=>many(n,i=>c(a+(b-a)*(i+.5)/n,806,13,'none',st(E('brass'),9))+c(a+(b-a)*(i+.5)/n,806,13,'none',st('#ffd566',4)));
plain('curtain_closed',1512,()=>lit(folds(520,936,820,1462,7)+rings(520,936,7)+C.handle(584,1180,1.05),{drop:[8,8]}),{part:'curtain',open:false});
plain('curtain_open',1512,()=>lit(folds(838,944,820,1462,3)+rings(838,944,5)+p('M826 1160Q890 1186 956 1160L954 1198Q890 1222 828 1198Z',v('must'),st(E('must')))+C.handle(892,1186,.95),{drop:[8,8]}),{part:'curtain',open:true});
plain('rod',1511,()=>lit(line('M70 806H972',E('brass'),20)+line('M70 804H972','#f0bd52',9)+c(66,806,17,v('brass'),st(E('brass')))+c(976,806,17,v('brass'),st(E('brass'))),{drop:[6,12]}));
plain('curtain_left',1512,()=>lit(folds(96,196,820,1462,3)+rings(96,196,4)+p('M84 1160Q146 1186 208 1160L206 1198Q146 1222 86 1198Z',v('must'),st(E('must'))),{drop:[8,8]}));
plain('sill',1480,()=>lit(rr(50,1470,940,40,8,wood3(),st(INK,6))+line('M66 1480H970','#ffe3b0',5,'opacity=".7"')+rr(80,1510,880,14,2,'#6d3420',st(INK,4)),{drop:[6,16]}));
// ---------- repair 1: the wardrobe. Its inside is part of the room, the boarded doors lie over it.
const WX=2830,panel=(x,w,y,hh)=>rr(x,y,w,hh,6,lin(['#7a4488','#5a2e74']),st('#3a1850',4))+line(`M${x+8} ${y+hh-8}V${y+8}H${x+w-8}`,'#e8b8f4',3.5,'opacity=".4"');
plain('wardrobe_broken',2170,()=>{let q=lit([0,240].map(o=>rr(WX+o-4,694,246,1342,5,lin(['#9a62aa','#66387e']),st(INK,6))+panel(WX+o+28,182,740,420)+panel(WX+o+28,182,1200,300)+panel(WX+o+28,182,1540,440)).join(''),{drop:[4,6]});
  q+=line('M2876 780L2926 850L2904 896L2950 960',INK,6)+line('M3260 1640L3220 1700L3236 1750',INK,6);
  const plank=(x,y,w,r,s)=>at(lit(rr(-w/2,-34,w,68,3,lin(['#d9a066','#a86a3c']),st(E('wood')))+C.grain(-w/2+12,-30,w-24,60,s,'#6b3a1c',.55)+[-1,1].map(k=>c(k*(w/2-26),-12,6,'#cfc2ea',st('#3d2e5c',3))+c(k*(w/2-34),14,6,'#cfc2ea',st('#3d2e5c',3))).join('')+line(`M${-w/2+10} -26H${w/2-30}`,'#fff0c8',3.5,'opacity=".6"'),{drop:[9,13],soft:6}),x,y,1,r);
  return q+plank(3070,930,590,-17,1)+plank(3066,1260,600,13,2)+plank(3074,1610,580,-9,3)+at(lit(rr(-78,-50,156,100,5,v('must'),st(E('must')))+at(at(K.sticker.round(0,0),0,0,.01)+line('M-26 24L16 -18','#7a4a26',12)+c(24,-24,17,'none',st('#7a4a26',10)),0,0,1.1),{drop:[5,7]}),3070,1110,1,-5);},{repair:'wardrobe',done:false});
plain('wardrobe_done',2170,()=>[[-1,WX-4],[1,WX+484]].map(([k,x])=>lit(p(`M${x} 694L${x+k*76} 660V2074L${x} 2036Z`,lin(k<0?['#a56cb4','#6e3e88']:['#7c4a90','#4c2866']),st(INK,6))+[[740,1140],[1200,1490],[1550,1980]].map(([a,b])=>p(`M${x+k*18} ${a-4}L${x+k*58} ${a-18}V${b+16}L${x+k*18} ${b}Z`,lin(['#7a4488','#5a2e74']),st('#3a1850',4))).join('')+c(x+k*64,1360,9,v('brass'),st(E('brass'),4)),{drop:[10,10]})).join(''),{repair:'wardrobe',done:true});
// ---------- repair 2: the lamps
const lamps=[{name:'lamp1',x:1140,y:0,L:190,k:'green'},{name:'lamp2',x:2960,y:0,L:230,k:'rasp'}];
const bulbOff=(L,k)=>line(`M0 0V${L-60}`,'#2a1536',9)+rr(-13,L-68,26,24,6,v('brass'),st(E('brass'),4))+el(0,L+6,26,20,lin(['#7a7490','#4a4464']),st('#2a1c4c',4))+line(`M-10 ${L+2}L4 ${L+12}L10 ${L}`,'#2a1c4c',3)+p(`M-88 ${L}Q-80 ${L-48} 0 ${L-50}Q80 ${L-48} 88 ${L}Q0 ${L+18} -88 ${L}Z`,lin([P(k)[1],P(k)[2]]),st(E(k)))+line(`M30 ${L-44}L44 ${L-22}L34 ${L-14}L48 ${L+4}`,E(k),4)+line(`M-88 ${L}Q-60 ${L+34} -26 ${L+12}M-74 ${L+4}Q-56 ${L+20} -40 ${L+10}`,'#e8e0f4',2.2,'opacity=".7"');
for(const l of lamps){put(l.name+'_broken',()=>bulbOff(l.L,l.k),l.x,100,1.15,{r:l.name==='lamp1'?5:-4,z:2300,repair:'lamps',done:false,drop:[20,22],soft:9,sh:.35});
 plain(l.name==='lamp1'?'anim_lamp':l.name+'_done',2300,()=>c(l.x,100+l.L*1.15,250,rad([[0,'#fff0a8',.6],[.35,'#ffd670',.26],[1,'#ffd670',0]],.5,.5,.5))+at(lit(K.pendant(l.L,l.k),{drop:[20,22],soft:9,sh:.35}),l.x,100,1.15),{repair:'lamps',done:true,turn:l.name==='lamp1'?[l.x,100]:null});}
const wallLamp=on=>rr(-12,-60,24,120,8,v('brass'),st(E('brass')))+line('M0 -30Q60 -60 62 -8',E('brass'),14)+line('M0 -30Q60 -60 62 -8','#f0bd52',6)+p('M34 -8H90L104 84H20Z',on?rad(['#fffdf0','#ffe28a','#ffb94a']):lin(['#8a86a4','#5a5478']),st(E('dark')))+line('M62 -6V84M27 40H97',E('dark'),4)+p('M22 -8L62 -40L102 -8Z',v('teal'),st(E('teal')))+rr(16,82,92,14,5,v('teal'),st(E('teal')))+(on?'':line('M40 10L56 30L46 46L60 62','#2a1c4c',3.5));
put('lamp3_broken',()=>wallLamp(false),3370,960,1.1,{z:2300,repair:'lamps',done:false});
plain('lamp3_done',2300,()=>c(3438,1000,230,rad([[0,'#fff0a8',.6],[.35,'#ffd670',.26],[1,'#ffd670',0]],.5,.5,.5))+at(lit(wallLamp(true)),3370,960,1.1),{repair:'lamps',done:true});
const lights=[{name:'lamp1',x:1140,y:330,r:760,repair:'lamps'},{name:'lamp2',x:2960,y:375,r:760,repair:'lamps'},{name:'lamp3',x:3438,y:1000,r:620,repair:'lamps'}];
// ---------- repair 3: the cuckoo clock
const QX=1140,QY=690;
put('clock_case',()=>p('M0 -240L176 -112L150 -84L126 -100V126H-126V-100L-150 -84L-176 -112Z',lin(['#b9703f','#7a3f26']),st(INK,7))+p('M0 -236L170 -112L150 -90L0 -196L-150 -90L-170 -112Z',lin(['#6fbf6a','#2f7a46']),st('#1c5f36'))+many(9,i=>at(p('M0 0C-16 -8 -18 -24 -6 -28Q0 -28 0 -22Q0 -28 6 -28C18 -24 16 -8 0 0Z','#8fdc7a',st('#1c5f36',3)),-140+i*35,-110-(4-Math.abs(i-4))*22,.9,i*20-80))+p('M-34 -118V-150Q0 -186 34 -150V-118Z','#2a0c1c',st(INK,5))+C.grain(-112,-60,224,170,31,'#4a1c14',.4)
  +c(0,0,96,v('brass'),st(E('brass')))+c(0,0,82,rad(['#fffdf2','#fbe6bd'],.4,.35,.8),st(E('brass'),4))+many(12,i=>line(`M0 -68V${i%3?-60:-52}`,E('dark'),i%3?5:9,`transform="rotate(${i*30})"`))+rr(-140,112,280,26,8,v('wood'),st(INK,6))+shine('M-60 -30Q-40 -64 -8 -70',7,.8),QX,QY,1,{z:1200,drop:[16,20],soft:9});
const hand=(L,w)=>line(`M0 14V${-L}`,E('dark'),w)+c(0,-L*.62,w*.9,'none',st(E('dark'),4.5));
put('clock_broken',()=>at(hand(38,11),0,0,1,205)+at(hand(58,7),0,0,1,168)+c(0,0,9,v('red'),st(E('red'),4))+line('M-50 -52L-18 -20L-30 4L6 30','#5d4a6a',4)+line('M-18 -20L20 -34M-30 4L-58 14','#5d4a6a',3)+line('M0 -146q22 -10 14 -22t-26 -10t-8 -22t30 -8t18 -26','#8a94b4',6)+line('M0 -146q22 -10 14 -22t-26 -10t-8 -22t30 -8t18 -26','#e8ecfa',2.5)+at(rr(-52,-26,104,52,4,'#fff6e2',st('#7a4a26'))+line('M-30 -10L30 10M30 -10L-30 10','#c2355c',8),4,186,1,-7)+line('M-30 164L0 134L36 158','#7a5634',4),QX,QY,1,{z:1201,repair:'clock',done:false,drop:[5,7]});
put('clock_done',()=>at(p('M-24 0Q-28 -34 2 -38Q26 -38 26 -14Q22 6 -4 6Z',v('blue'),st(E('blue')))+c(10,-22,4.5,'#1d1236')+p('M24 -20L44 -14L24 -8Z',P('must')[0],st(E('must'),3.5))+p('M-20 -6Q-6 -20 8 -6Q-4 6 -20 -6Z',P('blue')[0],st(E('blue'),3)),0,-122,1.05)+rr(-40,-118,80,14,4,v('wood'),st(INK,4)),QX,QY,1,{z:1201,repair:'clock',done:true,drop:[6,8]});
put('anim_clock_hour',()=>hand(38,11),QX,QY,1,{r:0,z:1202,repair:'clock',done:true,turn:[QX,QY],drop:[3,4],soft:2});
put('anim_clock_minute',()=>hand(58,7)+c(0,0,9,v('red'),st(E('red'),4)),QX,QY,1,{z:1203,repair:'clock',done:true,turn:[QX,QY],drop:[3,4],soft:2});
put('anim_pendulum',()=>line('M0 0V130',E('brass'),12)+line('M0 0V130','#ffd566',5)+c(0,150,32,rad(['#fff6c8','#f0b43c','#b8741a']),st(E('brass')))+el(-10,140,9,6,'#fff','opacity=".7"'),QX,QY+142,1,{z:1199,repair:'clock',done:true,turn:[QX,QY],drop:[10,14]});
// ---------- the cat, somewhere else in each arrangement, and its tail
const tail=()=>{const O=['#ffbf70','#ee8a2e','#7a3410'],D='M4 0C34 30 30 70 12 96C2 114 14 132 34 126';return line(D,O[2],32)+line(D,O[1],22)+line('M4 0C34 30 30 70 12 96',O[0],7,'opacity=".7" transform="translate(-4 -2)"')+line('M18 116Q22 128 34 126','#fff3dc',20)+line('M16 34l22 -6M22 66l20 6','#c25f18',7);};
const cat=(a,x,y,s,z,far=0)=>{put(a+'_cat',()=>K.cat(false),x,y,s,{z,arrangement:a,base:112,far});put('anim_tail_'+a,tail,x+104*s,y-14*s,s,{z:z+.5,arrangement:a,turn:[x+104*s,y-14*s],far});};
cat('A',1690,1742,1.05,2006);cat('B',3300,2236,1,2792);cat('C',620,1950,1.02,2106);
// ---------- fixed clutter. on() = stands there with a contact shadow
const on=(f,x,y,s=1,o={})=>put('f',f,x,y,s,{base:46,...o});
const sh=(y,list)=>list.forEach(([x,f,s=1,far=.38,o={}])=>on(f,x,y-(far>=.5?14:3),s,{far,z:far>=.5?1600:1700,...o})); // on the shelf: .5 and more = the back row
require('./office-clutter')({on,put,plain,sh,poster1,poster2,poster3,notice,sign,lit,blob,INK,SH,wood3,word});
// ---------- the things
const places=require('./office-places');
for(const [a,list] of Object.entries(places))for(const [name,[x,y,s=1,o={}]] of Object.entries(list)){if(!by[name])throw Error('no such thing: '+name);
  const {inside,needs}=o;put(`${a}_${name}`,by[name],x,y,s,{base:0,drop:[6,8],...o,thing:name,arrangement:a,...(inside?{inside}:{}),...(needs?{needs,repair:needs,done:true}:{})});}
// ---------- the light over everything: two shafts from the window, dust in them, darker corners
const light=()=>`<filter id="bl" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="26"/></filter>`
 +`<g filter="url(#bl)">${p('M200 520L480 420L1900 2660L1180 2760Z',lin([[0,'#ffd98a',.34],[.6,'#ffc266',.16],[1,'#ffdc90',0]]))}${p('M620 420L860 520L2700 2560L2080 2680Z',lin([[0,'#ffd98a',.28],[.6,'#ffc266',.13],[1,'#ffdc90',0]]))}</g>`
 +(()=>{const r=rng(11);let q='';for(let i=0;i<90;i++){const t=r();q+=c(360+t*1600+r()*420,520+t*1900+r()*200,1.8+r()*3,'#fff3c8',`opacity="${(.25+r()*.5).toFixed(2)}"`);}return q;})()
 +rr(0,0,W,H,0,rad([[0,'#1c0638',0],[.62,'#1c0638',.03],[1,'#1c0638',.5]],.47,.52,.74));
module.exports={name:'office',size:[W,H],dp:720,arrangements:Object.keys(places),parts:['drawer','trunk','curtain'],repairs:['wardrobe','lamps','clock'],lights,things,back,light,items};
