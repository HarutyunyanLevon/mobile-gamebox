// Everything on the level screen but the stamps. A picture: [width, height, draw, pivot in pixels from the top left (else the middle), scale].
// What lies over a stamp has the stamp's frame and pivot, so that it is drawn with the same place and size.
const {lin,rad,p,line,c,el,rr,g,at,rng,lit}=require('./lib'),T=require('./tiles');const {st,shine,many,clip,star,edge}=T;
const F=256,MID=[128,119],TWO=F+T.STEP,FX=128,FY=105; // middle of the block, and of its face
const low=(q,o)=>lit(q,{drop:[3,6],soft:4,sh:.4,k:.9,...o});
const text=(s,x,y,size,fill='#fff',edge='#2a1238',a='middle')=>`<text x="${x}" y="${y}" font-family="Poppins" font-size="${size}" text-anchor="${a}" fill="${fill}" stroke="${edge}" stroke-width="${size*.18}" stroke-linejoin="round" paint-order="stroke">${s}</text>`;
// A soft closed shape through n points at the distances r(i).
const blob=(n,r)=>{const q=Array.from({length:n},(_,i)=>{const a=i/n*2*Math.PI-Math.PI/2,k=r(i);return [k*Math.cos(a),k*Math.sin(a)];}),m=(a,b)=>`${((a[0]+b[0])/2).toFixed(1)} ${((a[1]+b[1])/2).toFixed(1)}`;
 return `M${m(q[n-1],q[0])}`+q.map((a,i)=>`Q${a[0].toFixed(1)} ${a[1].toFixed(1)} ${m(a,q[(i+1)%n])}`).join('')+'Z';};

// ---------- blockers
const WAX=['#f0404e','#a80f28'],wax='#560616';
const hornlet=(k,w)=>line('M-34 -12H-4M4 10m-22 0a22 20 0 1 0 44 0a22 20 0 1 0 -44 0M4 -11C16 -11 20 -14 26 -18',k,w)+p('M14 -18C26 -18 32 -26 38 -34Q44 -14 38 6C32 -2 24 -6 14 -6Z',k,st(k,w*.5));
const seal=()=>low(at(p(blob(18,i=>[70,64,72,62,68,73,63,70,65][i%9]),lin(WAX),st(wax))+c(0,0,49,lin(['#b8142c','#e63344']),st('#7c0a1e',5))+at(hornlet('#6d0819',9),1,3,.9)+at(hornlet('#ff9a96',8),-1,0,.9)+shine('M-55 -12Q-49 -39 -25 -51',8,.7),FX,FY));
const waxDrop=()=>low(p('M36 9C44 24 57 32 57 46A21 20 0 0 1 15 46C15 32 28 24 36 9Z','none',st('#ffe9d6',13))+p('M36 9C44 24 57 32 57 46A21 20 0 0 1 15 46C15 32 28 24 36 9Z',lin(WAX),st(wax,6))+shine('M25 46Q26 38 32 33',6,.8));
const shard=d=>()=>low(p(d,lin(WAX),st(wax,6))+line(d.split('L').slice(0,2).join('L'),'#ff9a96',4,'opacity=".8"'),{k:.6});
const E='#12305e',twine=d=>line(d,E,18)+line(d,'#4a9af0',10)+line(d,'#ffffff',10,'stroke-dasharray="1 17" opacity=".9"');
const knot=()=>twine('M-6 6C-16 28 -30 34 -34 52M6 6C16 28 34 30 36 50')+twine('M0 0C-16 -38 -64 -38 -60 -6C-58 20 -20 16 0 0C16 -38 64 -38 60 -6C58 20 20 16 0 0')+rr(-13,-12,26,24,9,'#4a9af0',st(E,6));
const stringH=()=>low(twine(`M16 ${FY}H${TWO-22}`)+at(knot(),TWO/2,FY),{k:.7});
const stringV=()=>low(twine(`M${FX} 13V${F+T.STEP-28}`)+at(knot(),FX,FY+T.STEP/2),{k:.7});
const bundle=()=>low(twine(`M18 ${FY}H234`)+twine(`M${FX} 13V228`)+at(knot(),FX,FY,1.15),{k:.7});
const curl=d=>()=>low(twine(d),{k:.6});
// The envelope covers the face, its flap has a small red seal. Open: the flap is up, the front lies lower.
const PAPER=['#ffe9c2','#eebf83'],b='#6b3d1c',inFace=q=>clip('face',p(edge,'#fff'),q);
const envelope=()=>low(inFace(rr(16,8,224,194,0,lin(PAPER))+p('M10 206L104 104H152L246 206Z',lin(['#ffe2b2','#f0c78e']),st(b,6))+p('M8 2L128 132L248 2Z',lin(['#fff4da','#ffdca6']),st(b,7)))+p(edge,'none',st(b,6))+at(c(0,0,25,lin(WAX),st(wax,6))+star(0,0,14,'#ffb0a8'),128,112),{sh:0,k:.4});
const envelopeOpen=()=>low(p('M20 104L118 14Q128 6 138 14L236 104Z',lin(['#d99a5a','#f0c58c']),st(b,7))+p('M20 100H236V194Q236 202 228 202H28Q20 202 20 194Z',lin(PAPER),st(b,7))+line('M24 104L128 168L232 104',b,6)+line('M26 198L102 152M230 198L154 152',b,5),{sh:.3});
const bead=(x,y,k)=>at(p('M0 -30C10 -12 22 -4 22 12A22 21 0 0 1 -22 12C-22 -4 -10 -12 0 -30Z',lin(['#6aa8ff','#1c3fb0']),st('#0c1a5c',6))+shine('M-11 12Q-10 2 -4 -4',6,.95),x,y,k);
const inkWet=()=>inFace(rr(0,0,256,256,0,lin([[0,'#3f7af0',.16],[.55,'#2f5ee0',.26],[1,'#1c3fb0',.5]]))+p('M34 0H92L22 120V44Z','#fff','opacity=".6"')+p('M112 0H132L16 200V166Z','#fff','opacity=".5"')+line('M16 187Q44 168 70 184T126 182T180 184T244 176','#dfeaff',6,'opacity=".9"'))+p(edge,'none',st('#2f5ee0',6))+low(bead(62,184,1.05)+bead(192,172,1.45),{k:.6});
const inkDry=()=>[[60,186,20],[96,196,8],[196,182,25],[160,192,10],[222,150,7]].map(([x,y,r],i)=>at(p(blob(24,k=>r*(1+.13*Math.sin(k*Math.PI/4+i*2))),'#2f4fc0','opacity=".7"'),x,y)).join('');

// ---------- bag, tools, pigeon
const letter=(x,y,w,k,a=0)=>at(rr(-w/2,-w*.62,w,w*.62,4,k,st('#5a3a2a',3))+line(`M${-w/2+3} ${-w*.6}L0 ${-w*.25}L${w/2-3} ${-w*.6}`,'#5a3a2a',3),x,y,1,a);
const bag=open=>()=>{const Y=open?168:132,e='#5a2c10',s=st(e,8),red=lin(['#d1454f','#8d2030']),r=st('#4a0c1c',8);
 return at(el(0,176,128,18,'#1c0818','opacity=".45"')+(open?letter(-34,-66,96,'#fff4da',-14)+letter(38,-62,92,'#ffd9de',12)+letter(2,-60,90,'#e2f0ff',-2):'')
  +(open?p('M-92 -70C-120 40 -134 176 -84 178H84C134 176 120 40 92 -70Q0 -44 -92 -70Z',lin(['#f0c070','#c07f34']),s)+p('M-98 -92Q0 -60 98 -92L96 -54Q0 -22 -96 -54Z',red,r)
   :p('M-60 -102Q-30 -84 0 -98Q30 -84 60 -102Q52 -70 28 -48C78 -24 136 60 116 140Q108 178 84 178H-84Q-108 178 -116 140C-136 60 -78 -24 -28 -48Q-52 -70 -60 -102Z',lin(['#f0c070','#c07f34']),s)+line('M-20 -36Q-46 -14 -58 12M20 -36Q46 -14 58 12M0 -34V0',e,5,'opacity=".5"')+rr(-42,-62,84,26,13,red,r)+p('M20 -42L44 -4L26 -8L14 6L6 -40Z',red,st('#4a0c1c',6)))
  +rr(-58,34,116,84,8,'#fff4da',st('#8d2030',8))+line('M-52 40L0 82L52 40','#8d2030',8)+shine('M-102 60C-106 90 -106 110 -102 136',10,.4),152,Y,1.05);};
const rubber=()=>low(at(T.all.stamp(),112,112,1.12),{drop:[3,7]});
const inkRing=(k,o)=>`<g opacity="${o}">`+at(c(0,0,236,'none',st(k,14))+c(0,0,206,'none',st(k,5))+c(0,0,122,'none',st(k,7))+`<path id="arc" d="M-150 0A150 150 0 0 1 150 0" fill="none"/><path id="arc2" d="M-178 0A178 178 0 0 0 178 0" fill="none"/>`
 +['SPECIAL','DELIVERY'].map((w,i)=>`<text font-family="Poppins" font-size="${i?54:58}" letter-spacing="5" text-anchor="middle" fill="${k}"><textPath href="#${i?'arc2':'arc'}" startOffset="50%">${w}</textPath></text>`).join('')
 +star(-164,2,18,k)+star(164,2,18,k)+at(hornlet(k,13),-4,-2,2.1),256,256,1,-14)+'</g>';
const smallRing=k=>at(c(0,0,58,'none',st(k,8))+c(0,0,40,'none',st(k,4))+star(0,0,28,k),72,72,1,-14)+[-24,0,24].map(y=>line(`M136 ${72+y}q12 -12 24 0t24 0t24 0t24 0`,k,7)).join('');
const pigeon=wing=>()=>{const e='#2a2850',s=st(e),b='M-62 14C-52 -20 -8 -28 24 -22C34 -46 64 -52 78 -34C90 -20 86 0 70 12C56 40 20 52 -12 46C-40 42 -56 30 -62 14Z',grey=()=>lin(['#c8d4f4','#8292c8']);
 const w=[()=>p('M-22 -2C-52 -40 -66 -76 -54 -112C-34 -98 -24 -96 -14 -104C0 -90 34 -46 26 0C10 14 -10 12 -22 -2Z',lin(['#eef3ff','#97a7dc']),s)+line('M-36 -76Q-26 -40 -8 -12M-12 -76Q-2 -44 8 -14','#5a669c',6),
  ()=>p('M-10 -14C-46 -34 -84 -34 -108 -14C-94 -6 -92 0 -98 12C-60 26 -6 26 22 6C26 -6 10 -14 -10 -14Z',lin(['#eef3ff','#97a7dc']),s)+line('M-84 -8Q-50 0 -14 0M-72 10Q-44 12 -14 8','#5a669c',6),
  ()=>p('M-24 0C-40 36 -40 74 -20 104C-8 90 0 86 12 90C30 60 36 26 26 0C10 -14 -12 -14 -24 0Z',lin(['#97a7dc','#eef3ff']),s)+line('M-18 74Q-14 40 -4 14M8 68Q12 40 12 14','#5a669c',6)][wing]();
 return low(at(line('M0 44L-10 66M22 42L14 66','#c8443c',8)+p('M-52 6L-108 4L-96 20L-106 34L-46 32Z','#6a78b4',s)+p(b,grey(),s)+clip('pg',p(b),p('M24 -60H100V20H40Q22 0 24 -60Z','#4f62ac')+p('M30 -2Q50 14 78 2V22H34Z','#3fb8a0'))+p(b,'none',s)+p('M80 -30L104 -20L80 -12Z','#ffb52e',st(e,6))+c(60,-26,10,'#fff')+c(63,-25,6,'#1c0c28')+w
  +line('M34 -20Q30 10 8 40',"#5a1420",7)+rr(-8,28,40,28,6,'#e0384a',st('#5a1420',6))+line('M-6 32L12 44L30 32','#5a1420',4),132,130));};
const paper=[()=>p('M8 14L40 6L44 36L12 42Z','#fff')+p('M8 14L40 6L42 20L10 28Z','#d8d8e4'),()=>p('M8 10Q20 2 26 16T42 24L38 42Q26 46 22 34T6 28Z','#fff')+p('M26 16Q30 26 42 24L40 34Q28 36 22 24Z','#cfcfe0'),()=>rr(5,10,40,29,3,'#fff')+line('M6 12L25 27L44 12','#a8a8c0',4)];

// ---------- light: drawn additively
const soft=(id,k)=>`<filter id="${id}" x="-40%" y="-40%" width="180%" height="180%"><feGaussianBlur stdDeviation="${k}"/></filter>`;
const goldLight=()=>soft('s1',2.5)+clip('gl',p(edge,'#fff'),p('M40 0H86L20 190H-20ZM112 0H128L64 202H48Z','#fff','opacity=".45"'))+p(edge,'none',st('#ffd040',6)+' filter="url(#s1)" opacity=".85"')+[[42,38,24],[214,58,17],[200,176,22],[56,170,14]].map(([x,y,r])=>c(x,y,r,rad([[0,'#ffe890',.8],[1,'#ffb020',0]],.5,.5,.5))+p(`M${x} ${y-r}Q${x} ${y} ${x+r} ${y}Q${x} ${y} ${x} ${y+r}Q${x} ${y} ${x-r} ${y}Q${x} ${y} ${x} ${y-r}Z`,'#fff')).join('');
const slotLight=()=>soft('s2',9)+rr(30,28,132,146,14,'none',st('#ff9a30',14)+' filter="url(#s2)"')+rr(30,28,132,146,14,rad([[0,'#ffb040',.1],[1,'#ff8a20',.5]],.5,.5,.7),st('#ffe0a0',5));
const rays=()=>at(many(12,i=>p(`M0 0L${i%2?-13:-20} -${i%2?98:124}H${i%2?13:20}Z`,rad([[0,'#fff',.9],[1,'#fff',0]],.5,1,1),`transform="rotate(${i*30})"`)),128,128)+c(128,128,60,rad([[0,'#fff',.9],[1,'#fff',0]],.5,.5,.5));
const streak=()=>el(128,32,124,28,rad([[0,'#fff',1],[.35,'#fff',.45],[1,'#fff',0]],.5,.5,.5));
const ring=()=>soft('s3',5)+c(128,128,104,'none',st('#ffc060',16)+' filter="url(#s3)"')+c(128,128,104,'none',st('#fff',7));

// ---------- the room: 1440 wide for tablets, 127 pixels a unit, its middle column is the screen's middle
const ROOM=1440,e='#2a1210',dark='#3a1c1a';
const parcel=(x,y,w,h,k,b)=>at(rr(-w/2,-h,w,h,6,lin(k),st('#4a2814',5))+rr(-8,-h,16,h,0,b)+rr(-w/2+3,-h*.6,w-6,14,0,b)+p(`M0 ${-h}C-14 ${-h-26} -38 ${-h-20} -30 ${-h-4}ZM0 ${-h}C14 ${-h-26} 38 ${-h-20} 30 ${-h-4}Z`,b,st('#4a1420',4)),x,y);
const TOP=476; // of the cabinet; the pile begins 38 below
const room=()=>{const q=rng(5);
 let s=rr(0,0,ROOM,1680,0,lin(['#8a4348','#5e2a36']))+many(18,i=>rr(i*80+20,0,34,TOP,0,'#fff','opacity=".035"'));
 s+=rr(-20,TOP,ROOM+40,1300,0,dark)+many(8,j=>many(10,i=>{const x=-38+i*153,y=TOP+34+j*152;let t=rr(x,y,139,138,6,lin(['#33181a','#54302a']));
  const n=q()*4|0,col=['#83604e','#73544a','#7a5a4c','#664846'];for(let m=0;m<n;m++)t+=letter(x+44+q()*50,y+134-m*13,78,col[q()*4|0],q()*10-5);
  return t+line(`M${x} ${y+138}H${x+139}`,'#7a4a34',6);}));
 s+=rr(-20,TOP-8,ROOM+40,30,8,lin(['#b5744a','#7a4629']),st(e,6));
 s+=at(parcel(120,0,150,96,['#d9a468','#a8703c'],'#c9384e')+parcel(150,-96,96,60,['#c98f86','#96564e'],'#f0d9a8')+at(p('M-34 0L-26 -26H26L34 0Z',lin(['#d1454f','#8d2030']),st(e,5))+rr(-7,-52,14,28,3,'#8d2030',st(e,5))+el(0,-56,50,10,lin(['#ffe08a','#c98a2c']),st(e,5)),298,0)
  +[0,1,2].map(i=>letter(806+i*10,-2-i*12,100,['#ead3ac','#d9b98c','#f0dfbe'][i],i*3-4)).join('')+parcel(948,0,130,112,['#d9a468','#a8703c'],'#3f7f8c')
  +parcel(-70,0,120,130,['#c98f86','#96564e'],'#f0d9a8')+parcel(1140,0,150,84,['#d9a468','#a8703c'],'#c9384e')+parcel(1170,-84,90,64,['#b08ac0','#6e4a86'],'#f0d9a8'),180,TOP-10);
 return s+rr(0,0,ROOM,1680,0,rad([[0,'#ffcf7a',.42],[.5,'#ffb050',.12],[1,'#ffb050',0]],.24,.13,.62))+rr(0,0,ROOM,1680,0,rad([[0,'#1c0818',0],[.6,'#1c0818',.06],[1,'#1c0818',.5]],.5,.55,.8));};
const counter=()=>rr(0,34,ROOM,860,0,lin(['#a8683e','#6b3a24']))+many(8,i=>line(`M0 ${130+i*96}H${ROOM}`,'#4a2416',4,'opacity=".35"'))+many(16,i=>line(`M${(i*397)%ROOM} ${130+(i*5%8)*96}v96`,'#4a2416',4,'opacity=".28"'))+rr(0,0,ROOM,860,0,rad([[0,'#1c0818',0],[.55,'#1c0818',.04],[1,'#1c0818',.5]],.5,.1,.95))+rr(-20,3,ROOM+40,34,8,lin(['#d9965a','#a8683e']),st(e,6));
const SLOT=144.4;
const shelf=()=>rr(4,4,1064,192,24,lin(['#c98048','#7a4426']),st(e,7))+shine('M34 15H1038',5,.35)+many(7,i=>rr(536+(i-3)*SLOT-66,24,132,148,12,lin(['#2a1216','#4a2622']),st('#43200f',5)));
const mat=()=>rr(6,6,1048,148,26,lin(['#3f6a72','#2c4a58']),st('#1c2a3a',6))+rr(18,18,1024,124,18,'none',`stroke="#8fc0bc" stroke-width="4" stroke-dasharray="14 11" opacity=".55"`);
const board=(w,s='')=>[-w*.36,w*.36].map(x=>line(`M${w/2+10+x} 0V80`,'#2a1210',10)+line(`M${w/2+10+x} 0V80`,'#d9a24a',4)).join('')+rr(10,66,w,124,22,lin(['#e8b04a','#a86c20']),st('#4a2410',6))+rr(24,80,w-28,96,14,lin(['#a52a4a','#74163a']),st('#4a0c22',4))+(s&&text(s,w/2+10,148,54,'#ffeec2','#4a0c22'));

// ---------- icons, 256, as in Assets/UI/Icons
const icon=q=>()=>low(at(q(),128,124,1.14),{drop:[2,7],soft:5,k:1.1});
const three=()=>[-66,0,66].map(x=>`<g transform="translate(${x} 58) scale(.27) translate(-128 -119)">${T.body()}</g>`).join('');
const undo=()=>p('M-92 -28L-34 -82V-50H22A62 62 0 0 1 22 78H-44V44H22A29 29 0 0 0 22 -14H-34V22Z',lin(['#a8dcff','#3f8ff0']),st('#123a80',9))+shine('M-68 -28L-44 -50M-22 -38H20',8,.7);
const takeOut=()=>three()+p('M0 -96L62 -32H27V22H-27V-32H-62Z',lin(['#9af598','#1fa85a']),st('#0c4a2c',9))+shine('M-34 -42L-2 -74',8,.7);
const magnet=()=>at(p('M-78 62V-8A78 78 0 0 1 78 -8V62H30V-8A30 30 0 0 0 -30 -8V62Z',lin(['#ff7a8a','#d1284a']),st('#5c0c22',9))+rr(-78,30,48,34,3,'#eef0fa',st('#5c0c22',9))+rr(30,30,48,34,3,'#eef0fa',st('#5c0c22',9))+shine('M-56 -10Q-50 -46 -20 -58',9),0,-4,1,180);
const flag=()=>{const e='#3b1463';return rr(-73,-92,25,186,12,lin(['#e79a4c','#a8622a'],0,0,1,0),st('#5a2a10',9))+p('M-48 -80C-22 -98 4 -92 26 -80S66 -68 88 -80V22C66 34 48 32 26 20S-22 6 -48 22Z',lin(['#ffffff','#d9d0f2']),st(e,9))+line('M22 -62C24 -40 24 -20 20 0','#a99ad6',7,'opacity=".6"')+c(-60.5,-94,15,lin(['#ff8fc0','#e0287a']),st(e,8));};
const hub=()=>`<g transform="translate(-16 -14) rotate(-9) scale(.68) translate(-128 -119)">${T.body()}</g>`+`<g transform="translate(20 16) rotate(7) scale(.8) translate(-128 -119)">${T.body()}${at(T.all.train(),128,105,.94)}</g>`;
const lock=()=>line('M-26 -10V-34A26 26 0 0 1 26 -34V-10','#3a2466',25)+line('M-26 -10V-34A26 26 0 0 1 26 -34V-10','#d8ccff',11)+rr(-46,-14,92,68,16,lin(['#ffd766','#e0901c']),st('#6b3806',8))+shine('M-32 -2H22',6,.7);

// More room around a picture whose shadow would be cut: left, top, right, bottom.
const grow=([w,h,f,m],[l,t,r,b])=>[w+l+r,h+t+b,()=>g(f(),`translate(${l} ${t})`),m&&[m[0]+l,m[1]+t]];
const over=f=>[F,F,f,MID];
exports.level={ // on the atlas page of the stamps
 'Blockers/seal':over(seal),'Blockers/wax_drop':grow([72,72,waxDrop],[4,4,4,14]),
 'Blockers/wax_1':grow([72,72,shard('M14 30L38 10L58 28L46 56L20 54Z')],[4,2,4,6]),'Blockers/wax_2':grow([72,72,shard('M12 44L26 16L56 34L40 56Z')],[4,2,4,6]),'Blockers/wax_3':grow([56,56,shard('M12 34L30 10L44 38Z')],[2,0,6,8]),
 'Blockers/string_h':[TWO,F,stringH,[TWO/2,119]],'Blockers/string_v':[F,TWO,stringV,[128,119+T.STEP/2]],
 'Blockers/string_1':grow([144,72,curl('M14 44C34 6 58 10 58 34S30 60 42 34S92 12 126 40')],[4,4,12,12]),'Blockers/string_2':grow([112,96,curl('M14 24C40 10 74 18 70 44S38 60 44 40S74 60 96 76')],[4,0,16,16]),
 'Blockers/envelope':over(envelope),'Blockers/envelope_open':over(envelopeOpen),'Blockers/ink_wet':over(inkWet),'Blockers/ink_dry':over(inkDry),'Blockers/ink_drop':[76,92,()=>low(bead(37,38,.95),{k:.6})],
 'Mail/bag_open':[304,380,bag(true),[152,353]],'Mail/bag_closed':[304,344,bag(false),[152,317]],
 'Mail/bundle':over(bundle),'Mail/rubber':grow([224,208,rubber,[112,186]],[0,0,0,14]),'Mail/mark':[244,144,()=>smallRing('#fff')],
 'Mail/pigeon_1':[F,F,pigeon(0)],'Mail/pigeon_2':[F,F,pigeon(1)],'Mail/pigeon_3':[F,F,pigeon(2)],
 ...Object.fromEntries(paper.map((f,i)=>['Mail/paper_'+(i+1),[52,52,f]])),
 'Light/gold_light':over(goldLight),'Light/slot_light':[192,202,slotLight],'Light/rays':[F,F,rays],'Light/streak':[F,64,streak],'Light/ring':[F,F,ring]};
exports.big={ // each a texture of its own
 'Big/room':[ROOM,1680,room],'Big/counter':[ROOM,860,counter],'Big/shelf':grow([1072,200,shelf],[2,2,2,2]),'Big/mat':[1060,160,mat],'Big/sign':[480,200,()=>board(460,'POST OFFICE')],'Big/plate':[640,200,()=>board(620)],'Big/postmark':[512,512,()=>inkRing('#fff4dc',.9)],
 'Icons/undo':[F,F,icon(undo)],'Icons/takeout':[F,F,icon(takeOut)],'Icons/magnet':[F,F,icon(magnet)],'Icons/flag':[F,F,icon(()=>at(flag(),-6,4,.88))],'Icons/lock':[128,128,()=>low(at(lock(),62,68,.8),{k:.7})]};
exports.hub=[F,F,icon(()=>at(hub(),-2,-4,.8))];
Object.assign(exports,{text,low,blob,letter,bag,hornlet,parcel,SLOT,TOP,grow});
