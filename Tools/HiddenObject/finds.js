// What the player can find: 6 families of 4 look-alikes, 12 single things, 3 oddities. Every one stands on (0,0), scarves hang from it.
// No colour words in traits: a clue must fit one thing for colour-blind players too. check.js proves it.
const {lin,rad,p,line,c,el,rr,at}=require('./lib');const K=require('./kit');const {P,E,st,v,d,h,shine,bow}=K;const F=require('./flowers');
const clip=(id,path,inner)=>`<clipPath id="${id}"><path d="${path}"/></clipPath><g clip-path="url(#${id})">${inner}</g>`;
const star=(x,y,r,f,e='')=>p('M'+Array.from({length:10},(_,i)=>{const a=i*Math.PI/5,q=i%2?r*.46:r;return `${(x+q*Math.sin(a)).toFixed(1)} ${(y-q*Math.cos(a)).toFixed(1)}`;}).join('L')+'Z',f,e);
const heart=(x,y,s,f,e='')=>at(p('M0 14C-24 -4 -17 -22 -7 -20Q0 -19 0 -10Q0 -19 7 -20C17 -22 24 -4 0 14Z',f,e),x,y,s);
const many=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
// ---------- umbrellas, tip down
const umbrella=(id,k,pattern,grip)=>{const L=250,t=-172,body=`M-13 ${t}L13 ${t}C37 -104 32 -48 7 -14H-7C-32 -48 -37 -104 -13 ${t}Z`;
  const shaft=(D,w=9)=>line(D,E('tan'),w+8)+line(D,'#c98048',w);
  const g={hook:()=>shaft(`M0 -4V${-L+22}Q0 ${-L} 22 ${-L}Q44 ${-L} 44 ${-L+24}V${-L+34}`),
   knob:()=>shaft(`M0 -4V${-L+16}`)+c(0,-L+4,20,rad(['#ffe9a8','#d9962c']),st(E('brass')))+rr(-10,-L+22,20,10,4,P('brass')[1],st(E('brass'),4)),
   duck:()=>shaft(`M0 -4V${-L+34}`)+p('M-14 -196V-222C-26 -250 26 -262 24 -230Q24 -216 14 -210V-196Z',v(['#8be0a0','#1f8a58']),st('#0f4a34'))+p('M20 -238Q48 -240 54 -228Q42 -218 20 -222Z',v('must'),st(E('must'),4))+c(8,-236,4.5,'#0c2a20')+line('M-14 -204H14','#fff',6),
   none:()=>shaft(`M0 -4V${-L+14}`),
   loop:()=>shaft(`M0 -4V${-L+40}`)+line('M0 -236C-44 -262 -44 -204 -4 -204',E('dark'),11)+line('M0 -236C-44 -262 -44 -204 -4 -204',P('dark')[0],4.5)+rr(-11,-L+4,22,52,9,v('dark'),st(E('dark')))}[grip]();
  const w=P(k)[0]==='#fff6e2'?P('rasp')[1]:'#fff6e2';
  const q={dots:()=>many(18,i=>c(-28+i%3*24+(i/3&1)*12,-162+(i/3|0)*27,6.5,w)),
   stripes:()=>many(8,i=>line(`M-44 ${-150+i*26}L44 ${-182+i*26}`,w,10)),
   checks:()=>many(3,i=>line(`M${-18+i*18} -176V-10`,w,5,'opacity=".9"'))+many(6,i=>line(`M-40 ${-152+i*25}H40`,w,5,'opacity=".9"')),
   plain:()=>''}[pattern]();
  return g+p(body,h(k),st(E(k)))+clip(id,body,q+line(`M-4 ${t}C-14 -104 -9 -60 -1 -20M6 ${t}C18 -104 13 -60 3 -20`,E(k),3.5,'opacity=".6"')+p(`M14 ${t}C37 -104 32 -48 7 -14L4 -14C16 -60 18 -110 6 ${t}Z`,E(k),'opacity=".28"'))+p(body,'none',st(E(k)))
   +(pattern==='plain'?many(5,i=>c(-26+i*13,-158+Math.abs(i-2)*-3,9,P(k)[0],st(E(k),4)))+many(4,i=>c(-19+i*13,-146,8,'#fff6e2',st(E(k),4))):rr(-26,-116,52,12,5,P(k)[0],st(E(k),4)));};
// ---------- scarves: two ends hanging over something
const scarf=(id,k,pattern,end)=>{const w='#fff6e2',tail=(x,L,n)=>{const body=`M${x-20} -4Q${x-22} -18 ${x} -18Q${x+22} -18 ${x+20} -4Q${x+27} ${L*.5} ${x+20} ${L}H${x-22}Q${x-13} ${L*.5} ${x-20} -4Z`;
   const q={stripes:()=>many(6,i=>line(`M${x-30} ${14+i*27}Q${x} ${20+i*27} ${x+30} ${14+i*27}`,w,11)),dots:()=>many(15,i=>c(x-16+i%2*20+(i>>1&1)*10,12+(i>>1)*21,6.5,w)),
     zigzag:()=>many(5,i=>line(`M${x-32} ${16+i*32}l11 14l11 -14l11 14l11 -14l11 14l11 -14`,w,7)),hearts:()=>many(5,i=>heart(x+(i%2?6:-5),14+i*31,.62,w))}[pattern]();
   return (end==='fringe'?many(5,i=>line(`M${x-18+i*9} ${L}V${L+18}`,E(k),7)+line(`M${x-18+i*9} ${L}V${L+17}`,P(k)[0],3)):'')+p(body,v(k),st(E(k)))+clip(id+n,body,q)+p(body,'none',st(E(k)))+(end==='pompom'?c(x-1,L+8,16,rad(['#fffdf4','#e6cfa4']),st(E(k)))+line(`M${x-7} ${L+4}l5 5M${x+4} ${L+1}l-3 6M${x-4} ${L+15}l7 -4`,'#b98f5c',3):'');};
  return at(tail(24,112,'b')+tail(-14,158,'a')+p('M-37 -2Q-38 -22 4 -22Q46 -22 46 -2Q4 -12 -37 -2Z',P(k)[0],st(E(k),4)),-2,0);};
// ---------- mittens, cuff down
const mitten=(id,k,pattern,cuff='cream')=>{const w='#fff6e2',body='M-34 -26C-40 -62 -36 -106 0 -106C30 -106 36 -84 35 -64C44 -80 65 -76 62 -58C60 -40 38 -32 34 -22Z';
  const q={snow:()=>at(many(3,i=>line('M0 -21V21M-7 -15L0 -9L7 -15M-7 15L0 9L7 15',w,5,`transform="rotate(${i*60})"`)),-2,-64),stripes:()=>many(4,i=>line(`M-50 ${-92+i*21}Q0 ${-100+i*21} 70 ${-88+i*21}`,w,9)),heart:()=>heart(-1,-60,1.5,w),zigzag:()=>[-84,-58].map(y=>line(`M-48 ${y}l14 14l14 -14l14 14l14 -14l14 14l14 -14l14 14`,w,8)).join('')}[pattern]();
  return p(body,v(k),st(E(k)))+clip(id,body,q)+p(body,'none',st(E(k)))+rr(-41,-30,82,31,10,v(cuff),st(E(k)))+many(5,i=>line(`M${-26+i*13} -23V-8`,E(cuff),3.5,'opacity=".6"'))+shine('M-25 -78Q-22 -94 -8 -97',5,.5);};
// ---------- teddies
const teddy=(T,In,extra,o={})=>{const s=st(T[2]),q=(x,y,rx,ry,r=0)=>el(x,y,rx,ry,rad([T[0],T[1]]),s+` transform="rotate(${r} ${x} ${y})"`),k=T[2];
  return q(-34,-128,18,18)+q(34,-128,18,18)+c(-34,-127,8.5,In)+c(34,-127,8.5,In)+q(-46,-56,14,27,34)+q(46,-56,14,27,-34)+q(0,-42,43,42)+(o.belly||el(0,-36,24,25,In))+q(-34,-14,24,18,-14)+q(34,-14,24,18,14)+c(-40,-13,9,In)+c(40,-13,9,In)
   +q(0,-96,46,39)+el(0,-84,21,15,'#ffedcf')+(o.asleep?line('M-25 -102Q-17 -94 -9 -102M9 -102Q17 -94 25 -102',k,5):c(-17,-102,6,'#2a1208')+c(17,-102,6,'#2a1208')+c(-15,-104,2,'#fff')+c(19,-104,2,'#fff'))+el(0,-90,7.5,5.5,'#3a180a')+line('M0 -85V-79M-8 -78Q0 -72 8 -78','#3a180a',3.5)+extra;};
const jumper=()=>clip('jump','M-44 -44A44 43 0 0 0 44 -44A44 43 0 0 0 -44 -44Z',rr(-50,-90,100,96,0,'#fff6e2')+many(4,i=>rr(-50,-72+i*21,100,10,0,'#d1303a')))+p('M-44 -44A44 43 0 0 0 44 -44A44 43 0 0 0 -44 -44Z','none',st('#1f4470'));
// ---------- cups
const cup=(id,k,pattern,o={})=>{const body='M-44 -64H44Q46 -12 18 -10H-18Q-46 -12 -44 -64Z',a=P(k);
  const q={rose:()=>at(F.rose('#ff93b0','#cf2f66','#6e1238'),-2,-35,.29)+F.leaf(20,9,12,-34,70)+F.leaf(20,9,-16,-34,-70),stripes:()=>many(5,i=>line(`M${-34+i*17} -70V-4`,a[1],8)),stars:()=>[[-22,-38,12],[8,-30,14],[32,-46,8]].map(([x,y,r])=>star(x,y,r,a[1])).join(''),cat:()=>p('M-26 -48L-24 -26Q0 -10 24 -26L26 -48L10 -40H-10Z',a[1])+line('M-14 -30Q-10 -26 -6 -30M6 -30Q10 -26 14 -30M0 -26V-22','#fff',3.5)}[pattern]();
  return (o.saucer?el(0,-8,62,12,v('white'),st(a[2]))+line('M-48 -9Q0 4 48 -9',a[0],4):'')+line('M38 -48Q68 -52 62 -31Q56 -18 33 -20',a[2],15)+line('M38 -48Q68 -52 62 -31Q56 -18 33 -20','#f4f0ff',6)+p(body,v(['#ffffff','#e2d8f0']),st(a[2]))+clip(id,body,q)+p(body,'none',st(a[2]))+el(0,-64,44,10,o.tea||'#a8562a',st(a[2]))+(o.saucer||o.plain?'':rr(-20,-12,40,10,4,v('white'),st(a[2],4)))+line('M-35 -50Q-34 -32 -28 -22','#fff',4,'opacity=".9"');};
// ---------- hats
const topHat=()=>K.topHat('plum','must')+at(p('M0 0C-20 -30 -12 -80 14 -104C32 -74 30 -28 6 2Z',v(['#ff9db8','#d43a70']),st('#6e1238'))+line('M4 0Q2 -50 14 -94','#6e1238',3.5)+line('M4 -30L-6 -42M6 -50L-4 -64M5 -30L18 -42M8 -52L20 -64','#6e1238',3),40,-22,1,14);
const beret=()=>K.beret('red');
// ---------- oddities
const fish=()=>{const O=['#ffc266','#f0801e','#7a340c'],s=st(O[2]);return p('M66 -78L118 -118Q112 -78 122 -36Q92 -40 66 -62Z',v(O),s)+p('M-20 -120Q10 -156 44 -112Z',v(O),s)+p('M-78 -70C-60 -130 40 -140 84 -70C40 -2 -60 -10 -78 -70Z',v(O),s)+many(3,i=>line(`M${18+i*18} ${-102+i*6}Q${32+i*17} -72 ${18+i*18} ${-40-i*6}`,'#fff3d6',5,'opacity=".7"'))
  +el(6,-66,26,58,'none','stroke="#6b0f20" stroke-width="31"')+el(6,-66,26,58,'none','stroke="#fff6e8" stroke-width="22"')+el(6,-66,26,58,'none','stroke="#e2404c" stroke-width="22" stroke-dasharray="34 34"')
  +c(-46,-84,13,'#fff',st(O[2],4))+c(-49,-83,6.5,'#1d1236')+c(-51,-86,2.2,'#fff')+p('M-80 -66Q-92 -64 -92 -56Q-84 -48 -68 -52Z','#ff8f8a',st(O[2],4))+c(-104,-92,6,'none',st('#9fdcff',4))+c(-112,-114,9,'none',st('#9fdcff',4));};
const pineapple=()=>[[-40,0],[-20,-14],[0,-20],[20,-14],[40,0]].map(([r,y])=>at(p('M0 0C-16 -20 -12 -54 0 -74C12 -54 16 -20 0 0Z',v('green'),st(E('green'),4.5)),r*.5,-126+Math.abs(r)*.1,1,r)).join('')+p('M-46 -66C-46 -146 46 -146 46 -66C46 14 -46 14 -46 -66Z',v(['#ffd95e','#ea941c']),st('#7d4208'))+clip('pine','M-46 -66C-46 -146 46 -146 46 -66C46 14 -46 14 -46 -66Z',many(9,i=>line(`M${-110+i*24} -130L${-20+i*24} 0M${110-i*24} -130L${20-i*24} 0`,'#a85c0c',3,'opacity=".7"')))
  +c(-15,-82,10,'#fff',st('#4a2408',4))+c(15,-82,10,'#fff',st('#4a2408',4))+c(-13,-81,4.5,'#1d1236')+c(13,-81,4.5,'#1d1236')+p('M0 -60Q-12 -70 -26 -58Q-34 -50 -42 -58Q-36 -38 -18 -44Q-6 -46 0 -54Q6 -46 18 -44Q36 -38 42 -58Q34 -50 26 -58Q12 -70 0 -60Z','#4a2010',st('#2a0f06',3))+bow('red',0,-20,.62);
const snail=()=>p('M-96 -2C-104 -22 -92 -34 -78 -36Q-76 -84 -96 -96L-82 -100Q-60 -88 -56 -44Q0 -34 70 -14Q92 -8 104 0Z',v(['#ffe0b8','#d69a6a']),st('#6b3a20'))+line('M-90 -94L-104 -122M-78 -98L-74 -128','#6b3a20',9)+line('M-90 -94L-104 -122M-78 -98L-74 -128','#f0c090',3.5)+c(-105,-124,8,'#fff',st('#6b3a20',4))+c(-74,-130,8,'#fff',st('#6b3a20',4))+c(-107,-124,3.5,'#1d1236')+c(-76,-130,3.5,'#1d1236')+line('M-90 -62Q-82 -56 -76 -62','#6b3a20',4)
  +at(K.parcel(118,96,'kraft','red'),14,-20,1,-4)+at(rr(-15,-19,30,38,2,'#fff6e2',st('#7a5634',3))+rr(-10,-13,20,26,1,'#3b8fcf')+heart(0,1,.55,'#fff6e2'),50,-96,1,-4);
const T={brown:['#e8ae72','#b06a34','#5b2c10'],cream:['#fff0d2','#e0b985','#7a5230'],plum:['#cdb0f5','#8a63c8','#3f2378'],blue:['#a9d3f5','#5a8fc4','#1f4470']};
const {find}=K;
const F4=(family,title,list)=>list.map(([key,colour,traits,draw])=>({name:`${family}_${key}`,title,family,colour,traits,draw}));
const one=(name,title,colour,traits,draw)=>({name,title,family:'',colour,traits,draw});
const things=[
  ...F4('umbrella','Umbrella',[['red','red',['polka dots','a curved handle'],()=>umbrella('u1','red','dots','hook')],['blue','blue',['stripes','a round knob on top'],()=>umbrella('u2','blue','stripes','knob')],['yellow','yellow',['a duck head handle','a frilly edge'],()=>umbrella('u3','must','plain','duck')],['green','green',['checks','a wrist loop'],()=>umbrella('u4','green','checks','loop')]]),
  ...F4('hat','Hat',[['sun','yellow',['a wide straw brim','a daisy'],()=>K.sunhat('rasp')],['top','purple',['a very tall crown','a big feather'],topHat],['beret','red',['a little stalk on top','no brim at all'],beret],['cap','blue',['a shiny peak','a round badge'],K.cap]]),
  ...F4('scarf','Scarf',[['red','red',['stripes','a fringe'],()=>scarf('s1','red','stripes','fringe')],['green','green',['dots','pompoms'],()=>scarf('s2','green','dots','pompom')],['blue','blue',['zigzags','a fringe'],()=>scarf('s3','blue','zigzag','fringe')],['purple','purple',['hearts','pompoms'],()=>scarf('s4','plum','hearts','pompom')]]),
  ...F4('teddy','Teddy bear',[['brown','brown',['a big bow tie','eyes wide open'],()=>teddy(T.brown,'#f7cf9a',bow('rasp',0,-60,.8))],['cream','cream',['a heart on its tummy','closed eyes'],()=>teddy(T.cream,'#fff8e8',heart(0,-34,1.1,'#e2404c',st('#7a1420',3.5)),{asleep:true})],['purple','purple',['a star on its tummy','a plaster on its ear'],()=>teddy(T.plum,'#f1e4ff',star(0,-34,19,'#ffd35a',st('#8a5208',3.5))+at(rr(-17,-7,34,14,6,'#ffe2b8',st('#a06a34',3))+rr(-5,-4,10,8,2,'#f0b884'),34,-134,1,38))],['blue','blue',['a striped jumper','big buttons'],()=>teddy(T.blue,'#e6f4ff',[-46,-30].map(y=>c(0,y,7,v('must'),st(E('must'),3))).join('')+el(-34,-14,24,18,rad([T.blue[0],T.blue[1]]),st(T.blue[2])+' transform="rotate(-14 -34 -14)"')+el(34,-14,24,18,rad([T.blue[0],T.blue[1]]),st(T.blue[2])+' transform="rotate(14 34 -14)"')+c(-40,-13,9,'#e6f4ff')+c(40,-13,9,'#e6f4ff'),{belly:jumper()})]]),
  ...F4('mitten','Mitten',[['red','red',['one snowflake'],()=>mitten('m1','red','snow')],['blue','blue',['wavy stripes'],()=>mitten('m2','blue','stripes','must')],['green','green',['one big heart'],()=>mitten('m3','green','heart')],['orange','orange',['two rows of zigzag'],()=>mitten('m4','brick','zigzag','teal')]]),
  ...F4('teacup','Teacup',[['rose','white',['a rose','a blue rim'],()=>cup('t1','blue','rose',{saucer:1})],['stripes','white',['red stripes','no saucer'],()=>cup('t2','rasp','stripes')],['stars','white',['green stars','a saucer'],()=>cup('t3','teal','stars',{saucer:1,tea:'#6b3318'})],['cat','white',['a purple cat face','no saucer'],()=>cup('t4','plum','cat',{tea:'#c9803e'})]]),
  one('camera','Camera','black',['a big lens','a little button on top'],find.camera),one('violin','Violin','brown',['four strings','no bow'],find.violin),
  one('toy_train','Toy train','red',['wooden wheels','a tall chimney'],find.toy_train),one('snow_globe','Snow globe','blue',['a tiny house','winter all year'],find.snow_globe),
  one('pocket_watch','Pocket watch','gold',['a long chain','hands at ten past ten'],find.pocket_watch),one('key','Key','gold',['a handle of three rings','a very old look'],find.key),
  one('glasses','Glasses','red',['two round lenses','thin arms'],find.glasses),one('binoculars','Binoculars','black',['two big lenses','a strap in the middle'],find.binoculars),
  one('roller_skate','Roller skate','white',['laces','no second one'],find.roller_skate),one('rubber_duck','Rubber duck','yellow',['a loud squeak','a love of baths'],find.duck),
  one('ticket','Ticket','orange',['a train on it','no stamp yet'],find.ticket),one('whistle','Whistle','silver',['a pea inside','a very loud voice'],find.whistle),
  {...one('odd_fish','Fish with a swim ring','orange',['not sure about water'],fish),oddity:true},{...one('odd_pineapple','Mr. Pineapple','yellow',['a fine moustache'],pineapple),oddity:true},{...one('odd_snail','Snail mail','brown',['on its way since spring'],snail),oddity:true},
].map(t=>({oddity:false,...t,clue:(t.colour[0].toUpperCase()+t.colour.slice(1)+', '+t.traits.join(', '))}));
// One neutral shape a family: no handle, fringe, saucer or bow that only some of the four have. Hats have no common shape, so theirs asks.
const families={umbrella:()=>umbrella('u0','red','stripes','none'),scarf:()=>scarf('s0','red','stripes','none'),teddy:()=>teddy(T.brown,'#f7cf9a',''),mitten:()=>mitten('m0','red','heart'),teacup:()=>cup('t0','blue','stars',{plain:1}),
 hat:()=>p('M-52 -34C-58 -138 58 -138 52 -34Z','#000')+el(0,-30,74,17,'#000')};
module.exports={families,things,by:Object.fromEntries(things.map(t=>[t.name,t.draw])),star,heart,clip,many,umbrella,teddy};
