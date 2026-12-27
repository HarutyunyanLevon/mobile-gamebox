// The bonuses. 204 units = 204 pixels, middle at 102, bodies about 150 across, light from the upper left.
const {lin,rad,p,line,c,el,rr,g,rng}=require('./lib');
const INK='#3b1463', M=102;
// Outline and golden halo, which only bonuses have: made from the silhouette, so they always fit.
const special=(q,halo='#ffdc8c')=>`<filter id="halo" x="0" y="0" width="204" height="204" filterUnits="userSpaceOnUse" color-interpolation-filters="sRGB">
<feMorphology in="SourceAlpha" operator="dilate" radius="2.6" result="F"/><feGaussianBlur in="F" stdDeviation=".7" result="S"/><feComponentTransfer in="S" result="O"><feFuncA type="linear" slope="2.2" intercept="-.6"/></feComponentTransfer><feFlood flood-color="${INK}"/><feComposite in2="O" operator="in" result="ink"/>
<feMorphology in="SourceAlpha" operator="dilate" radius="6" result="W"/><feGaussianBlur in="W" stdDeviation="4.5" result="H"/><feFlood flood-color="${halo}" flood-opacity=".9"/><feComposite in2="H" operator="in" result="glow"/>
<feMerge><feMergeNode in="glow"/><feMergeNode in="ink"/><feMergeNode in="SourceGraphic"/></feMerge></filter><g filter="url(#halo)">${q}</g>`;
// What only glows: the parts with a soft bloom around them.
const glow=q=>`<filter id="gl" x="0" y="0" width="204" height="204" filterUnits="userSpaceOnUse" color-interpolation-filters="sRGB"><feGaussianBlur stdDeviation="3.5" result="B"/><feMerge><feMergeNode in="B"/><feMergeNode in="SourceGraphic"/></feMerge></filter><g filter="url(#gl)">${q}</g>`;
const clip=(d,q,i)=>`<clipPath id="${i}"><path d="${d}"/></clipPath><g clip-path="url(#${i})">${q}</g>`;
const mirror=q=>q+g(q,`translate(${2*M} 0) scale(-1 1)`);
// The sugar of the gems.
const sugar=(x,y,w,h,n,seed)=>{const r=rng(seed);let s='';for(let i=0;i<n;i++)s+=c((x+r()*w).toFixed(1),(y+r()*h).toFixed(1),(.6+r()*.7).toFixed(1),'#fff',`opacity="${(.35+r()*.5).toFixed(2)}"`);return s;};
const star=(x,y,R,r,fill)=>{let d='';for(let i=0;i<8;i++){const a=i*Math.PI/4,q=i%2?r:R;d+=(i?'L':'M')+(x+q*Math.sin(a)).toFixed(2)+' '+(y-q*Math.cos(a)).toFixed(2);}return p(d+'Z',fill,`stroke="${fill}" stroke-width="2" stroke-linejoin="round"`);};

// Rocket: one half points right with its tail at x=0 and its axis at y=0.
const NOSE='M46 -29C58 -27 70 -14 80 0C70 14 58 27 46 29Z', BODY='M10 -29H47V29H10Z', FIN='M40 -28L13 -50Q8 -52 8 -46V-26Z', CHEVRON='M17 -29L30 0L17 29H30L43 0L30 -29Z';
const half=()=>{
 const fin=lin(['#5ff5e2','#0fb5b0'],0,0,0,1), fin2=lin(['#12a9a8','#067a86'],0,0,0,1);
 return p(FIN,fin)+g(p(FIN,fin2),'scale(1 -1)')
 +p(BODY,lin(['#ffffff',[.45,'#fff4e6'],[1,'#d9b3c9']]))
 +p(CHEVRON,lin(['#ff6cc0',[.5,'#f22f9a'],[1,'#b5127a']]))
 +p(NOSE,lin(['#7dfff0',[.4,'#22d6cc'],[1,'#07848f']]))+clip(NOSE,sugar(46,-29,34,58,40,5),'nose')
 +rr(7,-32,10,64,4,lin(['#fff0a6',[.35,'#ffc93c'],[1,'#c9780f']]))
 +line('M22 -19H46Q57 -17 65 -8','#fff',5,'opacity=".75"');};
const pair=q=>g(q,'translate(102 102)')+g(q,'translate(102 102) scale(-1 1)');
const rocket=()=>pair(half())+star(M,M,30,7,'#ffb51f')+star(M,M,23,4.5,'#fffbe0');
const rocketLight=()=>glow(pair(p(CHEVRON,'#ff9ad6')+line('M50 -20C58 -17 66 -8 72 0C66 8 58 17 50 20','#8ffff2',4))+star(M,M,30,7,'#fff3b0'));
const upright=q=>g(q,'rotate(-90 102 102)'); // the light stays on the left

// Bomb: a peppermint ball with a cap, a fuse and a spark.
const BX=94,BY=113,BR=58;
const wedges=(fill,n=6)=>{let s='';for(let i=0;i<n;i++)s+=g(p(`M0 0C14 -10 20 -34 8 -62L45 -45C40 -18 22 -4 0 0Z`,fill),`translate(${BX} ${BY}) rotate(${i*360/n})`);return s;};
const ball=`M${BX-BR} ${BY}a${BR} ${BR} 0 1 0 ${2*BR} 0a${BR} ${BR} 0 1 0 ${-2*BR} 0Z`;
const FUSE='M134 66C140 50 150 46 158 48';
const bomb=()=>line(FUSE,'#a8623a',8)+line(FUSE,'#ffd9a0',3,'stroke-dasharray="4 6"')
 +g(rr(-17,-12,34,22,6,lin(['#fff0a6',[.4,'#ffc93c'],[1,'#c9780f']],0,0,1,0)),'translate(130 72) rotate(40)')
 +p(ball,'#fff7ee')+clip(ball,wedges('#f5309c')+sugar(BX-BR,BY-BR,2*BR,2*BR,130,9),'ball')
 +p(ball,rad([[0,'#ffffff',.25],[.55,'#ffffff',0],[.8,'#8a1070',.22],[1,'#5a0a5e',.62]],.4,.34,.7))
 +el(72,84,17,9,'#fff','opacity=".85" transform="rotate(-38 72 84)"')
 +star(160,44,26,9,'#ff9a1f')+star(160,44,18,7,'#fffbe0');
const bombLight=()=>glow(clip(ball,wedges(rad([[0,'#ffe0f2'],[1,'#ff4db0',.35]],.5,.5,.6)),'ball')+c(BX,BY,13,'#fff')+star(160,44,27,9,'#fff3b0'));

// Butterfly: all the detail is large and mirrored, so it holds when squeezed sideways.
const UP='M106 98C106 66 134 32 163 37C187 43 183 84 164 101C148 114 118 114 106 104Z', LOW='M106 106C126 108 153 112 155 134C156 156 130 170 117 153C109 142 106 126 106 114Z';
const inner=(d,x,y,s,fill)=>g(p(d,fill),`translate(${x} ${y}) scale(${s}) translate(${-x} ${-y})`);
const wing=()=>p(LOW,'#fff7ee')+inner(LOW,128,134,.78,lin(['#ffb14a','#ff4f9e']))+p(UP,'#fff7ee')+inner(UP,144,76,.8,lin(['#3fe6e0',[.45,'#8f8bff'],[1,'#ff5cb8']],.8,0,.2,1))
 +clip(UP,sugar(106,34,80,78,60,3),'up')+c(152,70,12,'#fff7ee')+c(152,70,5.5,'#ffc93c')+c(131,136,7.5,'#fff7ee');
const butterfly=()=>mirror(wing()+line('M103 66C104 50 110 40 119 36','#4a1d75',4.5)+c(120,35,5,'#ffc93c'))
 +rr(92,62,20,94,10,lin(['#fff0a6',[.4,'#ffc93c'],[1,'#d07a12']],0,0,1,0))+[88,106,124].map(y=>rr(92,y,20,8,3,'#6b2a8f')).join('')
 +c(M,65,14,lin(['#ffe98a','#f2a11f']))+mirror(c(107.5,64,3,INK))+line('M98 71Q102 75 106 71',INK,2);
const butterflyLight=()=>glow(mirror(line(UP,'#c9fffb',4)+line(LOW,'#ffd3ea',4)+c(152,70,12,'#fff')+c(131,136,7.5,'#fff')));

// Colour ball: the five candy colours on a dark ball, large enough to count at a glance.
const GEMS=['#ff5a64','#ffc447','#56cd78','#53a3ff','#c078ff'];
// Lengths and places are shortened towards the rim, as on a real ball.
const drops=()=>{const r=rng(4);let s='';
 for(const [n,t,a0] of [[4,.42,40],[8,.83,12],[11,1.32,0]])for(let i=0;i<n;i++){const a=a0+i*360/n+(r()-.5)*10,turn=(i%2?65:10)+r()*20,near=Math.cos(t);
  s+=`<g transform="translate(102 102) rotate(${a.toFixed(1)}) translate(${(66*Math.sin(t)).toFixed(1)} 0) scale(${near.toFixed(2)} 1) rotate(${turn.toFixed(1)})">${rr(-14.5,-7,29,14,7,GEMS[(i*2+n)%5])}</g>`;}
 return s;};
const ballD='M36 102a66 66 0 1 0 132 0a66 66 0 1 0 -132 0Z';
const colorBall=()=>p(ballD,rad(['#7d62d8','#3a2380','#1c0d47']))+clip(ballD,drops(),'cb')+p(ballD,rad([[0,'#ffffff',.2],[.5,'#ffffff',0],[.8,'#12062e',.15],[1,'#12062e',.65]],.4,.34,.7))+el(76,66,18,9,'#fff','opacity=".85" transform="rotate(-38 76 66)"');
const colorBallLight=()=>glow(clip(ballD,drops(),'cb'));

const HALF_X=60; // the half's middle: in a whole rocket it sits 42 from the middle of the cell
const flying=()=>p('M4 -17C-14 -20 -26 -9 -44 0C-26 9 -14 20 4 17Z','#ff9a1f')+p('M4 -10C-8 -12 -16 -5 -27 0C-16 5 -8 12 4 10Z','#fffbe0')+half();
exports.all={
 line_h:()=>special(rocket()), line_v:()=>special(upright(rocket())), rocket_half:()=>special(g(flying(),`translate(${HALF_X} 102)`)),
 line_h_light:rocketLight, line_v_light:()=>upright(rocketLight()),
 bomb:()=>special(bomb()), bomb_light:bombLight, butterfly:()=>special(butterfly()), butterfly_light:butterflyLight,
 color_ball:()=>special(colorBall(),'#fff'), color_ball_light:colorBallLight };
