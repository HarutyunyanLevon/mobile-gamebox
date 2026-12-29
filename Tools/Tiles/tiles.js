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
const body=()=>{const down=(dy,f,e='')=>p(edge,f,`${e} transform="translate(0 ${dy})"`),b='#7a4a2a';
 return `<filter id="tb" x="-10%" y="-10%" width="120%" height="125%"><feGaussianBlur stdDeviation="4"/></filter>`
  +rr(FACE.x-3,FACE.y+30,FACE.w+8,FACE.h+3,10,'#1c0f33','opacity=".8" filter="url(#tb)"')
  +many(10,i=>down(FACE.thick-i*3,b,st(b,6)))+many(10,i=>down(FACE.thick-i*3,i<2?'#a87442':'#cf9c60'))
  +down(0,lin(['#fffdf5','#fbeccb']),st('#8f5c34',3))+line(`M${FACE.x+16} ${FACE.y+14}H${FACE.x+FACE.w-16}`,'#fff',4,'opacity=".9"');};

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
 candy:()=>{const e='#0b4a50',s=st(e),wing=k=>p(`M${k*44} 0L${k*88} -40Q${k*80} -20 ${k*92} 0Q${k*80} 20 ${k*88} 40Z`,lin(['#ffe28a','#f0a12a']),s)+line(`M${k*58} 0H${k*74}`,e,6);
  return at(wing(-1)+wing(1),0,0,1,-35)+c(0,0,55,'#fff8e8',s)+many(5,i=>p('M0 0C10 -24 34 -36 50 -22A55 55 0 0 1 54 10C40 -8 18 -10 0 0Z','#1fa9a4',`transform="rotate(${i*72})"`))+c(0,0,55,'none',s)+shine('M-38 -20Q-30 -36 -14 -41',9,.9);},
 teapot:()=>{const e='#1d3b7c',s=st(e),w=()=>lin(['#ffffff','#cfdcf6']);
  return line('M48 -8C100 -34 100 48 44 44',e,27)+line('M48 -8C100 -34 100 48 44 44','#7fa8ee',11)+p('M-44 32C-70 28 -66 -14 -92 -22L-76 -40C-46 -30 -50 -6 -36 -8Z',w(),s)
   +rr(-34,62,68,18,8,'#3f74d4',s)+p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z',w(),s)
   +clip('pot',p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z'),p('M-70 4H70V36H-70Z','#3f74d4')+many(5,i=>c(-48+i*24,20,7,'#fff')))+p('M-58 14C-58 -24 -34 -40 0 -40S58 -24 58 14S34 70 0 70S-58 52 -58 14Z','none',s)
   +p('M-38 -36Q-34 -58 0 -58Q34 -58 38 -36Z','#3f74d4',s)+c(0,-68,13,'#7fa8ee',s);},
 key:()=>{const e='#6b3c06',s=st(e),g=()=>lin(['#ffe27a','#e39a1c'],0,0,1,1);
  return at(p('M-12 -10H12V88Q0 100 -12 88Z',g(),s)+p('M10 40H42V58H32V66H42V84H10Z',g(),s)+rr(-20,-16,40,16,6,g(),s)
   +p('M0 -14C-28 -4 -46 -26 -40 -44C-58 -62 -34 -92 -14 -82C-8 -100 8 -100 14 -82C34 -92 58 -62 40 -44C46 -26 28 -4 0 -14Z',g(),s)+c(0,-50,17,'#fff4d8',s),5,0,1.0,45);},
 bicycle:()=>{const t='#33203f',r='#d92b3a',d='#6b0f20',wheel=x=>c(x,32,38,'#ffffff','opacity=".55"')+many(4,i=>line('M0 -34V34','#8d7f9c',4,`transform="translate(${x} 32) rotate(${i*45})"`))+c(x,32,38,'none',st(t,13))+c(x,32,8,t);
  const f='M-50 32L-24 -26H32L-2 34H-50M-24 -26L-2 34M50 32L30 -48';
  return wheel(-50)+wheel(50)+line(f,d,21)+line(f,r,10)+line('M-26 -28L-32 -48',t,9)+p('M-56 -60H-14Q-10 -46 -30 -46Q-54 -44 -56 -60Z',t,st(t,6))+line('M30 -48L26 -66H4',t,12)
   +p('M42 -58H90L82 -20H50Z','#e6a24e',st('#64350f'))+line('M48 -39H84M66 -56V-22','#64350f',4)+c(-2,34,10,'#ffd766',st(t,6));},
 lighthouse:()=>{const e='#5c1020',s=st(e),tower='M-26 -30H26L42 66H-42Z';
  return p('M-20 -58L-90 -84V-24L-20 -44ZM20 -58L90 -84V-24L20 -44Z','#ffc62e',st('#a86408',6))+p('M-86 84Q-78 56 -48 60Q0 48 48 60Q78 56 86 84Z',lin(['#8f86a8','#57496f']),st('#2a1c40'))
   +p(tower,lin(['#ffffff','#e6dcee'],0,0,1,0),s)+clip('tow',p(tower),rr(-60,-14,120,24,0,'#e0384a')+rr(-60,34,120,24,0,'#e0384a'))+p(tower,'none',s)+rr(-21,-66,42,34,4,'#fff3a8',s)+rr(-36,-38,72,14,5,'#e0384a',s)+p('M-32 -64Q0 -104 32 -64Z','#e0384a',s);},
 bird:()=>{const e='#2e160c',s=st(e),b=()=>lin(['#a8714c','#6b3c22']),all='M-62 22C-54 -10 -26 -14 -16 -34C-6 -70 26 -80 48 -62C70 -46 66 -20 62 4C58 46 28 68 -6 66C-38 64 -60 48 -62 22Z';
  return line('M-8 60V82H-22M18 60V82H32',e,9)+p('M-44 10L-92 -22L-86 6L-94 26L-46 40Z',lin(['#7d4a2e','#4a2616']),s)+p('M56 -40L92 -26L58 -12Z','#ffb52e',s)
   +p(all,b(),s)+clip('robin',p(all),el(58,0,42,44,'#ff6a2e')+p('M-70 44Q-10 62 40 40L40 80H-70Z','#ffeccb'))+p(all,'none',s)+p('M-62 6C-30 -16 6 -10 16 8C6 42 -30 48 -62 6Z',lin(['#7d4a2e','#4a2616']),s)+c(30,-42,14,'#fff')+c(33,-41,9,'#1c0c08')+c(30,-45,3,'#fff');},
 pear:()=>{const e='#3b560c',s=st(e);
  return line('M4 -52Q4 -76 18 -88','#4a2408',14)+p('M10 -58C22 -92 60 -98 86 -78C70 -50 36 -42 10 -58Z',lin(['#5fc45a','#237a3c']),st('#144a24'))
   +p('M2 -62C30 -62 34 -36 40 -16C48 6 72 18 70 46C66 78 32 86 0 84C-34 86 -68 76 -70 44C-70 16 -46 6 -36 -16C-30 -36 -28 -62 2 -62Z',lin(['#eaf27a','#93c22e']),s)
   +[[-20,58],[4,30],[10,66],[-6,-4],[22,8]].map(([x,y])=>c(x,y,4.5,'#5f8018')).join('')+shine('M-50 44C-50 24 -32 12 -24 -8',11,.75);},
 moon:()=>c(0,0,86,lin(['#3d3f94','#191746']),st('#0c0a2a'))+p('M14 -64A60 60 0 1 0 58 34A52 52 0 0 1 14 -64Z',lin(['#fff6b8','#ffc83a']),st('#8a5208',6))+star(42,-26,19,'#fff3b0')+star(66,8,9,'#fff3b0')+line('M-34 -2Q-26 8 -16 0','#8a5208',6)+line('M-26 28Q-14 36 -4 28','#8a5208',6)+c(-52,-52,4,'#cfd0ff')
};
// Dimmed: what lies under another tile. The factors are the colour that TilesLookAsset.Covered multiplies with.
const COVERED=[.62,.55,.60];
const dim=q=>`<filter id="dim" x="0" y="0" width="100%" height="100%" color-interpolation-filters="sRGB"><feColorMatrix type="matrix" values="${COVERED[0]} 0 0 0 0 0 ${COVERED[1]} 0 0 0 0 0 ${COVERED[2]} 0 0 0 0 0 1 0"/></filter><g filter="url(#dim)">${q}</g>`;
const picture=k=>lit(at(all[k](),128,105,.96),{drop:[2,4],soft:2.5,sh:.28,k:.8});
const tile=(k,covered)=>()=>{const q=body()+picture(k);return covered?dim(q):q;};
module.exports={all,tile,body,picture,STEP,FACE,st,shine,many,clip,tube};
