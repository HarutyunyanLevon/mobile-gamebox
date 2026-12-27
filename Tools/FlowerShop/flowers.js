const { lin,rad,p,line,c,el,g,at,rng } = require('./lib');
const OUT='#1f6b38';
const leafG=()=>lin(['#8be36a','#2f9f4a'],0,0,1,1);
// A leaf from (0,0) up to (0,-l).
const leaf=(l,w,x,y,r)=>at(p(`M0 0C${-w} ${-l*.35} ${-w*.7} ${-l*.8} 0 ${-l}C${w*.7} ${-l*.8} ${w} ${-l*.35} 0 0Z`,leafG(),`stroke="${OUT}" stroke-width="4" stroke-linejoin="round"`)+line(`M0 -4L0 ${-l*.78}`,'#d6f7a8',3,'opacity=".7"'),x,y,1,r);
const stem=(d,w=9)=>line(d,OUT,w+6)+line(d,'#5cc654',w)+line(d,'#a5ec7e',w*.3,'opacity=".8" transform="translate(-1.5 0)"');
const soil=()=>p('M48 206C56 176 96 166 128 166S200 176 208 206C210 226 46 226 48 206Z',lin(['#a56a42','#5d3524']),'stroke="#43241a" stroke-width="5"')+el(104,184,9,5,'#c98f5f','opacity=".8"')+el(152,192,7,4,'#c98f5f','opacity=".7"')+el(128,204,6,4,'#3f2218','opacity=".6"')+el(80,201,6,4,'#c98f5f','opacity=".5"');
const petals=(n,l,w,cols,edge,off=0)=>Array.from({length:n},(_,i)=>at(p(`M0 4C${-w} ${-l*.3} ${-w*.95} ${-l} 0 ${-l}C${w*.95} ${-l} ${w} ${-l*.3} 0 4Z`,lin(cols),`stroke="${edge}" stroke-width="3.5"`)+line(`M0 ${-l*.35}L0 ${-l*.75}`,'#fff',3,'opacity=".35"'),0,0,1,off+i*360/n)).join('');
const daisy=(cols=['#ffffff','#e9defc'],edge='#a893d6')=>petals(11,58,15,cols,edge,16)+petals(11,52,13,cols,edge)+c(0,0,20,rad(['#fff2a0','#ffc52e','#e0851a']),'stroke="#b96a12" stroke-width="3"')+[[-6,-6],[5,-8],[8,3],[-3,7],[-10,3],[1,-1]].map(([x,y])=>c(x,y,1.9,'#c97413')).join('');
const tulip=(a='#ff8fb8',b='#e3286f',e='#94164a')=>{const s=`stroke="${e}" stroke-width="4" stroke-linejoin="round"`;
 return p('M0 48C-58 44 -52 -22 -40 -52C-24 -38 -14 -34 0 -60C14 -34 24 -38 40 -52C52 -22 58 44 0 48Z',lin([b,e]),s)+p('M0 48C-56 46 -54 -14 -42 -50C-20 -34 -4 0 0 48Z',lin([a,b]),s)+p('M0 48C56 46 54 -14 42 -50C20 -34 4 0 0 48Z',lin([a,b]),s)+p('M0 48C-34 34 -26 -22 0 -44C26 -22 34 34 0 48Z',lin(['#ffb9d2',b]),s)+line('M-33 -26C-40 0 -36 18 -28 28','#fff',5,'opacity=".5"');};
const rose=(a='#ff7a86',b='#d81f3f',e='#7e0e28')=>{const s=`stroke="${e}" stroke-width="4" stroke-linejoin="round"`;
 const o=Array.from({length:5},(_,i)=>at(p('M0 0C-42 -14 -40 -62 0 -62C40 -62 42 -14 0 0Z',lin([a,b]),s)+line('M-20 -47C-10 -55 10 -55 20 -47','#fff',4,'opacity=".35"'),0,0,1,i*72)).join('');
 const m=Array.from({length:5},(_,i)=>at(p('M0 0C-30 -8 -30 -42 0 -42C30 -42 30 -8 0 0Z',lin([a,b]),s),0,0,1,36+i*72)).join('');
 return o+m+c(0,0,24,rad([a,b]),s)+line('M-12 5C-14 -12 10 -16 13 -2C14 9 -2 12 -4 3C-4 -3 4 -4 5 1',e,4);};
const small=(a,b,e,k)=>k==='d'?daisy():k==='t'?tulip(a,b,e):rose(a,b,e);
const wrap=(a,b,e)=>p('M62 128L98 232C100 240 156 240 158 232L194 128C170 146 86 146 62 128Z',lin([a,b],0,0,1,1),`stroke="${e}" stroke-width="5" stroke-linejoin="round"`)+p('M128 146L156 236C160 238 158 234 158 232L194 128C176 140 150 146 128 146Z',b,'opacity=".55"')+line('M80 146L108 226','#fff',4,'opacity=".45"');
const bow=(a,b,e,y=190)=>at(p('M0 0C-20 -26 -48 -22 -46 0C-48 20 -20 22 0 0Z',lin([a,b]),`stroke="${e}" stroke-width="4"`)+p('M0 0C20 -26 48 -22 46 0C48 20 20 22 0 0Z',lin([a,b]),`stroke="${e}" stroke-width="4"`)+p('M-4 4L-22 38L-8 34L2 8ZM4 4L22 38L8 34L-2 8Z',b,`stroke="${e}" stroke-width="3.5" stroke-linejoin="round"`)+c(0,1,10,rad([a,b]),`stroke="${e}" stroke-width="4"`),128,y);
const all={
 flower_1:()=>[[92,150,-24,1],[150,166,20,1],[126,98,4,1.05]].map(([x,y,r,s])=>at(p('M0 -46C26 -20 34 6 26 24C16 44 -16 44 -26 24C-34 6 -26 -20 0 -46Z',rad(['#ffe2a8','#d99143','#8f4f1f']),'stroke="#5f3213" stroke-width="4.5"')+line('M-2 -28C-12 -6 -14 8 -10 22','#fff3cf',5,'opacity=".7"')+line('M10 -10C14 4 13 14 9 24','#7a4219',3,'opacity=".6"'),x,y,s,r)).join(''),
 flower_2:()=>stem('M128 180C128 150 126 138 128 112',10)+leaf(70,34,126,126,-58)+leaf(70,34,130,126,58)+soil(),
 flower_3:()=>stem('M128 184C130 140 122 110 128 78',10)+leaf(62,30,126,150,-68)+leaf(62,30,130,140,66)+at(p('M0 34C-36 28 -34 -18 0 -50C34 -18 36 28 0 34Z',lin(['#ff9cc2','#e23a7c']),'stroke="#94164a" stroke-width="4"')+p('M0 38C-42 34 -36 2 -27 -12C-20 0 -10 4 0 -14C10 4 20 0 27 -12C36 2 42 34 0 38Z',leafG(),`stroke="${OUT}" stroke-width="4" stroke-linejoin="round"`)+line('M-10 -26C-14 -20 -16 -16 -17 -10','#fff',4,'opacity=".6"'),128,72,1.05)+soil(),
 flower_4:()=>stem('M128 236C132 200 122 180 128 120',9)+leaf(62,28,128,216,-56)+leaf(62,28,130,204,58)+at(daisy(),128,96,1.18),
 flower_5:()=>stem('M128 238C130 200 124 180 128 130',10)+leaf(120,30,124,236,-28)+leaf(108,28,132,236,30)+at(tulip(),128,88,1.22),
 flower_6:()=>stem('M128 240C132 204 122 180 128 130',10)+leaf(64,30,127,212,-60)+leaf(64,30,130,198,60)+at(rose(),128,92,1.18),
 flower_7:()=>leaf(74,30,92,124,-42)+leaf(74,30,164,124,42)+leaf(70,28,128,84,0)+at(tulip(),92,88,.74,-18)+at(tulip('#ffd27a','#f59322','#9a4d0c'),164,88,.74,18)+at(daisy(),128,98,.76)+wrap('#bfe4ff','#5b9fe8','#254f94')+bow('#ff9cc2','#e3286f','#94164a'),
 flower_8:()=>leaf(84,32,70,116,-52)+leaf(84,32,186,116,52)+leaf(80,30,104,70,-16)+leaf(80,30,152,70,16)+at(tulip('#d8a8ff','#8a45e0','#4a1c8c'),66,92,.68,-28)+at(tulip('#d8a8ff','#8a45e0','#4a1c8c'),190,92,.68,28)+at(daisy(),98,56,.66)+at(daisy(),158,56,.66)+at(rose(),92,112,.68)+at(rose('#ffd58a','#f59a22','#95500c'),164,112,.68)+at(rose('#ff9fd0','#e8429a','#8c1757'),128,96,.8)+wrap('#ffe9b0','#f0b13c','#94600f')+bow('#ff8f98','#d81f3f','#7e0e28')+[[44,40,9],[212,48,7],[206,170,8],[128,18,7]].map(([x,y,s])=>p(`M${x} ${y-s*1.6}Q${x} ${y} ${x+s*1.6} ${y}Q${x} ${y} ${x} ${y+s*1.6}Q${x} ${y} ${x-s*1.6} ${y}Q${x} ${y} ${x} ${y-s*1.6}Z`,'#fff6c9')).join(''),
};
module.exports={all,leaf,stem,soil,daisy,tulip,rose,bow,wrap,leafG,petals,OUT};
// Every picture fills its cell about equally.
const fit=(k,s,dx=0,dy=0)=>{const d=all[k];all[k]=()=>g(d(),`translate(${128+dx} ${128+dy}) scale(${s}) translate(-128 -128)`);};
fit('flower_1',1.2,0,-2);fit('flower_2',1.2,0,-22);fit('flower_3',1.08,0,-4);fit('flower_8',.88,0,8);fit('flower_7',1.02,0,-6);
