// node sheet.js   all parts to look at: out/finds.png and out/clutter.png
const {save,rr,at}=require('./lib');const sheet=(file,L,C=10,W=270,H=260)=>{const R=Math.ceil(L.length/C);save(file,()=>rr(0,0,C*W,R*H,0,'#8a5a6a')+L.map(([,f,s=1],i)=>at(f(),W/2+i%C*W,H-15+(i/C|0)*H,s)).join(''),[C*W*.62,R*H*.62],false,[C*W,R*H]);};
require('fs').mkdirSync('out',{recursive:true});
const {things}=require('./finds');sheet('out/finds.png',things.map(t=>[t.name,()=>/scarf|watch/.test(t.name)?at(t.draw(),0,-190):t.draw(),1]));
try{const C=require('./clutter');sheet('out/clutter.png',Object.values(C.sheet),12);}catch(e){console.error(e);}
