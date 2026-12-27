// The shop, 1024 units square. Each part has an old and a restored picture with the same frame.
const { lin,rad,p,line,c,el,rr,g,at,rng,svg } = require('./lib');
const { leaf,daisy,tulip,rose,OUT } = require('./flowers');
const { star,pot,petal5 } = require('./items');
const fs=require('fs');const {Resvg}=require('@resvg/resvg-js');
const D='#4a2a18';
const s=(col,w=6)=>`stroke="${col}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const crack=(x,y,k=1)=>line(`M${x} ${y}l${14*k} ${22*k}l${-10*k} ${16*k}l${16*k} ${26*k}`,'#5a4438',5,'opacity=".7"');
const bush=(x,y,k,a,b)=>[[-44,0,36],[44,0,36],[0,-24,46],[0,8,44]].map(([dx,dy,r])=>c(x+dx*k,y+dy*k,r*k,rad([a,b]),s(OUT,5))).join('')+[[-40,0,31],[40,0,31],[0,-20,41],[0,6,41]].map(([dx,dy,r])=>c(x+dx*k,y+dy*k,r*k,rad([a,b]))).join('');
const parts={
 base:{r:[60,250,904,700],o:()=>'',n:()=>el(512,880,440,56,lin(['#7fd06a','#3f9a52']),s('#1f6b38'))+p('M420 850L604 850L680 930L344 930Z',lin(['#e8d3b5','#b8946c']),s('#6b4a2e',5))+line('M400 890L624 890M512 850L512 930','#8f6d4b',4,'opacity=".6"')+rr(210,390,604,470,14,lin(['#fff0d6','#e9c394']),s(D,8))+Array.from({length:6},(_,i)=>line(`M222 ${452+i*66}L802 ${452+i*66}`,'#cf9f6b',4,'opacity=".45"')).join('')+rr(210,816,604,44,10,lin(['#b98a62','#7d5233']),s(D,7))},
 roof:{r:[150,60,724,350],
  o:()=>p('M200 396L286 150L738 150L824 396Z',lin(['#8a7f8f','#5b5166']),s('#2f2838',8))+[210,270,330].map(y=>line(`M${270-(y-210)*.34} ${y}L${754+(y-210)*.34} ${y}`,'#3f3649',5,'opacity=".7"')).join('')+p('M352 210L430 200L450 262L376 276Z','#2a2233',s('#2f2838',5))+p('M600 300L668 290L690 350L620 356Z','#2a2233',s('#2f2838',5))+line('M346 190L440 280M600 280L690 350','#a07a52',14),
  n:()=>rr(640,92,64,110,8,lin(['#e08a6a','#a84a34']),s(D,7))+rr(630,80,84,24,8,lin(['#f5b093','#c9654a']),s(D,7))+p('M196 398L286 140L738 140L828 398Z',lin(['#b48cff','#6a3fcf']),s('#32176f',8))+[0,1,2,3].map(r=>Array.from({length:9+r},(_,i)=>{const y=168+r*58,w=(452+r*41)/(9+r),x=286-r*20.5+i*w;return p(`M${x} ${y}Q${x+w/2} ${y+58} ${x+w} ${y}`,'none',s('#3f1f8a',5)+' opacity=".55"');}).join('')).join('')+line('M304 156L700 156','#fff',7,'opacity=".45"')+c(512,268,50,lin(['#fff6d8','#f2c25a']),s('#94600f',7))+at(petal5(),512,268,.68)+star(782,128,12)+star(222,190,10)},
 sign:{r:[300,330,424,140],
  o:()=>at(rr(-170,-42,340,84,12,lin(['#a58a72','#6f5846']),s('#3a2a1e',7))+line('M-140 -10L-60 -14M-20 6L70 0M90 -16L140 -12','#4a382a',7,'opacity=".6"')+crack(100,-34,.8),512,404,1,-7),
  n:()=>rr(322,350,380,102,24,lin(['#ff9cc2','#e3387c']),s('#8c1748',8))+rr(336,362,352,78,16,'none','stroke="#ffd9e8" stroke-width="5"')+[380,644].map(x=>at(petal5(),x,401,.6)).join('')+at(daisy(),446,401,.5)+at(rose(),512,401,.56)+at(daisy(),578,401,.5)},
 awning:{r:[190,440,644,140],
  o:()=>p('M214 460L810 460L824 520L790 548L742 512L700 556L640 516L560 540L520 510L430 552L370 514L300 540L262 512L200 530Z',lin(['#9c8f86','#6b5f5a']),s('#38302c',7))+line('M300 470L290 520M460 470L456 520M640 470L648 510','#4a413c',6,'opacity=".6"'),
  n:()=>Array.from({length:10},(_,i)=>{const w=59.6,x=214+i*w,k=i-4.5,x2=202+i*62;return p(`M${x} 456L${x+w} 456L${x2+62} 536Q${x2+31} 578 ${x2} 536Z`,i%2?'#fff7ee':lin(['#ff8fae','#dc2f68']),s('#7f1238',6));}).join('')+rr(206,446,612,22,10,lin(['#ffb3c8','#e0487c']),s('#7f1238',6))},
 door:{r:[404,560,216,304],
  o:()=>rr(434,574,156,280,10,lin(['#8f7a68','#5c4a3d']),s('#2f221a',8))+[474,512,550].map(x=>line(`M${x} 586L${x} 846`,'#2f221a',5,'opacity=".6"')).join('')+line('M420 660L604 610M424 740L600 790','#b08a5e',22)+line('M420 660L604 610M424 740L600 790','#3a2a1e',2),
  n:()=>rr(430,570,164,286,18,lin(['#fff3dc','#e0b780']),s(D,7))+rr(444,584,136,270,12,lin(['#8fd6ff','#3d8fe0']),s('#174f80',7))+rr(464,606,96,118,12,lin(['#fff7c9','#ffd97a']),s('#174f80',6))+line('M512 606L512 724M464 664L560 664','#174f80',6)+line('M478 622L496 640','#fff',7,'opacity=".8"')+rr(464,748,96,82,8,lin(['#7cc4f5','#3480cf']),s('#174f80',5))+c(566,752,9,'#ffe27a',s('#94600f',4))+g(leaf(26,13,492,640,-70)+leaf(26,13,532,640,70)+leaf(26,13,490,660,-120)+leaf(26,13,534,660,120))+at(petal5(),512,650,.4)},
 window:{r:[616,580,208,220],
  o:()=>rr(650,600,140,176,8,'#2a2438',s('#3a2a1e',8))+line('M720 600L720 776M650 688L790 688','#6f5846',10)+line('M640 640L800 606M640 726L800 758','#b08a5e',22)+p('M664 616L700 650L668 660Z','#8fa4b8','opacity=".6"'),
  n:()=>rr(646,594,148,166,14,lin(['#fff7c9','#ffce7a']),s(D,8))+at(tulip(),684,716,.42)+at(rose(),722,722,.4)+at(daisy(),758,716,.44)+line('M720 594L720 700M646 660L794 660',D,6)+line('M662 612L686 636M662 630L672 640','#fff',7,'opacity=".8"')+rr(634,748,172,38,8,lin(['#d99c62','#9c5f34']),s(D,6))+[660,700,740,780].map((x,i)=>leaf(28,14,x,752,-20+i*14)+at(i%2?petal5():daisy(),x,738,.28)).join('')},
 lamps:{r:[208,560,220,192],
  o:()=>line('M262 600L300 600L300 640','#4a413c',9)+p('M282 640L318 640L326 690L274 690Z','#5a5160',s('#2a2430',6))+crack(296,646,.5)+line('M372 580L372 600','#4a413c',8),
  n:()=>[270,366].map(x=>c(x,672,58,rad([[0,'#fff3a0',.85],[1,'#ffcf4a',0]],.5,.5,.5))+line(`M${x} 576L${x} 632`,'#3a2f5f',9)+p(`M${x-30} 646Q${x} 606 ${x+30} 646Z`,lin(['#8a6be0','#4d2fa3']),s('#2a1560',6))+p(`M${x-22} 648L${x+22} 648L${x+14} 700L${x-14} 700Z`,lin(['#fffbe0','#ffd24a']),s('#94600f',6))+rr(x-15,698,30,11,5,'#4d2fa3',s('#2a1560',5))).join('')},
 garden:{r:[76,728,360,192],
  o:()=>el(250,872,140,30,lin(['#7d6049','#4c382b']),s('#2f221a',5))+[[150,-30],[200,14],[262,-12],[322,26]].map(([x,r])=>at(line('M0 0Q-6 -30 6 -62M2 -30L22 -48','#7a6a4a',8),x,872,1,r)).join(''),
  n:()=>el(256,880,156,30,lin(['#8a5433','#4f2b1d']),s('#3a2018',5))+bush(150,844,.8,'#a5ec7e','#2f9f4a')+bush(352,846,.72,'#a5ec7e','#2f9f4a')+[[206,800,'t'],[252,776,'d'],[300,800,'r'],[228,846,'d'],[280,842,'t']].map(([x,y,k])=>line(`M${x} 878L${x} ${y}`,OUT,9)+line(`M${x} 878L${x} ${y}`,'#5cc654',4)+at(k==='t'?tulip(x>250?'#ffd27a':'#ff8fb8',x>250?'#f59322':'#e3286f',x>250?'#9a4d0c':'#94164a'):k==='d'?daisy():rose(),x,y,.5)).join('')+at(petal5(),150,826,.4)+at(petal5(),352,828,.38)+Array.from({length:8},(_,i)=>rr(112+i*37,874,22,42,8,'#fffaf0',s('#a08a78',4))).join('')},
 cart:{r:[608,700,352,232],
  o:()=>at(p('M-110 -50L110 -50L90 24L-90 24Z',lin(['#8f7a68','#5c4a3d']),s('#2f221a',7))+line('M-98 -16L98 -16','#2f221a',5,'opacity=".6"')+c(-50,44,30,'none',s('#3a2a1e',10))+line('M-50 14L-50 74M-80 44L-20 44','#3a2a1e',6),790,856,1,9),
  n:()=>line('M900 822L946 790','#6b3d1c',14)+line('M900 822L946 790','#d99c62',6)+[[700,784,'r'],[748,766,'d'],[796,760,'t'],[844,772,'r'],[884,790,'d']].map(([x,y,k],i)=>leaf(46,22,x-14,y+40,-24)+leaf(46,22,x+14,y+40,24)+at(k==='t'?tulip('#d8a8ff','#8a45e0','#4a1c8c'):k==='d'?daisy():rose(i?'#ffd58a':'#ff7a86',i?'#f59a22':'#d81f3f',i?'#95500c':'#7e0e28'),x,y,.6)).join('')+p('M660 806L916 806L894 876L682 876Z',lin(['#7fe0c0','#2fa285']),s('#125c4a',7))+rr(650,796,276,24,10,lin(['#b5f5de','#4cc2a0']),s('#125c4a',6))+[720,788,856].map(x=>at(petal5(),x,848,.34)).join('')+[712,864].map(x=>c(x,888,32,'#fff3dc',s('#6b3d1c',9))+[0,45,90,135].map(a=>line('M-26 0L26 0','#6b3d1c',5,`transform="translate(${x} 888) rotate(${a})"`)).join('')+c(x,888,8,'#ffcf4a',s('#6b3d1c',4))).join('')},
};
// What stands behind the shop: calm and dark, nothing brighter than the shop itself. Fades out at the top and the bottom.
const STREET=[-256,226,1536,1024],N='#2c1850';
const tree=(x,y,k)=>rr(x-7*k,y-20*k,14*k,70*k,4,N)+[[-34,-40,34],[34,-40,34],[0,-76,42],[0,-34,40]].map(([dx,dy,r])=>c(x+dx*k,y+dy*k,r*k,N)).join('')+[[-34,-40,29],[34,-40,29],[0,-76,37],[0,-34,36]].map(([dx,dy,r])=>c(x+dx*k,y+dy*k,r*k,'#3d2a6c')).join('');
const pane=(x,y,lit)=>rr(x-19,y-24,38,48,6,lit?lin(['#e8a874','#b8688a']):'#33205c',s(N,5))+line(`M${x} ${y-22}L${x} ${y+22}M${x-17} ${y}L${x+17} ${y}`,N,4);
const home=(x,w,h,roof,panes,B=850)=>{const T=B-h,l=x-w/2,r=x+w/2;return rr(x+w*.2,T-roof-34,30,60,4,'#50307c',s(N,5))+rr(l,T-10,w,h+10,4,lin(['#5c3a86','#472a70']),s(N,6))+p(`M${l-18} ${T}L${l+w*.18} ${T-roof}L${r-w*.18} ${T-roof}L${r+18} ${T}Z`,lin(['#4a2c7c','#3a2166']),s(N,6))+panes.map(([dx,dy,lit])=>pane(x+dx,T+dy,lit)).join('');};
const street=()=>{
 const far=el(512,800,1000,330,rad([[0,'#e0709c',.42],[1,'#e0709c',0]],.5,.5,.5))
  +p('M-256 660Q-120 560 40 610T330 600T640 590T960 600T1280 620V900H-256Z','#643589','opacity=".75"')
  +p('M-256 730Q-90 650 90 700T470 690T860 690T1280 680V900H-256Z','#502b7a');
 const homes=home(-170,170,190,84,[[-38,60,1],[38,60,0],[-38,130,0]])+home(48,190,230,96,[[-48,62,0],[30,62,1],[30,146,0]])+home(976,180,215,92,[[48,60,1],[-26,60,0],[-26,140,0]])+home(1190,180,240,96,[[-40,64,0],[40,64,1],[40,146,1]])
  +tree(-62,820,1.1)+tree(1084,824,1.15)+tree(180,824,.8)+tree(868,826,.75);
 const fence=line('M-256 806H1280M-256 834H1280','#584090',7)+Array.from({length:48},(_,i)=>p(`M${-250+i*32} 856V798L${-242+i*32} 788L${-234+i*32} 798V856Z`,'#66499c',s('#33205c',3))).join('');
 const lawn=p('M-256 852Q512 828 1280 852V1010H-256Z',lin(['#37666c','#333f6e']))+Array.from({length:26},(_,i)=>{const R=rng(i+3),x=-240+i*60+R()*30,y=880+R()*100;return line(`M${x} ${y}l-5 -13M${x+4} ${y}l1 -17M${x+8} ${y}l6 -12`,'#5a8c8c',4,'opacity=".55"');}).join('')
  +p('M346 924H678L742 1006H282Z',lin(['#8a6d9a','#6d5490']),s('#3f2a68',5));
 const road=rr(-270,1000,1564,250,0,lin(['#4c3180','#3a2168']))+rr(-270,1000,1564,20,0,'#69509a')+line('M-256 1021H1280',N,5)
  +[0,1,2,3].map(r=>Array.from({length:14},(_,i)=>{const R=rng(r*50+i+9);return R()<.45?'':rr(-250+i*112+r%2*56+R()*14,1048+r*42,70+R()*20,20,10,'#5a3d90','opacity=".5"');}).join('')).join('');
 return `<mask id="fade" maskUnits="userSpaceOnUse" x="-256" y="226" width="1536" height="1024"><rect x="-256" y="226" width="1536" height="1024" fill="${lin([[0,'#fff'],[.79,'#fff'],[.99,'#000'],[1,'#000']])}"/></mask>`+g(far+homes+fence+lawn+road,'','mask="url(#fade)"');
};
const order=['base','roof','sign','door','window','lamps','awning','garden','cart'];
const pic=(draw,[x,y,w,h],scale)=>new Resvg(svg(draw,w,false,1024).replace(/height="\d+" viewBox="[^"]*"/,`height="${h}" viewBox="${x} ${y} ${w} ${h}"`),{fitTo:{mode:'zoom',value:scale}}).render();
const save=(name,draw,r)=>{
 const i=pic(draw,r,S),px=i.pixels,a=(x,y)=>px[(y*i.width+x)*4+3];
 for(let y=0;y<i.height;y++)for(let x=0;x<i.width;x+=y%(i.height-1)?i.width-1:1)if(a(x,y))throw Error(`${name} is cut off at ${x},${y}: give its rect more margin`);
 fs.writeFileSync(`out/shop/${name}.png`,i.asPng());
};
fs.mkdirSync('out/shop',{recursive:true});
const S=.75;
fs.writeFileSync('out/shop/rects.json',JSON.stringify(Object.fromEntries(order.map(k=>[k,parts[k].r]))));
for(const k of order){save(k,parts[k].n,parts[k].r);if(k!=='base')save(k+'_old',parts[k].o,parts[k].r);}
fs.writeFileSync('out/shop/street.png',pic(street,STREET,1).asPng());
// To look at: the shop before and after, on its street.
const half=(k,x)=>g(street()+parts.base.n()+order.map(o=>parts[o][k]()).join(''),`translate(${x} 0)`);
fs.writeFileSync('shop.png',pic(()=>rr(0,0,3072,1300,0,lin(['#6a3a9a','#3a1f66']))+half('o',256)+half('n',1792),[0,0,3072,1300],.6).asPng());
