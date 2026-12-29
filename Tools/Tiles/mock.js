// node mock.js [out]   screens made of the pictures in Assets, to judge them on: the level on three screens, the route, the album; and each at phone size (_360).
const fs=require('fs'),path=require('path'),{Resvg}=require('@resvg/resvg-js');const {lin,p,line,c,rr,at,rng,svg}=require('./lib'),T=require('./tiles'),{text,SLOT}=require('./pieces'),W=require('./town');const {st,many}=T;
const OUT=process.argv[2]||'out',ROOT=path.join(__dirname,'../../Assets/');fs.mkdirSync(OUT,{recursive:true});
const seen={},load=f=>seen[f]??=(()=>{const b=fs.readFileSync(ROOT+f+'.png'),m=fs.readFileSync(ROOT+f+'.png.meta','utf8'),v=/spritePivot: \{x: ([\d.]+), y: ([\d.]+)/.exec(m);return {w:b.readUInt32BE(16),h:b.readUInt32BE(20),x:+v[1],y:1-v[2],href:'data:image/png;base64,'+b.toString('base64')};})();
// A sprite with its pivot at x, y, as Unity places it.
const sprite=(f,x,y,k=1,e='')=>{const i=load(f);return `<image x="${(x-i.x*i.w*k).toFixed(1)}" y="${(y-i.y*i.h*k).toFixed(1)}" width="${i.w*k}" height="${i.h*k}" href="${i.href}" ${e}/>`;};
const art=(f,...a)=>sprite('Games/Tiles/Art/'+f,...a),icon=(f,x,y,s)=>sprite('UI/Icons/'+f,x,y,s/256);
const tint=(id,k)=>`<filter id="${id}" x="0" y="0" width="1" height="1" color-interpolation-filters="sRGB"><feColorMatrix values="${k[0]} 0 0 0 0 0 ${k[1]} 0 0 0 0 0 ${k[2]} 0 0 0 0 0 1 0"/></filter>`;
const TINTS=T.DEPTH.map((d,i)=>tint('depth'+(i+1),d)).join('')+tint('later',[.50,.46,.66])+tint('unlit',[.46,.41,.49]);
const button=(x,y,s)=>rr(x-s/2,y-s/2+8,s,s,36,'#1c0818','opacity=".5"')+rr(x-s/2,y-s/2,s,s,36,lin(['#7d52a8','#4a2670']),st('#b98be0',4));
const bar=(y,t)=>button(-440,y,118)+icon('home',-440,y-2,84)+rr(-150,y-52,300,104,52,lin(['#5a2f86','#34184f']),st('#b98be0',4))+text(t,0,y+17,48)+rr(272,y-44,228,88,30,'#23103a',st('#b98be0',4))+icon('coin',284,y,104)+text('200',414,y+17,46);
const badge=(x,y,n)=>c(x,y,28,lin(['#ff7aa8','#e0286e']),st('#fff',5))+text(n,x,y+12,32,'#fff','#8c1244');

// ---------- a level, 7 stamps wide: the pile "Main post office" without its top layer, the layers as in the design
const MASK='...X.../..XXX../XXXXXXX/XXXXXXX/XXXXXXX/XXX.XXX/XXX.XXX'.split('/'),SHIFT=[[0,0],[1,1],[0,1],[1,0]],USE=[()=>1,()=>1,c=>c%2,(c,r)=>r%2];
const at2=(x,y)=>MASK[y]?.[x]=='X',spots=[],over=(a,b)=>Math.abs(a.x-b.x)<2&&Math.abs(a.y-b.y)<2;
USE.forEach((use,z)=>{const [dx,dy]=SHIFT[z],now=[];for(let r=0;r<7;r++)for(let q=0;q<7;q++){const s={x:2*q+dx,y:2*r+dy,z};if(!use(q,r))continue;let ok=true;for(let X=s.x>>1;X<=(s.x+1)>>1;X++)for(let Y=s.y>>1;Y<=(s.y+1)>>1;Y++)ok&&=at2(X,Y);if(ok&&(!z||spots.some(b=>b.z==z-1&&over(b,s))))now.push(s);}spots.push(...now);});
const above=s=>spots.filter(b=>b.z>s.z&&over(b,s)),depth=s=>s.d??=above(s).reduce((m,b)=>Math.max(m,1+depth(b)),0);spots.forEach(depth);
const r=rng(8),KINDS=['horn','postbox','key','candy','bee','tulip','boat','hat','pretzel','butterfly','acorn','cherries','rocket','stamp'];spots.forEach(s=>s.kind=KINDS[r()*KINDS.length|0]);
const free=spots.filter(s=>!s.d),beside=(a,b)=>{const x=Math.abs(a.x-b.x),y=Math.abs(a.y-b.y);return x==2&&y<2||y==2&&x<2;};
const sideways=spots.flatMap(a=>spots.filter(b=>b.z==a.z&&a.d==0&&b.d==0&&b.y==a.y&&b.x==a.x+2).map(b=>[a,b]))[0],upright=spots.flatMap(a=>spots.filter(b=>b.z==a.z&&a.d<=1&&b.d<=1&&b.x==a.x&&b.y==a.y+2).map(b=>[a,b])).find(q=>!sideways?.some(s=>q.includes(s)));
const plain=()=>free.filter(s=>!s.b);const mark=(s,b)=>{if(s)s.b=b;};
sideways?.forEach(s=>mark(s,'string'));upright?.forEach(s=>mark(s,'string'));
{const q=plain();mark(q[2],'seal');mark(q[5],'ink_wet');mark(q[7],'ink_dry');q[4].kind='gold';}
spots.filter(s=>s.d==1&&!s.b).filter((_,i)=>i%5==2).forEach(s=>mark(s,'envelope'));
const sealed=spots.find(s=>s.b=='seal');spots.forEach(s=>s.drop=beside(s,sealed)&&!s.b);
const U=127,PITCH=145;
const level=(H,tablet)=>()=>{const T0=-H/2,tall=H>2150,k=PITCH/T.STEP,pos=s=>[(s.x+1-7)*PITCH/2,-1.2*U+(s.y+1-7)*PITCH/2];
 let q=TINTS+art('Big/room',0,-1200+840)+art('Big/counter',0,384+430);
 if(tall)q+=art('Big/sign',0,T0+318,.86);
 q+=art('Big/plate',0,tall?T0+430:T0+215)+[-210,-145,-80].map((x,i)=>art(i<2?'Town/star':'Town/star_empty',x,(tall?T0+430:T0+215)+30,.52)).join('')+text('1300',60,(tall?T0+430:T0+215)+46,44,'#ffeec2','#4a0c22')+text('x3',215,(tall?T0+430:T0+215)+46,50,'#ffd23a','#4a0c22')+bar(T0+(tall?150:84),'Level 25');
 for(const s of spots){const [x,y]=pos(s),f=s.d?`filter="url(#depth${Math.min(3,s.d)})"`:'';q+=art('Stamps/'+s.kind,x,y,k,f);
  if(s.b&&s.b!='string')q+=art('Blockers/'+s.b,x,y,k,f);if(s.drop)q+=art('Blockers/wax_drop',x-76*k,y+44*k,k,f);if(s.kind=='gold')q+=art('Light/gold_light',x,y,k,'style="mix-blend-mode:screen"');
  for(const [pair,n] of [[sideways,'string_h'],[upright,'string_v']])if(pair&&s==pair[1]){const a=pos(pair[0]);q+=art('Blockers/'+n,(x+a[0])/2,(y+a[1])/2,k,f);}}
 q+=art('Big/mat',0,3.7*U)+[-1,0,1].map((i,j)=>art('Stamps/'+['robin','watch','cat'][j],i*138,3.7*U-4,.5)).join('');
 q+=art('Big/shelf',0,5.2*U)+[-3,-2,-1,0,1].map((i,j)=>art('Stamps/'+['train','train','mitten','moon','pear'][j],i*SLOT,5.2*U-2,.53)).join('')+[2,3].map(i=>art('Light/slot_light',i*SLOT,5.2*U-2,1,'style="mix-blend-mode:screen"')).join('');
 const low=tall?H/2-190:H/2-102,B=tall?164:150;q+=art('Mail/bag_open',0,H/2-(tall?70:6),tall?1:.52);
 return `<g transform="translate(540 ${H/2})">`+q+[[-434,'Icons/undo',3],[-258,'Icons/takeout',2],[258,'Icons/magnet',1],[434,'',3]].map(([x,f,n])=>button(x,low,B)+(f?art(f,x,low,.52):icon('shuffle',x,low,122))+(n==1?art('Icons/lock',x+58,low+56,.62):badge(x+58,low+60,n))).join('')+'</g>';};

// ---------- the route: streets 1, 2 mirrored, 3, 1 mirrored, 2, 3 mirrored
const PLAN=[[1,2,3,4,'big'],[5,1,4,2,'flower_shop'],[3,5,2,1,'station'],[4,3,1,5,'big'],[2,4,5,3,'big'],[1,5,3,4,'post_office']];
const route=(H,from,now)=>()=>{let q='',top='';const base=i=>H-from-i*W.SH;
 for(let s=5;s>=-1;s--){const Y=base(s+1);if(Y>H||Y+W.SH<0)continue;const flip=s&1;
  q+=`<g transform="translate(${flip?1260:-180} ${Y}) scale(${flip?-1:1} 1)">${art('Big/street_'+((s+3)%3+1),W.SW/2,W.SH/2)}</g>`;
  if(s>=0)for(let i=4;i>=0;i--){const n=s*5+i+1,m=v=>flip?W.SW-v-180:v-180,[hx,hy]=W.HOUSES[i],[x,y]=W.STOPS[i],h=PLAN[s][i],last=h=='post_office',dim=n>now?'filter="url(#later)"':'';
   top=art('Town/'+(typeof h=='number'?'house_'+h:h=='big'?'house_big':h),m(hx),Y+hy,last?.8:typeof h=='number'?.94:.9,dim)+top;
   top+=art(i==4?'Town/stop_hard':'Town/stop',m(x),Y+y,1,dim)+text(n,m(x),Y+y+11,34,'#fff6e0','#3a1c2a')+(n<now?[0,1,2].map(j=>art(j<(n*7%3)+1?'Town/star':'Town/star_empty',m(x)-38+j*38,Y+y+52,.36)).join(''):n==now?art('Town/postman_1',m(x)+4,Y+y+4,1):'');}}
 if(base(6)>0)q+=art('Big/town_end',540,base(6)-W.EH/2);
 return TINTS+q+top+`<g transform="translate(540 0)">`+bar(110,'Route')+'</g>'+rr(30,H-190,320,150,40,lin(['#7d52a8','#4a2670']),st('#b98be0',5))+text('Album',215,H-98,42)+art('Stamps/tulip',88,H-112,.36)+rr(370,H-190,420,150,40,lin(['#ff7aa8','#d8286e']),st('#ffd0e0',5))+text('Level '+now,580,H-98,56)+rr(810,H-190,240,150,40,lin(['#7d52a8','#4a2670']),st('#b98be0',5))+art('Town/letter',930,H-115,.8);};

// ---------- an album page: what is not full shows its colour from below
const album=(name,title,gold,H=1920)=>()=>{const X=540,Y=960;let q=TINTS+rr(0,0,1080,H,0,lin(['#5a2f6e','#2c1240']))+art('Big/page',X,Y+40)+art('Album/header_'+name,X,Y+40-700+212)+text(title,490,Y+40-700+230,46,'#fff','#4a1c3a');
 T.pages[name].forEach((k,i)=>{const x=X+(i%2*2-1)*210,y=Y+40-700+488+(i/2|0)*326,have=[8,8,3,5,0,8][i];const full=gold||have==8;q+=art(full?'Album/place_full':'Album/place',x,y);
  const s=.92,y0=y-26;if(full)q+=art('Stamps/'+k,x,y0,s);else q+=art('Stamps/'+k,x,y0,s,'filter="url(#unlit)"')+`<clipPath id="f${i}"><rect x="${x-150}" y="${y0+103*s-194*s*have/8}" width="300" height="400"/></clipPath><g clip-path="url(#f${i})">${art('Stamps/'+k,x,y0,s)}</g>`;q+=text(full?'8 / 8':have+' / 8',x,y+116,30,'#fff','#4a1c3a');});
 return q+(gold?art('Big/gold_frame',X,Y+40):'')+`<g transform="translate(540 0)">`+bar(100,'Album')+'</g>';};

const shot=(f,[w,h],view,draw)=>{draw();const s=svg(draw,[w,h],false,view);for(const [n,W] of [[f,w],[f+'_360',360]])fs.writeFileSync(path.join(OUT,n+'.png'),new Resvg(s,{fitTo:{mode:'width',value:W},font:{fontFiles:[ROOT+'UI/Fonts/Poppins-Bold.ttf'],loadSystemFonts:false}}).render().asPng());};
shot('level_1920',[1080,1920],[1080,1920],level(1920));shot('level_2400',[1080,2400],[1080,2400],level(2400));
{const d=level(1920),s=svg(d,[1536,2048],false,[1440,1920]).replace('viewBox="0 0','viewBox="-180 0');fs.writeFileSync(path.join(OUT,'level_tablet.png'),new Resvg(s,{fitTo:{mode:'width',value:1080},font:{fontFiles:[ROOT+'UI/Fonts/Poppins-Bold.ttf'],loadSystemFonts:false}}).render().asPng());}
shot('route_start',[1080,2340],[1080,2340],route(2340,260,7));shot('route_end',[1080,2340],[1080,2340],route(2340,-5190,29));
for(const [n,t] of [['shop','Flower shop'],['town','Our town']])shot('album_'+n,[1080,1920],[1080,1920],album(n,t,n=='town'));
console.log(spots.length,'stamps,',free.length,'uncovered, strings',!!sideways,!!upright);
