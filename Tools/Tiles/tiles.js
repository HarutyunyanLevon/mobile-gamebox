// The tiles: a thick cream block with a stamp's teeth, and one bold picture on it. 256 units, light from the upper left.
// A picture is drawn around (0,0), within 92 to each side, with an outline of W in a dark shade of its own colour.
const {lin,rad,p,line,c,el,rr,at,lit}=require('./lib');
const W=8,st=(e,w=W)=>`stroke="${e}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const many=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
const shine=(d,w=7,o=.6)=>line(d,'#fff',w,`opacity="${o}"`);
const tube=(d,col,e,w)=>line(d,e,w+2*W-4)+line(d,col,w);
const clip=(id,shape,inner)=>`<clipPath id="${id}">${shape}</clipPath><g clip-path="url(#${id})">${inner}</g>`;
const star=(x,y,r,f,e='')=>p('M'+Array.from({length:10},(_,i)=>{const a=i*Math.PI/5,q=i%2?r*.48:r;return `${(x+q*Math.sin(a)).toFixed(1)} ${(y-q*Math.cos(a)).toFixed(1)}`;}).join('L')+'Z',f,e);

// ---------- the block
const FACE={x:16,y:8,w:224,h:194,thick:28}; // neighbours stand STEP apart
const STEP=226;
const teeth=(x,y,w,h,n,m,r)=>{const a=w/n,b=h/m,q=k=>(k-2*r)/2; // n bites along the top, m along a side
 const run=(count,len,dx,dy,s)=>many(count,()=>`l${dx*q(len)} ${dy*q(len)}a${r} ${r} 0 0 0 ${dx*2*r} ${dy*2*r}l${dx*q(len)} ${dy*q(len)}`);
 return `M${x} ${y}${run(n,a,1,0)}${run(m,b,0,1)}${run(n,a,-1,0)}${run(m,b,0,-1)}Z`;};
const edge=teeth(FACE.x,FACE.y,FACE.w,FACE.h,8,7,7.5);
const CREAM={side:'#cf9c60',low:'#a87442',edge:'#7a4a2a',face:['#fffdf5','#fbeccb'],rim:'#8f5c34'},GOLD={side:'#e8a024',low:'#b36c10',edge:'#6e3a06',face:['#fff3a0','#ffc02e'],rim:'#9a5a0c'};
const body=(k=CREAM)=>{const down=(dy,f,e='')=>p(edge,f,`${e} transform="translate(0 ${dy})"`);
 return `<filter id="tb" x="-10%" y="-10%" width="120%" height="125%"><feGaussianBlur stdDeviation="4"/></filter>`
  +rr(FACE.x-3,FACE.y+30,FACE.w+8,FACE.h+3,10,'#1c0f33','opacity=".8" filter="url(#tb)"')
  +many(10,i=>down(FACE.thick-i*3,k.edge,st(k.edge,6)))+many(10,i=>down(FACE.thick-i*3,i<2?k.low:k.side))
  +down(0,lin(k.face),st(k.rim,3))+line(`M${FACE.x+16} ${FACE.y+14}H${FACE.x+FACE.w-16}`,'#fff',4,'opacity=".9"');};

// ---------- the pictures
const all={
 train:()=>{const e='#08261f',G=['#3c9a72','#0f4a3a'],s=st(e);
  return p('M58 -72C52 -92 74 -98 80 -86C96 -90 98 -66 82 -66Z','#b4c3de',st('#4d5a78',6))
   +rr(-24,-26,106,58,20,lin(G),s)+p('M36 -26L30 -58H66L60 -26Z',lin(G),s)+rr(24,-68,48,16,6,lin(['#ffd766','#e0951f']),s)
   +p('M-10 -26Q-8 -48 8 -48Q24 -48 26 -26Z',lin(['#ffe28a','#e0951f']),s)
   +rr(-82,-58,64,92,6,lin(G),s)+rr(-90,-76,80,20,8,lin(['#ff7a6a','#c9283a']),s)+rr(-68,-42,36,34,5,'#ffe9a0',st(e,6))
   +rr(-88,26,176,16,6,'#c9283a',s)+[[-52,50,29],[14,58,21],[62,58,21]].map(([x,y,r])=>c(x,y,r,lin(['#ff7a6a','#c9283a']),s)+c(x,y,r*.32,'#ffe28a')).join('')+shine('M-6 -12H62');},
 tulip:()=>{const e='#8c1244',l='#1b5c31',s=st(e),g=()=>lin(['#8be36a','#2f9f4a'],0,0,1,1);
  return tube('M0 86V10','#5cc654',l,10)+p('M-4 86C-60 84 -84 40 -84 -6C-44 8 -12 40 -4 86Z',g(),st(l))+p('M4 86C60 84 84 40 84 -6C44 8 12 40 4 86Z',g(),st(l))
   +at(p('M0 48C-58 44 -52 -22 -40 -52C-24 -38 -14 -34 0 -60C14 -34 24 -38 40 -52C52 -22 58 44 0 48Z',lin(['#e3286f','#b3174f']),s)+p('M0 48C-56 46 -54 -14 -42 -50C-20 -34 -4 0 0 48Z',lin(['#ff8fb8','#e3286f']),s)+p('M0 48C56 46 54 -14 42 -50C20 -34 4 0 0 48Z',lin(['#ff8fb8','#e3286f']),s)+shine('M-34 -26C-40 0 -36 14 -28 24'),0,-32,1.08);},
 cat:()=>{const e='#6b2a08',s=st(e);
  return p('M-72 -14L-72 -74Q-70 -86 -58 -80L-28 -58Q0 -64 28 -58L58 -80Q70 -86 72 -74L72 -14C94 26 66 78 0 78C-66 78 -94 26 -72 -14Z',lin(['#ffbd62','#ee7a1e']),s)
   +p('M-60 -44L-60 -66L-42 -52ZM60 -44L60 -66L42 -52Z','#ff9aa8')+line('M0 -58V-32M-22 -54L-18 -34M22 -54L18 -34M-80 20H-62M80 20H62',e,9)
   +el(0,40,40,28,'#fff6e2')+el(-34,2,13,17,'#2a1208')+el(34,2,13,17,'#2a1208')+c(-38,-5,5.5,'#fff')+c(30,-5,5.5,'#fff')+p('M-11 20H11L0 33Z','#e8566e',st('#5a1a10',4))+line('M0 34V42M-18 44Q-8 54 0 43Q8 54 18 44','#5a1a10',6);},
 umbrella:()=>{const e='#2c1264',s=st(e),top='M-90 8C-88 -92 88 -92 90 8Q68 -14 45 6Q22 -14 0 6Q-22 -14 -45 6Q-68 -14 -90 8Z';
  return at(tube('M0 -4V62Q0 80 18 80Q36 80 36 62','#e0951f','#5a2c08',9)+line('M0 -70V-84',e,14)+p(top,lin(['#a77bf0','#6432b8']),s)
   +p('M0 -68C-34 -56 -46 -30 -45 6Q-22 -14 0 6Q22 -14 45 6C46 -30 34 -56 0 -68Z',lin(['#e6d2ff','#b593f0']),s)+p('M0 -68C-3 -40 -2 -20 0 6','none',s)+shine('M-72 -22Q-64 -42 -48 -52'),0,2,1.08,-10);},
 candy:()=>{const e='#063a40',s=st(e,9),wing=k=>p(`M${k*40} 0L${k*84} -50Q${k*78} -24 ${k*98} 0Q${k*78} 24 ${k*84} 50Z`,lin(['#ffd23a','#f08a12']),s)+line(`M${k*60} -8L${k*80} -20M${k*60} 8L${k*80} 20`,e,6);
  return at(wing(-1)+wing(1),0,0,1,-32)+c(0,0,60,'#ffffff',s)+many(4,i=>p('M0 0C12 -26 40 -38 55 -22A60 60 0 0 1 56 22C42 -6 20 -12 0 0Z','#0d9a98',`transform="rotate(${i*90})"`))+c(0,0,60,'none',s)+shine('M-42 -22Q-34 -38 -16 -45',9,.95);},
 teapot:()=>{const e='#1d3b7c',s=st(e),w=()=>lin(['#ffffff','#cfdcf6']);
  return line('M48 -8C100 -34 100 48 44 44',e,27)+line('M48 -8C100 -34 100 48 44 44','#7fa8ee',11)+p('M-44 32C-70 28 -66 -14 -92 -22L-76 -40C-46 -30 -50 -6 -36 -8Z',w(),s)
   +rr(-34,62,68,18,8,'#3f74d4',s)+p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z',w(),s)
   +clip('pot',p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z'),p('M-70 4H70V36H-70Z','#3f74d4')+many(5,i=>c(-48+i*24,20,7,'#fff')))+p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z','none',s)
   +p('M-38 -36Q-34 -58 0 -58Q34 -58 38 -36Z','#3f74d4',s)+c(0,-68,13,'#7fa8ee',s);},
 key:()=>{const e='#5a2604',s=st(e,10),g=()=>lin(['#ffdc3e','#f08c0e'],0,0,1,1);
  return at(p('M8 36H50V60H38V68H50V94H8Z',g(),s)+p('M-14 -10H14V94Q0 108 -14 94Z',g(),s)+rr(-25,-14,50,20,7,'#e0384a',s)
   +p('M0 -10C-32 0 -54 -22 -46 -46C-66 -66 -40 -100 -16 -88C-8 -108 8 -108 16 -88C40 -100 66 -66 46 -46C54 -22 32 0 0 -10Z',g(),s)+c(0,-50,18,'#fff8e4',s),3,0,.98,42);},
 bicycle:()=>{const t='#33203f',r='#18a3d6',d='#0a3f66',wheel=x=>c(x,32,38,'#ffffff','opacity=".55"')+many(4,i=>line('M0 -34V34','#8d7f9c',4,`transform="translate(${x} 32) rotate(${i*45})"`))+c(x,32,38,'none',st(t,13))+c(x,32,8,t);
  const f='M-50 32L-24 -26H32L-2 34H-50M-24 -26L-2 34M50 32L30 -48';
  return wheel(-50)+wheel(50)+line(f,d,21)+line(f,r,10)+line('M-26 -28L-32 -48',t,9)+p('M-56 -60H-14Q-10 -46 -30 -46Q-54 -44 -56 -60Z',t,st(t,6))+line('M30 -48L26 -66H4',t,12)
   +p('M42 -58H90L82 -20H50Z','#e6a24e',st('#64350f'))+line('M48 -39H84M66 -56V-22','#64350f',4)+c(-2,34,10,'#ffd766',st(t,6));},
 lighthouse:()=>{const e='#5c1020',s=st(e),tower='M-26 -30H26L42 66H-42Z';
  return p('M-20 -58L-90 -84V-24L-20 -44ZM20 -58L90 -84V-24L20 -44Z','#ffc62e',st('#a86408',6))+p('M-86 84Q-78 56 -48 60Q0 48 48 60Q78 56 86 84Z',lin(['#8f86a8','#57496f']),st('#2a1c40'))
   +p(tower,lin(['#ffffff','#e6dcee'],0,0,1,0),s)+clip('tow',p(tower),rr(-60,-14,120,24,0,'#e0384a')+rr(-60,34,120,24,0,'#e0384a'))+p(tower,'none',s)+rr(-21,-66,42,34,4,'#fff3a8',s)+rr(-36,-38,72,14,5,'#e0384a',s)+p('M-32 -64Q0 -104 32 -64Z','#e0384a',s);},
 robin:()=>{const e='#2e160c',s=st(e),b=()=>lin(['#a8714c','#6b3c22']),all='M-62 22C-54 -10 -26 -14 -16 -34C-6 -70 26 -80 48 -62C70 -46 66 -20 62 4C58 46 28 68 -6 66C-38 64 -60 48 -62 22Z';
  return line('M-8 60V82H-22M18 60V82H32',e,9)+p('M-44 10L-92 -22L-86 6L-94 26L-46 40Z',lin(['#7d4a2e','#4a2616']),s)+p('M56 -40L92 -26L58 -12Z','#ffb52e',s)
   +p(all,b(),s)+clip('robin',p(all),el(58,0,42,44,'#ff6a2e')+p('M-70 44Q-10 62 40 40L40 80H-70Z','#ffeccb'))+p(all,'none',s)+p('M-62 6C-30 -16 6 -10 16 8C6 42 -30 48 -62 6Z',lin(['#7d4a2e','#4a2616']),s)+c(30,-42,14,'#fff')+c(33,-41,9,'#1c0c08')+c(30,-45,3,'#fff');},
 pear:()=>{const e='#3b560c',s=st(e);
  return line('M4 -52Q4 -76 18 -88','#4a2408',14)+p('M10 -58C22 -92 60 -98 86 -78C70 -50 36 -42 10 -58Z',lin(['#5fc45a','#237a3c']),st('#144a24'))
   +p('M2 -62C30 -62 34 -36 40 -16C48 6 72 18 70 46C66 78 32 86 0 84C-34 86 -68 76 -70 44C-70 16 -46 6 -36 -16C-30 -36 -28 -62 2 -62Z',lin(['#eaf27a','#93c22e']),s)
   +[[-20,58],[4,30],[10,66],[-6,-4],[22,8]].map(([x,y])=>c(x,y,4.5,'#5f8018')).join('')+shine('M-50 44C-50 24 -32 12 -24 -8',11,.75);},
 moon:()=>c(0,0,86,lin(['#3d3f94','#191746']),st('#0c0a2a'))+p('M14 -64A60 60 0 1 0 58 34A52 52 0 0 1 14 -64Z',lin(['#fff6b8','#ffc83a']),st('#8a5208',6))+star(42,-26,19,'#fff3b0')+star(66,8,9,'#fff3b0')+line('M-34 -2Q-26 8 -16 0','#8a5208',6)+line('M-26 28Q-14 36 -4 28','#8a5208',6)+c(-52,-52,4,'#cfd0ff'),
 cactus:()=>{const e='#0c3f22',s=st('#5a2210'),arms=['M0 50V-46','M0 18H-50V-14','M0 0H52V-36'],w=[50,28,28];
  return arms.map((d,i)=>line(d,e,w[i]+16)).join('')+arms.map((d,i)=>line(d,'#2f9f4a',w[i])).join('')+line('M-10 46V-46M-52 12V-14M46 -4V-36','#7fdc62',9)
   +line('M10 -30V-20M10 2V12M-2 -56V-50M0 -16V-8M-56 -20V-16M56 -40V-34M-24 18H-18M26 0H32','#0c3f22',5)+many(5,i=>el(0,-13,8,11,'#ff6aa6',st('#8c1244',5)+` transform="translate(0 -74) rotate(${i*72})"`))+c(0,-74,8,'#ffd766')
   +p('M-42 42H42L32 86Q0 92 -32 86Z',lin(['#f08a52','#b84a26']),s)+rr(-52,30,104,22,7,lin(['#ffa56a','#d8622f']),s);},
 can:()=>{const e='#0b3b5c',s=st(e),b=()=>lin(['#5cc8f0','#1c78b8']);
  return line('M30 -24C100 -60 110 40 44 48',e,25)+line('M30 -24C100 -60 110 40 44 48','#2a94d0',10)+p('M-28 44L-78 -28L-62 -40L-22 6Z',b(),s)+p('M-94 -22L-62 -58L-50 -42L-80 -12Z','#ffd23a',s)
   +line('M-22 -30Q8 -84 40 -30',e,24)+line('M-22 -30Q8 -84 40 -30','#2a94d0',9)+p('M-32 -30H44L54 74Q6 84 -42 74Z',b(),s)+el(6,-30,40,11,'#0b3b5c',s)+line('M-38 26H50M-40 46H52','#0b3b5c',5,'opacity=".6"')+shine('M-22 -8L-28 16',9);},
 bee:()=>{const e='#3a1c08',s=st(e),b='M-62 22C-62 -20 -30 -34 6 -34C50 -34 76 -10 76 22C76 54 48 74 6 74C-32 74 -62 58 -62 22Z',w='#d8f0ff';
  return p('M-58 14L-88 24L-58 36Z',e,s)+at(el(0,-34,25,42,w,st('#3f6a96')),-14,-22,1,-32)+at(el(0,-36,27,46,w,st('#3f6a96')),20,-22,1,14)+line('M50 -28Q54 -58 72 -62M64 -18Q80 -42 92 -40',e,7)+c(74,-62,7,e)+c(90,-41,6,e)
   +p(b,lin(['#ffe04a','#f7a416']),s)+clip('bee',p(b),p('M-42 -50Q-54 20 -38 90H-14Q-28 20 -18 -50Z',e)+p('M0 -50Q-10 20 4 90H26Q14 20 24 -50Z',e))+p(b,'none',s)+el(52,10,10,14,e)+c(49,5,4.5,'#fff')+line('M44 40Q54 48 62 38',e,6)+c(38,30,7,'#ff8a5c')+shine('M-36 -10Q-20 -22 -8 -23',7,.7);},
 bow:()=>{const e='#6b0a1e',s=st(e),k=x=>at(p('M10 4C40 -56 88 -56 88 -18C90 6 90 40 78 46C56 52 30 26 10 14Z',lin(['#ff5a66','#cc1830']),s)+p('M20 6C46 -20 64 -26 66 -8C68 12 60 24 50 24Z','#8c1024',st(e,6)),0,-14,`${x} 1`);
  return p('M-10 6L-58 76L-34 70L-20 90L8 14Z',lin(['#f03a4c','#b01428']),s)+p('M10 6L58 76L34 70L20 90L-8 14Z',lin(['#f03a4c','#b01428']),s)+k(1)+k(-1)+rr(-21,-28,42,42,14,lin(['#ff7a80','#d8203a']),s)+shine('M-74 -34Q-64 -46 -50 -40M42 -40Q56 -50 66 -42');},
 suitcase:()=>{const e='#43200c',s=st(e);
  return line('M-26 -42V-66Q-26 -76 -16 -76H16Q26 -76 26 -66V-42',e,25)+line('M-26 -42V-66Q-26 -76 -16 -76H16Q26 -76 26 -66V-42','#d99a4a',10)+rr(-86,-46,172,122,18,lin(['#c97a3c','#8a4722']),s)
   +rr(-58,-46,22,122,0,'#ffd08a',st(e,6))+rr(36,-46,22,122,0,'#ffd08a',st(e,6))+[-47,47].map(x=>rr(x-14,0,28,24,5,'#ffd23a',st(e,6))).join('')+c(0,34,21,'#1fa9a4',st('#0b4a50',6))+star(0,34,13,'#fff')+shine('M-72 -26V20',7,.5);},
 watch:()=>{const e='#6b3506',s=st(e),g=()=>lin(['#ffe67a','#e08a14']);
  return line('M14 -70C40 -96 74 -84 72 -56C72 -34 90 -30 88 -4',e,17)+line('M14 -70C40 -96 74 -84 72 -56C72 -34 90 -30 88 -4','#ffd23a',6,'stroke-dasharray="9 9"')
   +rr(-24,-72,26,24,5,g(),s)+c(-11,-78,11,'none',st(e,16))+c(-11,-78,11,'none',st('#ffd23a',6))+c(-11,22,66,g(),s)+c(-11,22,47,'#ffffff',s)+many(4,i=>line('M0 -37V-30',e,7,`transform="translate(-11 22) rotate(${i*90})"`))+line('M-11 22V-4M-11 22L12 34','#2a1c50',9)+c(-11,22,6,'#e0384a')+shine('M-62 4Q-54 -20 -34 -31',7,.8);},
 hat:()=>{const e='#120a2c',s=st(e),b='M-52 -74Q0 -90 52 -74L44 44Q0 60 -44 44Z';
  return el(0,48,90,24,lin(['#5a4a94','#2a1f58']),s)+el(0,42,66,14,'#1c1440')+p(b,lin(['#6a58a8','#33276a'],0,0,1,0),s)+clip('hat',p(b),p('M-60 10Q0 28 60 10V42Q0 60 -60 42Z','#e0384a',st(e,6)))+p(b,'none',s)+el(0,-74,50,10,'#7a68b8',st(e,6))+rr(20,18,24,26,4,'#ffd23a',st(e,5))+shine('M-34 -52L-31 -8',9,.45);},
 mitten:()=>{const e='#6b0f1c',s=st(e);
  return at(p('M-34 40C-42 10 -46 -30 -34 -60C-22 -92 34 -92 48 -58C58 -30 52 10 46 40Z',lin(['#ff6a5c','#d0283a']),s)+p('M-36 24C-56 16 -90 2 -88 -22C-84 -44 -58 -38 -40 -14',lin(['#ff6a5c','#d0283a']),s)+p('M-46 -14L-30 -4V24L-46 18Z','#e8404a')
   +many(3,i=>line('M0 -21V21M-7 -17L0 -10L7 -17M-7 17L0 10L7 17','#fff',6,`transform="translate(6 -26) rotate(${i*60})"`))+rr(-46,34,104,42,16,lin(['#ffffff','#d6e2f6']),st('#3f4a78'))+line('M-22 46V64M0 46V64M22 46V64M42 46V62','#8f9ec4',6),4,4,1,6);},
 cherries:()=>{const e='#5c0a1c',s=st(e),l='#1b5c31',b=(x,y)=>c(x,y,37,rad(['#ff6a72','#c4102c']),s)+line(`M${x-9} ${y-32}Q${x} ${y-24} ${x+9} ${y-32}`,e,6)+shine(`M${x-20} ${y-4}Q${x-20} ${y-16} ${x-10} ${y-20}`,9,.85);
  return line('M-42 20C-36 -24 -10 -56 20 -72C20 -40 34 -10 46 14',l,15)+line('M-42 20C-36 -24 -10 -56 20 -72C20 -40 34 -10 46 14','#5cc654',5)+p('M18 -74C40 -100 74 -92 90 -66C66 -44 36 -46 18 -74Z',lin(['#8be36a','#2f9f4a']),st(l))+line('M34 -72Q54 -74 70 -68',l,5)+b(-44,46)+b(46,40);},
 pretzel:()=>{const e='#5a2408',r=['M0 66C-66 70 -92 16 -76 -26C-62 -62 -18 -62 -4 -24C8 8 32 28 52 50','M0 66C66 70 92 16 76 -26C62 -62 18 -62 4 -24C-8 8 -32 28 -52 50'];
  return r.map(d=>line(d,e,41)+line(d,'#c8691e',26)).join('')+line(r[0],e,41,'stroke-dasharray="0 178 84 999"')+r.map(d=>line(d,'#d97a26',25)).join('')+r.map(d=>line(d,'#ffbe62',8,'transform="translate(-2 -5)" stroke-dasharray="60 26 50 20 40"')).join('')
   +[[-74,2],[-56,-46],[-26,-44],[-44,54],[34,60],[74,2],[56,-46],[24,-40],[0,-8],[-20,26],[30,30]].map(([x,y])=>rr(x-4.5,y-4.5,9,9,2,'#fff',`stroke="${e}" stroke-width="2" transform="rotate(${x} ${x} ${y})"`)).join('');},
 butterfly:()=>{const e='#1c1a5c',s=st(e),k=x=>at(p('M8 10C34 8 74 20 68 52C60 84 22 74 8 28Z',lin(['#ffb43a','#f0701e']),s)+p('M8 6C16 -44 60 -84 84 -66C102 -48 84 10 8 18Z',lin(['#6aa8ff','#2f56d8']),s)+c(58,-34,13,'#ffe28a')+c(42,46,10,'#ffe28a'),0,0,`${x} 1`);
  return k(1)+k(-1)+line('M-4 -40Q-10 -66 -26 -74M4 -40Q10 -66 26 -74',e,7)+c(-27,-75,7,e)+c(27,-75,7,e)+rr(-11,-44,22,100,11,lin(['#5a4a94','#2a1f58']),s)+shine('M-74 -50Q-66 -58 -56 -54',7,.7);},
 rocket:()=>{const e='#241a54',s=st(e),b='M0 -98C40 -62 44 0 30 46H-30C-44 0 -40 -62 0 -98Z';
  return at(p('M-20 46Q-26 74 0 104Q26 74 20 46Z','#ff7a1e',st('#8c2a08'))+p('M-9 50Q-10 66 0 80Q10 66 9 50Z','#ffe04a')+p('M-28 -2C-60 14 -66 44 -58 68L-24 44ZM28 -2C60 14 66 44 58 68L24 44Z',lin(['#8a5cf0','#4a25b0']),s)
   +p(b,lin(['#ffffff','#c4cfee'],0,0,1,0),s)+clip('roc',p(b),rr(-60,-110,120,54,0,'#8a5cf0')+line('M-60 -56H60',e,7)+rr(-60,30,120,30,0,'#8a5cf0')+line('M-60 30H60',e,6))+p(b,'none',s)+c(0,-20,19,'#5cd0f0',s)+shine('M-7 -26Q-4 -31 2 -31',6,.9),0,-4,.94,38);},
 horn:()=>{const e='#5a1a0c',g=()=>lin(['#ffb07a','#d0502a']);
  return line('M-20 62Q-36 88 -58 82M-20 62Q-8 90 14 88',e,15)+line('M-20 62Q-36 88 -58 82M-20 62Q-8 90 14 88','#2f6fd6',6)
   +line('M-88 -34H-20M-14 6m-50 0a50 48 0 1 0 100 0a50 48 0 1 0 -100 0',e,33)+line('M-14 -42C20 -42 30 -46 48 -52',e,33)+p('M22 -56C52 -56 70 -74 84 -92Q98 -50 86 -4C70 -24 50 -30 24 -28Z',g(),st(e))
   +line('M-88 -34H-20M-14 6m-50 0a50 48 0 1 0 100 0a50 48 0 1 0 -100 0','#e87a44',17)+line('M-14 -42C14 -42 26 -42 42 -44','#e87a44',17)+line('M-60 -10Q-48 -34 -14 -37','#ffd0a4',6)+el(86,-48,9,42,'#ffd23a',st(e,7)+' transform="rotate(-3 86 -48)"')+rr(-98,-48,18,28,6,'#ffd23a',st(e,7))+rr(-32,42,34,24,6,'#2f6fd6',st('#0f2a66',6));},
 postbox:()=>{const e='#5c0a18',s=st(e),b=()=>lin(['#ff5a5c','#b8142c'],0,0,1,0);
  return rr(-48,66,96,22,5,'#4a3a6a',st('#1c1238'))+rr(-40,-46,80,116,4,b(),s)+p('M-50 -46Q-50 -88 0 -90Q50 -88 50 -46Z',b(),s)+rr(-54,-54,108,16,6,'#d8203a',s)+rr(-26,-28,52,14,5,'#2a0610',st(e,5))+p('M-14 -20L0 -14L14 -20V-34H-14Z','#fff',st(e,4))+rr(-24,0,48,36,4,'#fff4da',st(e,6))+line('M-22 3L0 20L22 3',e,5)+line('M-34 54H34',e,5)+shine('M-34 -56Q-30 -72 -14 -76',8,.7);},
 stamp:()=>{const e='#43200c',s=st(e);
  return p('M-13 -26C-9 0 -14 12 -34 26H34C14 12 9 0 13 -26Z',lin(['#e8a45c','#a85c28'],0,0,1,0),s)+c(0,-52,36,rad(['#ffc47a','#b8642a']),s)+rr(-76,24,152,36,10,lin(['#a06ae8','#5a2cb0']),st('#24104f'))+rr(-66,60,132,20,4,'#2f6fd6',st('#0f2456'))+shine('M-22 -60Q-18 -74 -4 -76',9,.8)+shine('M-60 36H-10',6,.5);},
 boat:()=>{const e='#4a2008',s=st(e),t='#0a4a52';
  return line('M2 40V-90',e,13)+p('M12 -82C52 -50 72 -10 76 24H12Z',lin(['#3fd0c4','#128a90']),st(t))+p('M-8 -62C-30 -34 -52 0 -58 24H-8Z',lin(['#ffffff','#e2e6f4']),st(t))+p('M14 -28Q44 -26 66 -10L74 10Q42 0 14 0Z','#fff')+p('M12 -82C52 -50 72 -10 76 24H12Z','none',st(t))+p('M2 -92L-26 -84L2 -74Z','#e0384a',st('#6b0f1c',5))
   +p('M-84 36H88C82 66 62 80 40 80H-40C-64 80 -80 62 -84 36Z',lin(['#d98444','#8f4a20']),s)+line('M-74 54H78',e,5)+p('M-92 78Q-78 66 -62 78T-32 78T-2 78T28 78T58 78T90 78V90H-92Z','#4aa0f0',st('#123f7c',6));},
 acorn:()=>{const e='#43230a',s=st(e),cap='M-62 -10C-66 -52 -30 -66 0 -66S66 -52 62 -10Q0 8 -62 -10Z';
  return line('M0 -62Q0 -80 14 -90',e,17)+line('M0 -62Q0 -80 14 -90','#9a6a34',5)+p('M-52 -10C-54 34 -26 64 0 90C26 64 54 34 52 -10Z',lin(['#ffc05c','#d07818']),s)+clip('cap',p(cap),p(cap,lin(['#9a6a3a','#5f3a18']))+many(9,i=>line(`M${-96+i*24} 10L${-50+i*24} -74M${96-i*24} 10L${50-i*24} -74`,e,5)))+p(cap,'none',s)+shine('M-34 16Q-32 34 -20 48',10,.75);},
 gold:()=>{const e='#7a1230',s=st(e);
  return p('M-72 48L-86 -44L-42 -8L0 -74L42 -8L86 -44L72 48Z',lin(['#ff6a86','#c8143c']),s)+c(-86,-48,13,'#fff',s)+c(86,-48,13,'#fff',s)+c(0,-76,14,'#fff',s)+rr(-76,40,152,32,8,lin(['#ff8a9c','#d0204a']),s)+c(0,56,9,'#fff')+c(-40,56,7,'#fff')+c(40,56,7,'#fff')+star(0,8,24,'#fff3a0',st(e,5))+shine('M-68 -16L-60 24',7,.6);}
};
// What lies under other stamps is multiplied with this: under one, two, three or more. DEPTH[0] is the colour for TilesLookAsset.Covered.
const DEPTH=[[.68,.60,.65],[.57,.49,.55],[.48,.40,.47]];
// Page by page as in the design; the last is the gold one. This is the order of TilesLookAsset.Faces.
const pages={shop:['tulip','cactus','can','bee','teapot','bow'],station:['umbrella','suitcase','train','watch','hat','mitten'],sweets:['candy','cherries','pretzel','butterfly','pear','rocket'],post:['horn','postbox','robin','bicycle','key','stamp'],town:['lighthouse','cat','boat','moon','acorn','gold']};
const kinds=Object.values(pages).flat();
const picture=k=>lit(at(all[k](),128,105,.96),{drop:[2,4],soft:2.5,sh:.28,k:.8});
const tile=k=>()=>body(k=='gold'?GOLD:CREAM)+picture(k);
module.exports={edge,all,pages,kinds,star,tile,DEPTH,body,picture,STEP,FACE,st,shine,many,clip,tube};
