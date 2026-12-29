// The route through the town and the album. Buildings stand on (0,0) = the middle of their bottom edge, which is also their pivot.
const fs=require('fs'),path=require('path');
const {lin,rad,p,line,c,el,rr,g,at,rng,lit}=require('./lib'),T=require('./tiles'),{low,letter,hornlet,text,grow}=require('./pieces');const {st,shine,many,clip,star}=T;
const D='#3a1c2a',s=(k=D,w=7)=>st(k,w),GLASS=()=>lin(['#fff3b0','#ffc04a']);
const tree=(x,y,k,a='#5fb56a',b='#2a7550')=>at(el(4,0,50,11,'#1c0f33','opacity=".3"')+rr(-9,-44,18,46,5,'#7a4a32',s('#3a1c2a',5))+[[-34,-66,34],[34,-66,34],[0,-104,42],[0,-62,40]].map(([x,y,r])=>c(x,y,r,b,s('#123f38',10))).join('')+[[-34,-66,33],[34,-66,33],[0,-104,41],[0,-62,39]].map(([x,y,r])=>c(x,y,r,lin([a,b]))).join('')+shine('M-26 -118Q-16 -132 2 -134',7,.4),x,y,k);
const pine=(x,y,k)=>at(el(4,0,42,10,'#1c0f33','opacity=".3"')+rr(-8,-24,16,26,4,'#7a4a32',s('#3a1c2a',5))+[[0,56,70],[-38,46,62],[-74,34,56]].map(([y,w,h])=>p(`M${-w} ${y-18}L0 ${y-18-h}L${w} ${y-18}Q0 ${y-4} ${-w} ${y-18}Z`,lin(['#4fa884','#1f6658']),s('#0f3a3c',6))).join(''),x,y,k);
const bush=(x,y,k,f)=>at(el(2,0,52,9,'#1c0f33','opacity=".3"')+[[-28,-16,24],[28,-16,24],[0,-28,30]].map(([x,y,r])=>c(x,y,r,'#2a7550',s('#123f38',10))).join('')+[[-28,-16,23],[28,-16,23],[0,-28,29]].map(([x,y,r])=>c(x,y,r,lin(['#6fc573','#2f7f55']))).join('')+(f?[[-30,-22],[2,-38],[26,-16],[-6,-12]].map(([x,y])=>c(x,y,7,f,s('#6b2040',3))).join(''):''),x,y,k);
const lamp=(x,y,k=1)=>at(c(0,-150,66,rad([[0,'#ffe28a',.55],[1,'#ffb040',0]],.5,.5,.5))+el(2,0,24,7,'#1c0f33','opacity=".35"')+rr(-13,-12,26,14,4,'#4a3a7a',s('#1c1238',5))+line('M0 -10V-122','#1c1238',15)+line('M0 -10V-122','#5a4a94',6)+p('M-20 -128L-15 -170H15L20 -128Z',lin(['#fffbe0','#ffd24a']),s('#1c1238',6))+p('M-24 -168Q0 -200 24 -168Z','#5a4a94',s('#1c1238',6)),x,y,k);
const bench=(x,y)=>at(rr(-46,-34,92,10,4,'#d98f4a',s(D,5))+rr(-50,-18,100,12,4,'#c97a3c',s(D,5))+line('M-36 -6V4M36 -6V4',D,8),x,y);
const flowers=(x,y,n,k,seed)=>{const r=rng(seed);return many(n,()=>{const a=x+r()*130-65,b=y+r()*54-27;return line(`M${a} ${b}v13`,'#1f6b4a',4)+c(a,b,7.5,k,s('#5a2048',3))+c(a,b,2.5,'#ffe28a');});};

// ---------- houses
const window_=(x,y,w=44,h=54,k=D)=>rr(x-w/2,y-h,w,h,7,GLASS(),s(k,6))+line(`M${x} ${y-h+3}V${y-3}M${x-w/2+3} ${y-h/2}H${x+w/2-3}`,k,5)+rr(x-w/2-6,y-3,w+12,10,3,'#fff0d6',s(k,5));
const door=(x,k,w=54,h=82,o=D)=>p(`M${x-w/2} 0V${-h+w/2}A${w/2} ${w/2} 0 0 1 ${x+w/2} ${-h+w/2}V0Z`,lin(k),s(o))+c(x,-h+w/2+2,w*.2,'#ffe07a',s(o,5))+c(x+w*.24,-h*.34,5,'#ffd23a',s(o,3));
const wall=(w,h,k,x=0)=>rr(x-w/2,-h,w,h+2,5,lin(k),s());
const tiles=(id,d,k,o)=>{const y=[...d.matchAll(/[ML]-?\d+ (-?\d+)/g)].map(m=>+m[1]),x=[...d.matchAll(/[ML](-?\d+)/g)].map(m=>+m[1]),X=Math.min(...x),Y=Math.min(...y),n=(Math.max(...x)-X)/26|0,m=(Math.max(...y)-Y)/26|0; // no larger than the roof: resvg stops at what lies far outside
 return p(d,lin(k),s(o))+clip(id,p(d,'#fff'),many(m,j=>line(many(n,i=>`M${X+i*26+j%2*13} ${Y+14+j*26}q13 16 26 0`),o,4,'opacity=".35"')))+p(d,'none',s(o));};
const chimney=(x,y)=>rr(x-14,y-46,28,60,4,'#c9705a',s())+rr(x-19,y-54,38,14,5,'#e89a7a',s());
const ground=w=>el(4,0,w/2+20,15,'#1c0f33','opacity=".4"');
const stand=q=>(w,h)=>low(at(q(),w/2,h-34),{drop:[4,6]});
const house=[
 ()=>ground(210)+chimney(56,-184)+wall(200,122,['#fff0d6','#e6bd92'])+tiles('h1','M-124 -110L0 -234L124 -110Z',['#ff7a6a','#b8283e'],'#5c1024')+c(0,-152,19,GLASS(),s())+line('M0 -170V-134M-18 -152H18',D,4)+door(-44,['#4ab8c8','#1f7a94'])+window_(44,-32),
 ()=>ground(160)+chimney(-38,-240)+wall(150,212,['#ffd9c0','#d9906e'])+p('M-86 -204V-232H-58V-260H-30V-286H30V-260H58V-232H86V-204Z',lin(['#6a9af0','#2f56b8']),s('#152a66'))+rr(-20,-262,40,34,17,GLASS(),s('#152a66',6))+window_(-34,-126)+window_(34,-126)+door(-32,['#f0b04a','#c06a1c'],50,78)+window_(36,-30),
 ()=>ground(270)+wall(250,92,['#f4f0d0','#cfc48c'])+tiles('h3','M-148 -84L-112 -164H112L148 -84Z',['#7ad08a','#2a7f58'],'#0f4034')+chimney(74,-160)+window_(-84,-22,50,50)+window_(84,-22,50,50)+p('M-44 -70L0 -112L44 -70Z',lin(['#fff0d6','#e6bd92']),s())+door(0,['#e85a6a','#a8243c'],52,72)+line('M-40 -66V0M40 -66V0',D,14)+line('M-40 -66V0M40 -66V0','#fff0d6',5),
 ()=>ground(230)+wall(150,130,['#ead8f8','#b49ad4'],34)+tiles('h4','M-50 -122L-14 -196H84L124 -122Z',['#b48cff','#6a3fcf'],'#32176f')+rr(-116,-196,88,198,5,lin(['#f4e8ff','#c0a6dc'],0,0,1,0),s())+p('M-128 -190L-72 -298L-16 -190Q-72 -172 -128 -190Z',lin(['#b48cff','#6a3fcf']),s('#32176f'))+line('M-72 -298V-326',D,7)+p('M-70 -326L-36 -316L-70 -304Z','#ffc62e',s(D,5))+window_(-72,-112,40,52)+window_(-72,-34,40,44)+door(12,['#5cc98a','#23805a'])+window_(74,-34,42,50),
 ()=>ground(230)+wall(214,150,['#ffe6b0','#e0a860'])+tiles('h5','M-124 -142L-100 -232H100L124 -142Z',['#4fd0c4','#177a84'],'#0a3f4c')+p('M-34 -160V-196L0 -224L34 -196V-160Z','#fff0d6',s())+rr(-17,-198,34,34,5,GLASS(),s(D,5))+rr(-94,-62,104,50,6,GLASS(),s())+line('M-42 -60V-14',D,5)+door(56,['#8a5cd0','#4a2a94'],52,78)+many(4,i=>p(`M${-104+i*31} -92H${-73+i*31}V-62A15.5 13 0 0 1 ${-104+i*31} -62Z`,i%2?'#fff7ee':'#ff8a4a',s('#7f3012',5))),
];
const big=()=>ground(370)+chimney(-90,-262)+chimney(90,-262)+wall(340,190,['#fff0d6','#dba878'])+tiles('b1','M-196 -180L-150 -280H150L196 -180Z',['#e0506a','#8c1f48'],'#4a0c2a')+many(2,i=>at(p('M-62 -168L0 -262L62 -168Z',lin(['#fff0d6','#eec79c']),s())+p('M-76 -160L0 -276L76 -160L58 -160L0 -248L-58 -160Z','#a82a50',s('#4a0c2a',6))+c(0,-192,17,GLASS(),s(D,6)),i?104:-104,0))+many(2,i=>window_(i?104:-104,-104,58,54)+window_(i?104:-104,-28,58,54))
 +p('M-60 -118H60V-134Q0 -168 -60 -134Z',lin(['#ffd766','#d98a1c']),s('#5a2c08'))+door(0,['#4a7ae0','#22409c'],72,108)+line('M-52 -116V0M52 -116V0',D,20)+line('M-52 -116V0M52 -116V0','#fff7ee',9)+rr(-70,-6,140,14,4,'#e8d0b0',s(D,6));
const ART=path.join(__dirname,'../../Assets/Games/Merge/Art/Shop'),shopParts={base:[60,250,904,700],roof:[150,60,724,350],sign:[300,330,424,140],door:[404,560,216,304],window:[616,580,208,220],awning:[190,440,644,140],garden:[76,728,360,192],cart:[608,700,352,232]}; // the flower shop of its own game, places as in Tools/FlowerShop/shop.js
const shop=()=>`<g transform="scale(.46) translate(-512 -900)">`+Object.entries(shopParts).map(([n,[x,y,w,h]])=>`<image x="${x}" y="${y}" width="${w}" height="${h}" href="data:image/png;base64,${fs.readFileSync(path.join(ART,n+'.png')).toString('base64')}"/>`).join('')+'</g>';
const station=()=>ground(420)+wall(400,140,['#ffd9a8','#d08a58'])+tiles('s1','M-222 -130L-190 -206H190L222 -130Z',['#5a8ad0','#2a4a94'],'#14244f')+many(4,i=>window_([-160,-100,100,160][i],-46,42,60))
 +rr(-62,-262,124,264,5,lin(['#ffe6c0','#dca070']),s())+p('M-78 -254L0 -342L78 -254Z',lin(['#5a8ad0','#2a4a94']),s('#14244f'))+line('M0 -340V-366',D,7)+c(0,-366,7,'#ffd23a',s(D,4))+c(0,-206,38,'#fff',s(D,8))+line('M0 -206V-230M0 -206L16 -196','#2a1c50',7)+c(0,-206,5,'#e0384a')
 +p('M-42 0V-74A42 42 0 0 1 42 -74V0Z','#4a2440',s())+p('M-24 0V-66A24 24 0 0 1 24 -66V0Z',GLASS())+rr(-90,-152,180,34,8,lin(['#3a6ab8','#1f3f80']),s('#14244f',6))+text('STATION',0,-127,24,'#fff4da','#14244f')+many(8,i=>p(`M${(i<4?-204:72)+i%4*33} -106h33v22a16.5 12 0 0 1 -33 0Z`,i%2?'#fff7ee':'#e0506a',s('#5c1024',5)))+line('M-200 -84V0M200 -84V0',D,12)+line('M-200 -84V0M200 -84V0','#5a8ad0',4);
const post=()=>{const o='#4a1028',stone=()=>lin(['#fff4e0','#e6c09a']),roof=()=>lin(['#e0506a','#8c1f48']);
 return ground(620)+wall(580,220,['#ffe6cc','#d99c78'])+rr(-306,-240,612,26,5,stone(),s())+many(2,i=>at(rr(-62,-268,124,30,4,stone(),s())+tiles('po'+i,'M-74 -262L-48 -330H48L74 -262Z',['#e0506a','#8c1f48'],o),i?220:-220,0))
  +rr(-100,-372,200,140,5,stone(),s())+p('M-114 -366C-114 -470 -60 -500 0 -502C60 -500 114 -470 114 -366Z',roof(),s(o))+line('M-52 -372C-56 -440 -34 -480 0 -500C34 -480 56 -440 52 -372',o,5,'opacity=".5"')+line('M0 -500V-548',D,8)+p('M2 -548L58 -532L2 -512Z','#ffc62e',s(D,6))+c(0,-322,40,'#fff',s(D,8))+line('M0 -322V-346M0 -322L16 -312','#2a1c50',8)+c(0,-322,6,'#e0384a')+many(4,i=>line('M0 -31V-26','#2a1c50',5,`transform="translate(0 -322) rotate(${i*90})"`))
  +[-240,-178,178,240].map(x=>window_(x,-128,46,62)+window_(x,-34,46,62)).join('')+p('M-146 -196L0 -270L146 -196Z',stone(),s())+at(hornlet('#a8203c',11),0,-218,.8)+rr(-146,-200,292,42,5,lin(['#c9304c','#8c1838']),s(o))+text('POST OFFICE',0,-168,34,'#ffeec2',o)
  +rr(-136,-160,272,160,0,'#6b3048')+door(0,['#4a7ae0','#22409c'],84,130)+[-118,-66,66,118].map(x=>rr(x-13,-158,26,158,3,stone(),s(D,6))+rr(x-19,-160,38,13,3,'#fff4e0',s(D,5))).join('')+rr(-164,-10,328,14,3,'#f4dcc0',s(D,6))+rr(-182,2,364,14,3,'#e0c0a0',s(D,6));};

// ---------- street pieces, 1440 x 1150, one above the other, every second one mirrored: only then the road goes on without a bend.
const SW=1440,SH=1150,STOPS=[0,1,2,3,4].map(i=>[SW/2+(i%2?-1:1)*80,SH-115-i*230]); // the stops 1 to 5 of a street; the house stands on the other side
const HOUSES=STOPS.map(([x,y],i)=>[SW/2+(i%2?1:-1)*(i==4?268:250),y+28]); // the bottom middle of each house
const roadPath=()=>{const q=[[SW/2-80,SH+115],...STOPS,[SW/2-80,-115]];let d=`M${q[0]}`;for(let i=1;i<q.length;i++){const [a,b]=[q[i-1],q[i]],m=(a[1]+b[1])/2;d+=`C${a[0]} ${m} ${b[0]} ${m} ${b[0]} ${b[1]}`;}return d;};
const GRASS='#3f8272';
const cobble=(d,seed)=>{const r=rng(seed),B=[[SW/2-80,SH+115],...STOPS,[SW/2-80,-115]],mid=y=>{for(let i=1;i<B.length;i++)if(y>=B[i][1]){const t=(B[i-1][1]-y)/(B[i-1][1]-B[i][1]),k=t<.5?4*t*t*t:1-Math.pow(-2*t+2,3)/2;return B[i-1][0]+(B[i][0]-B[i-1][0])*k;}return SW/2;};
 return many(46,i=>{const y=24+i*24;return many(3,j=>r()<.42?'':rr(mid(y)-38+j*28+(i%2)*10+r()*6-8,y-6,20+r()*8,12,6,'#a8785e','opacity=".5"'));});};
const street=(seed,props)=>()=>{const r=rng(seed),d=roadPath();
 return rr(0,0,SW,SH,0,GRASS)+many(9,i=>p(blobAt(120+r()*1200,130+r()*890,90+r()*70,r),i%2?'#4a9079':'#37746c','opacity=".55"'))
  +many(46,()=>{const x=30+r()*1380,y=40+r()*1080;return line(`M${x} ${y}l-6 -13M${x+5} ${y}l1 -17M${x+10} ${y}l7 -12`,'#6fb890',4,'opacity=".6"');})
  +line(d,'#2a4a50',126,'opacity=".45" transform="translate(0 8)"')+line(d,'#7a4a48',122)+line(d,'#e0b48c',108)+line(d,'#ecc8a0',78,'opacity=".6"')+cobble(d,seed)+props();};
const blobAt=(x,y,k,r)=>{const n=9,q=Array.from({length:n},(_,i)=>{const a=i/n*2*Math.PI,m=k*(.8+r()*.3);return [x+m*1.5*Math.cos(a),y+m*.7*Math.sin(a)];}),m=(a,b)=>`${(a[0]+b[0])/2} ${(a[1]+b[1])/2}`;return `M${m(q[n-1],q[0])}`+q.map((a,i)=>`Q${a} ${m(a,q[(i+1)%n])}`).join('')+'Z';};
const pond=(x,y)=>at(p(blobAt(0,0,104,rng(4)),'#2a5a5c',s('#1f4a50',10))+p(blobAt(0,-2,98,rng(4)),lin(['#6ac8e8','#2f7fc0']))+line('M-80 -20h44M10 24h56M-30 44h30','#d8f4ff',6,'opacity=".7"')+at(p('M-26 4Q-30 -14 -10 -12Q-4 -34 14 -32Q26 -28 20 -14Q32 0 18 8Q-10 16 -26 4Z','#fff',s('#4a5a7a',5))+p('M20 -24L34 -20L20 -14Z','#ff9a2e',s('#7a3a0c',3))+c(12,-22,3,'#1c0c28'),-24,2)+el(62,-28,20,8,'#4fb070',s('#1f6b4a',4))+c(66,-34,7,'#ff9ac0',s('#8c2a5c',3)),x,y);
const fountain=(x,y)=>at(el(4,30,112,26,'#1c0f33','opacity=".3"')+p('M-104 0Q-98 44 0 46Q98 44 104 0Z',lin(['#d8d0e8','#9a8cb8']),s('#3a2c58'))+el(0,0,104,28,'#efe8f8',s('#3a2c58'))+el(0,0,86,20,'#5ab8e8')+rr(-13,-62,26,64,6,lin(['#efe8f8','#b0a4cc']),s('#3a2c58'))+p('M-50 -74Q-44 -46 0 -44Q44 -46 50 -74Z',lin(['#efe8f8','#b0a4cc']),s('#3a2c58'))+el(0,-74,50,13,'#5ab8e8',s('#3a2c58',6))+line('M0 -80V-112M-6 -104Q-34 -120 -40 -82M6 -104Q34 -120 40 -82','#c8f0ff',8)+line('M-46 -62Q-66 -40 -66 -6M46 -62Q66 -40 66 -6','#c8f0ff',7,'opacity=".9"'),x,y);
const stall=(x,y)=>at(el(4,2,92,12,'#1c0f33','opacity=".3"')+line('M-70 0V-104M70 0V-104',D,13)+line('M-70 0V-104M70 0V-104','#d99c62',5)+rr(-80,-50,160,50,6,lin(['#c97a3c','#8a4722']),s())+[-56,-28,0,28,56].map((x,i)=>c(x,-54,14,['#ff6a5c','#ffb52e','#8bd06a','#ff6a5c','#ffb52e'][i],s(D,5))).join('')+many(6,i=>p(`M${-90+i*30} -132H${-60+i*30}V-100A15 13 0 0 1 ${-90+i*30} -100Z`,i%2?'#fff7ee':'#5a8ad0',s('#14244f',5))),x,y);
const fence=(x,y,n)=>many(1,()=>line(`M${x} ${y-14}h${n*24}M${x} ${y-30}h${n*24}`,'#8c7098',7)+many(n+1,i=>p(`M${x-6+i*24} ${y}v-38l6 -9l6 9v38Z`,'#efe0f0',s('#4a3260',4))));
const field=(x,y)=>at(rr(-110,-50,220,104,16,'#7a4a3a',s('#3a2030',6))+many(4,i=>line(`M-94 ${-30+i*24}H94`,'#5a3230',7))+many(4,j=>many(7,i=>j%2?c(-84+i*28,-36+j*24,10,'#ff9a3a',s('#7a3a0c',4)):c(-84+i*28,-36+j*24,9,'#8bd06a',s('#1f6b3a',4)))),x,y);
const edgeTrees=(a,b)=>a.map(([x,y,k,t])=>t?pine(x,y,k):tree(x,y,k,b?'#f0a85a':undefined,b?'#b8563a':undefined)).join('');
// Room between the houses, for feet: left y 180 to 290 and 640 to 750, right 400 to 520 and 900 to 1010. What stands lower is drawn later.
const streets=[
 street(3,()=>edgeTrees([[70,230,1],[1380,250,1.1],[60,470,.9,1],[1350,560,1,1],[80,760,1.1],[1390,800,.95],[60,1060,1,1],[1370,1100,1.05]])+flowers(400,215,7,'#ffd23a',6)+bench(340,276)+lamp(240,286)+pond(1095,455)+flowers(320,690,9,'#ff7aa0',8)+fence(226,742,9)+pine(1010,985,.8)+pine(1100,1005,1)+bush(1190,1000,.8)),
 street(7,()=>edgeTrees([[60,190,1,1],[1380,190,1.05],[70,440,1.05],[1360,470,.95,1],[60,740,1,1],[1390,760,1.1],[70,1010,1.05],[1350,1060,.95]])+pine(250,262,.8)+pine(335,284,.95)+bush(425,284,.7)+at(fountain(0,0),1108,482,.8)+tree(280,742,.9)+bush(390,742,.9,'#ffd23a')+lamp(1190,1000)+stall(1070,995)),
 street(12,()=>edgeTrees([[70,240,1.05],[1370,210,1],[65,520,1],[1385,560,1.05],[70,800,.95],[1360,860,1.05],[60,1090,1],[1385,1120,1]],1)+tree(290,284,.95,'#ffc05a','#c8682e')+flowers(400,215,4,'#ffffff',5)+bench(440,276)+field(1105,455)+bush(290,712,.8,'#ff7aa0')+bush(390,716,.8,'#ff7aa0')+fence(236,748,8)+tree(1030,985,.8,'#f0885a','#a8443a')+tree(1130,1005,.95,'#ffc05a','#c8682e')),
];

// Above the last street: the road leaves over the hill, evening sky behind. As wide as a street, it goes on from a mirrored one.
const EH=640,roadEnd=()=>{const q=[];for(let i=-18;i<=20;i++){const t=.5+i/40;q.push([SW/2-80+160*(3*t*t-2*t*t*t),EH+115-230*(1.5*t-1.5*t*t+t*t*t),1]);}for(let i=1;i<=30;i++){const t=i/30;q.push([SW/2+80-120*(3*t*t-2*t*t*t),EH-115-(EH-115-262)*(1.5*t-1.5*t*t+t*t*t),1-.86*Math.pow(t,.8)]);}
 const side=(w,s)=>q.map(([x,y,k],i)=>{const a=q[Math.max(0,i-1)],b=q[Math.min(q.length-1,i+1)],X=b[0]-a[0],Y=b[1]-a[1],l=Math.hypot(X,Y);return `${(x-s*Y/l*w*k/2).toFixed(1)} ${(y+s*X/l*w*k/2).toFixed(1)}`;});return w=>`M${[...side(w,1),...side(w,-1).reverse()].join('L')}Z`;};
const end=()=>{const d=roadEnd(),far=(x,k)=>rr(x-26*k,250-44*k,52*k,60*k,0,'#6a4a8c')+p(`M${x-34*k} ${250-42*k}L${x} ${250-78*k}L${x+34*k} ${250-42*k}Z`,'#54397a')+rr(x-7*k,250-32*k,14*k,16*k,2,'#ffc870');
 return rr(0,0,SW,EH,0,lin([[0,'#4a3a8c'],[.22,'#a85a9c'],[.42,'#ffab7a'],[1,'#ffab7a']]))+c(980,196,58,'#ffe6a8')+c(980,196,110,rad([[0,'#ffe6a8',.5],[1,'#ffe6a8',0]],.5,.5,.5))+[[160,50],[420,86],[640,34],[1180,66],[1330,36]].map(([x,y])=>c(x,y,3,'#fff','opacity=".8"')).join('')
  +p('M0 226Q220 130 470 214T900 190T1440 204V400H0Z','#7a5296')+[[250,.8],[330,1],[408,.75],[1090,.8],[1170,1.05]].map(a=>far(...a)).join('')+p(`M0 262Q360 214 720 250T1440 246V${EH}H0Z`,lin([[0,'#5fa080'],[.45,GRASS],[1,GRASS]]))
  +p(d(126),'#2a4a50','opacity=".45" transform="translate(0 6)"')+p(d(122),'#7a4a48')+p(d(108),'#e0b48c')+p(d(78),'#ecc8a0','opacity=".6"')
  +edgeTrees([[250,330,.55,1],[330,345,.6],[1150,325,.55],[1240,340,.6,1],[70,420,.9],[1370,430,.95],[60,600,1,1],[1385,610,1.05]])+flowers(480,420,6,'#ff7aa0',6)+bush(420,520,.8,'#ffd23a');};

// ---------- the postman, his stops, stars, the letter
const postman=step=>(w,h)=>{const e='#1c1a4a',o=s(e),skin=()=>lin(['#ffd9b4','#f0a878']),coat=()=>lin(['#5a8af0','#2c4cb0']),k=step?-1:1;
 const leg=(x,up)=>rr(x-13,-52,26,up?34:44,8,'#3a3472',o)+rr(x-17,up?-24:-12,34,18,8,'#7a3a24',s('#3a1810',6));
 return low(at(el(0,2,54,12,'#1c0f33','opacity=".4"')+at(leg(-18,k>0)+leg(18,k<0),0,0)
  +at(at(rr(-11,-6,24,52,12,coat(),o)+c(1,46,11,skin(),s('#6b2a18',6)),-42,-108,1,k>0?38:12)+at(rr(-13,-6,24,52,12,coat(),o)+c(-1,46,11,skin(),s('#6b2a18',6)),42,-108,1,k>0?-14:-44)
   +p('M-40 -118Q-46 -60 -44 -40Q0 -26 44 -40Q46 -60 40 -118Z',coat(),o)+line('M0 -104V-38',e,5)+[-88,-64].map(y=>c(9,y,5,'#ffd23a',s('#6b3806',3))).join('')+line('M30 -116L-40 -58','#7a3a18',15)+line('M30 -116L-40 -58','#e09a4a',6)+rr(-68,-66,50,42,8,lin(['#f0b060','#b86a28']),s('#5a2c10'))+p('M-68 -58Q-68 -66 -60 -66H-26Q-18 -66 -18 -58L-43 -40Z',lin(['#ffc880','#d08438']),s('#5a2c10',5))
   +p('M-48 -176C-54 -160 -52 -148 -46 -142H46C52 -148 54 -160 48 -176Z','#a84a1c',s('#5a200c'))+c(-45,-150,10,skin(),s('#6b2a18',6))+c(45,-150,10,skin(),s('#6b2a18',6))+p('M-42 -176H42V-146C42 -118 22 -108 0 -108S-42 -118 -42 -146Z',skin(),s('#6b2a18'))
   +el(-16,-148,6.5,9,'#2a1208')+el(16,-148,6.5,9,'#2a1208')+c(-18,-152,2.5,'#fff')+c(14,-152,2.5,'#fff')+c(-27,-133,7,'#ff8a7a','opacity=".7"')+c(27,-133,7,'#ff8a7a','opacity=".7"')+line('M-10 -128Q0 -118 10 -128','#8c2a1c',5)+line('M-3 -138Q0 -134 4 -138','#c8704a',5)
   +p('M-50 -178C-60 -224 60 -224 50 -178Z',coat(),o)+rr(-50,-188,100,16,6,'#e0384a',o)+p('M-46 -172Q0 -150 46 -172Q40 -158 0 -154Q-40 -158 -46 -172Z','#22307c',s(e,6))+at(hornlet('#ffd23a',9),-2,-196,.42),0,k>0?-3:-3,1,k*2.5),w/2,h-18),{k:.7,drop:[2,5]});};
const stop=k=>()=>low(at(el(0,6,56,46,k?'#5c0a18':'#3a2466')+el(0,0,54,46,lin(k?['#ff7a80','#c8203c']:['#b48cff','#6a3fcf']),s(k?'#5c0a18':'#3a2466',6))+el(0,-3,41,33,lin(['#fffaf0','#ffe6c0']),s(k?'#8c1428':'#4a2c94',5)),64,58),{k:.6});
const starPic=full=>()=>low(star(64,66,50,full?lin(['#fff08a','#f09a14']):lin(['#8a7a9c','#5e4e74']),st(full?'#7a3c06':'#33264a',9))+(full?shine('M46 56L56 50',7,.9):star(64,68,30,'#4a3c60')),{k:.8});
const letterPic=()=>low(at(at(rr(-78,-56,156,112,10,lin(['#fffaf0','#ffe0b0']),st('#6b3d1c',9))+line('M-72 50L-14 0M72 50L14 0','#c9955c',7)+p('M-76 -50Q0 40 76 -50Q70 -56 60 -56H-60Q-70 -56 -76 -50Z',lin(['#ffffff','#ffebc8']),st('#6b3d1c',8))+at(p('M0 26C-40 0 -30 -26 -14 -26C-4 -26 0 -18 0 -14C0 -18 4 -26 14 -26C30 -26 40 0 0 26Z',lin(['#ff6a72','#c4102c']),st('#5c0a1c',6)),0,0,.98),0,0,1,-8),96,92));

// ---------- the album: a page with a place for the header and 2 x 3 stamps
const PW=1000,PH=1400;
const page=()=>rr(14,18,972,1372,34,'#1c0818','opacity=".4"')+rr(8,8,984,1368,34,lin(['#a83a50','#6b1c38']),st('#3a0c20',8))+rr(26,26,948,1332,24,'none','stroke="#e8b04a" stroke-width="4" stroke-dasharray="16 11"')+rr(42,42,916,1300,14,lin(['#fff8e6','#f6dfb6']),st('#8f5c34',5))
 +rr(62,62,876,1260,8,'none',st('#d9b27c',4))+[[62,62,0],[938,62,90],[938,1322,180],[62,1322,270]].map(([x,y,a])=>at(p('M-20 -20H86L-20 86Z',lin(['#ffd766','#d98a1c']),st('#6b3806',6))+c(12,12,10,'#fff0b0',st('#6b3806',4)),x,y,.7,a)).join('');
const goldFrame=()=>{const o=st('#6b3806',8),d='M8 34Q8 8 34 8H966Q992 8 992 34V1350Q992 1376 966 1376H34Q8 1376 8 1350ZM60 62V1322H940V62Z';
 return low(p(d,lin(['#fff08a','#f0a81c','#ffe070','#d9861a']),o+' fill-rule="evenodd"')+rr(34,34,932,1316,16,'none',st('#a85c0c',5))+[[34,34],[966,34],[34,1350],[966,1350]].map(([x,y])=>at(many(5,i=>el(0,-27,17,24,lin(['#ff8a9c','#c8143c']),st('#5c0a1c',5)+` transform="rotate(${i*72})"`)+'')+c(0,0,15,'#ffe070',st('#6b3806',5)),x>500?x-22:x+22,y>700?y-22:y+22)).join('')+at(p('M-62 32L-74 -44L-36 -14L0 -70L36 -14L74 -44L62 32Z',lin(['#ff6a86','#c8143c']),st('#5c0a1c',8))+[[-74,-48],[0,-74],[74,-48]].map(([x,y])=>c(x,y,10,'#fff',st('#5c0a1c',6))).join('')+star(0,2,20,'#fff3a0',st('#5c0a1c',4)),500,88,.86),{drop:[0,5],k:.9});};
const place=full=>()=>{const q=many(28,i=>i),t=T.edge;
 return full?low(rr(14,14,292,300,20,lin(['#ffe07a','#e0951f']),st('#6b3806',8))+rr(32,32,256,264,10,lin(['#8c2a48','#6b1c38']),st('#6b3806',6))+[[32,32,0],[288,32,90],[288,296,180],[32,296,270]].map(([x,y,a])=>at(p('M-6 -6H34L-6 34Z','#fff0b0',st('#6b3806',5)),x,y,1,a)).join(''),{k:.7,drop:[2,6]})
  :rr(18,18,284,292,18,'#e6c896',st('#b98a58',5))+`<g transform="translate(42.2 30.5) scale(.92)">`+p(t,'#cfa873',st('#a87a4a',5)+' stroke-dasharray="12 10"')+'</g>';};
const HW=816,HH=230,sky=k=>rr(6,6,HW-12,HH-12,20,lin(k),st('#5a2c1c',7));
const header=(k,hill,q)=>()=>clip('hd',rr(6,6,HW-12,HH-12,20,'#fff'),sky(k)+many(3,i=>c([90,430,610][i],[52,40,78][i],[3,4,3][i],'#fff','opacity=".7"'))+p('M0 176Q200 120 440 168T876 140V230H0Z',hill[0])+p('M0 196Q260 164 520 192T876 178V230H0Z',hill[1])+q())+rr(6,6,HW-12,HH-12,20,'none',st('#5a2c1c',7));
const kind=(k,x,y,z,a=0)=>low(at(T.all[k](),x,y,z,a),{k:.6,drop:[2,4]});
const jar=(x,k,n)=>at(rr(-38,-96,76,96,16,'#e8f6ff',st('#3a4a7a',6)+' fill-opacity=".85"')+clip('j'+n,rr(-34,-92,68,88,13,'#fff'),many(12,i=>c(-24+i%3*24+(i/3|0)%2*8,-12-(i/3|0)*19,12,k[i%k.length],st('#5a2040',4))))+rr(-30,-112,60,20,6,'#e0506a',st('#5c1024',6))+shine('M-26 -78V-34',7,.7),x,204);
const LAND=['#3d7f78','#2c6464'];
const headers={shop:header(['#ffb48c','#e8709a'],LAND,()=>at(shop(),676,206,.44)+kind('tulip',72,138,.62,-6)+kind('bee',148,86,.5,8)),
 station:header(['#8ab4f0','#d890c0'],LAND,()=>at(station(),670,208,.5)+line('M0 208H560','#3a2430',8)+many(14,i=>rr(8+i*40,206,20,14,2,'#7a4a32'))+kind('train',118,136,.76)),
 sweets:header(['#ffc4d0','#f08cb0'],['#c9527c','#a83a64'],()=>rr(510,204,310,30,0,'#8a4722',st('#43200c',6))+jar(566,['#ff6a72','#ffd23a','#5cd0f0'],1)+jar(660,['#8be36a','#fff0b0'],2)+jar(754,['#b48cff','#ff9ac0','#ffb43a'],3)+kind('candy',84,128,.7)+kind('cherries',176,140,.48,8)),
 post:header(['#ffcf8a','#e88a6a'],LAND,()=>at(post(),664,208,.36)+kind('postbox',72,136,.74)+kind('horn',164,128,.56,-6)),
 town:header(['#5a5ab8','#c078c0'],LAND,()=>at(house[1](),546,208,.5)+at(house[3](),642,206,.54)+at(house[0](),740,208,.5)+kind('lighthouse',72,124,.86)+kind('boat',168,160,.5))};

const foot=(w,h)=>[w/2,h-34],b=(w,k,q,h=k+12)=>[w,h,()=>stand(q)(w,h),foot(w,h)];
exports.town={ // the atlas of route and album
 ...Object.fromEntries(house.map((q,i)=>['Town/house_'+(i+1),b(...[[304,286],[232,336],[348,256],[304,372],[300,276]][i],q)])),
 'Town/house_big':b(460,358,big),'Town/flower_shop':b(460,436,shop),'Town/station':b(496,416,station),'Town/post_office':b(692,592,post),
 'Town/postman_1':grow([176,248,()=>postman(0)(176,248),[88,230]],[6,0,10,12]),'Town/postman_2':grow([176,248,()=>postman(1)(176,248),[88,230]],[6,0,10,12]),
 'Town/stop':grow([128,120,stop(0),[64,58]],[8,4,8,8]),'Town/stop_hard':grow([128,120,stop(1),[64,58]],[8,4,8,8]),'Town/star':[128,128,starPic(true)],'Town/star_empty':[128,128,starPic(false)],'Town/letter':grow([192,176,letterPic],[4,0,8,4]),
 'Album/place':grow([320,328,place(false),[160,166]],[6,2,6,10]),'Album/place_full':grow([320,328,place(true),[160,166]],[6,2,6,10]),
 ...Object.fromEntries(Object.entries(headers).map(([k,f])=>['Album/header_'+k,[HW,HH,f]]))};
exports.big={...Object.fromEntries(streets.map((f,i)=>['Big/street_'+(i+1),[SW,SH,f]])),'Big/town_end':[SW,EH,end],'Big/page':grow([PW,PH,page],[8,8,8,8]),'Big/gold_frame':grow([PW,PH,goldFrame],[8,8,8,8])};
Object.assign(exports,{STOPS,HOUSES,SW,SH,EH});
