// node preview.js   the scene on a 1080x2400 phone behind a mock HUD: out/preview.png. Run after scene.js office.js
const fs=require('fs');const {Resvg}=require('@resvg/resvg-js');const {svg,lin,rad,rr,c,p,line,el}=require('./lib');
const FONT='../../Assets/UI/Fonts/Poppins-Bold.ttf',LOOK=262; // LOOK = how far the player has panned to the right
const pic=f=>'data:image/png;base64,'+fs.readFileSync(f).toString('base64');
const S=JSON.parse(fs.readFileSync('out/office/scene.json')),of=n=>S.layers.find(l=>l.name===n),goal=['camera','pocket_watch','violin','mitten','feather'],total=S.layers.filter(l=>l.find).length;
const tx=(s,x,y,z,o='')=>`<text x="${x}" y="${y}" font-family="Poppins" font-weight="700" font-size="${z}" text-anchor="middle" fill="#fff" ${o}>${s}</text>`;
const st=(a,w)=>`stroke="${a}" stroke-width="${w}"`;
const draw=()=>{const k=1,TY=2076;let q=rr(0,0,1080,110,0,"#3a1a26")+`<image x="${-LOOK}" y="100" width="${S.size[0]*k}" height="${S.size[1]*k}" href="${pic('out/office.png')}"/>`;
 q+=rr(0,0,1080,190,0,lin([[0,'#1c0838',.92],[.55,'#1c0838',.6],[1,'#1c0838',0]]));
 q+=rr(34,62,104,104,30,lin(['#8d56c9','#5a2f94']),st('#c9a2f2',4))+line('M100 90L72 114L100 138','#fff',13);
 q+=rr(400,66,280,96,48,lin(['#3b1d66','#2a1250']),st('#a677dd',4))+c(452,114,22,'none',st('#ffd873',9))+line('M468 130L486 148','#ffd873',11)+tx(`6/${total}`,578,133,50);
 q+=rr(942,62,104,104,30,lin(['#8d56c9','#5a2f94']),st('#c9a2f2',4))+[90,114,138].map(y=>line(`M970 ${y}H1018`,'#fff',10)).join('');
 q+=rr(0,TY-26,1080,30,0,lin([[0,'#1c0838',0],[1,'#1c0838',.6]]))+rr(-20,TY,1120,400,54,lin(['#6a3aa6','#3a1c6e']),st('#b98cf0',6));
 goal.forEach((n,i)=>{const l=of(n),x=26+i*168,B=156,s=Math.min(122/l.w,122/l.h),w=l.w*s,h=l.h*s;q+=rr(x,TY+46,B,190,30,lin(['#fff4dc','#f3d6a8']),st('#2c1254',5))+`<image x="${x+B/2-w/2}" y="${TY+124-h/2}" width="${w}" height="${h}" href="${pic(`out/office/${n}.png`)}"/>`+`<text x="${x+B/2}" y="${TY+222}" font-family="Poppins" font-weight="700" font-size="21" text-anchor="middle" fill="#4a2274">${n==='pocket_watch'?'Watch':n[0].toUpperCase()+n.slice(1)}</text>`;});
 const X=966,Y=TY+140;q+=c(X,Y+7,84,'#7a3c06')+c(X,Y,84,lin(['#ffd968','#f08f1e']),st('#fff0bd',6))+c(X,Y-14,33,'#fffbe6',st('#9a5208',6))+rr(X-15,Y+20,30,24,7,'#9a5208')+line(`M${X-10} ${Y-10}L${X} ${Y}L${X+10} ${Y-10}M${X} ${Y}V${Y+16}`,'#e08a1a',5)+c(X+62,Y-64,28,lin(['#ff6f9f','#d92f69']),st('#fff',5))+tx('3',X+62,Y-52,34);
 return q+rr(390,2370,300,9,5,'#fff','opacity=".5"');};
fs.writeFileSync('out/preview.png',new Resvg(svg(draw,[1080,2400],false,[1080,2400]),{font:{fontFiles:[FONT],loadSystemFonts:false,defaultFontFamily:'Poppins'}}).render().asPng());
