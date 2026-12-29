// node draw.js [out]   the 12 tiles as 256 px pictures, and sheet.png to judge them: 90 px, on the phone, dimmed, in grey, each quarter covered
const fs=require('fs'),path=require('path'),{Resvg}=require('@resvg/resvg-js');const {svg,save}=require('./lib'),T=require('./tiles');
const OUT=process.argv[2]||'out',kinds=Object.keys(T.all);fs.mkdirSync(path.join(OUT,'tiles'),{recursive:true});
for(const k of kinds){save(path.join(OUT,'tiles',k+'.png'),T.tile(k),256,false);
 const px=new Resvg(svg(T.tile(k),256,false)).render().pixels;
 for(let i=0;i<65536;i++){const x=i%256,y=i>>8;if((!x||!y||x==255||y==255)&&px[i*4+3]>2)throw Error(`${k} is cut at its border`);}}
// Drawn at the size it is shown at, so that nothing is scaled twice.
const cache={},img=(k,s,covered)=>cache[k+s+covered]??='data:image/png;base64,'+new Resvg(svg(T.tile(k,covered),s,false)).render().asPng().toString('base64');
const pic=(k,x,y,s,covered,e='')=>`<image x="${x}" y="${y}" width="${s}" height="${s}" href="${img(k,s,covered)}" ${e}/>`;
const S=90,P=100,X=150,font=path.join(__dirname,'../../Assets/UI/Fonts/Poppins-Bold.ttf');let y=16,q='';
const row=(name,f,h=P)=>{q+=`<text x="14" y="${y+h/2}" font-family="Poppins" font-size="17" fill="#f3dfc0">${name}</text>`+kinds.map((k,i)=>f(k,X+i*P,y)).join('');y+=h;};
const GREY='filter="url(#grey)"',mate=i=>kinds[(kinds.indexOf(i)+5)%kinds.length];
row('90 px',(k,x,y)=>pic(k,x,y,S));row('Phone 1x',(k,x,y)=>pic(k,x+16,y,58),70);row('Dimmed',(k,x,y)=>pic(k,x,y,S,true));row('Grey',(k,x,y)=>pic(k,x,y,S,false,GREY));row('Grey, dimmed',(k,x,y)=>pic(k,x,y,S,true,GREY));
const O=S*T.STEP/256/2;
[['top left',-1,-1],['top right',1,-1],['low left',-1,1],['low right',1,1]].forEach(([n,dx,dy])=>row(n,(k,x,y)=>`<svg x="${x}" y="${y}" width="${P}" height="${P}">${pic(k,2,2,S,true)}${pic(mate(k),2+dx*O,2+dy*O,S,false)}</svg>`,P+4));
fs.writeFileSync(path.join(OUT,'sheet.png'),new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" width="${X+12*P+10}" height="${y+12}"><filter id="grey" color-interpolation-filters="sRGB"><feColorMatrix type="matrix" values=".3 .59 .11 0 0 .3 .59 .11 0 0 .3 .59 .11 0 0 0 0 0 1 0"/></filter><rect width="100%" height="100%" fill="#4a2a2c"/>${q}</svg>`,{font:{fontFiles:[font],loadSystemFonts:false}}).render().asPng());
