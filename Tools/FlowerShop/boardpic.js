const { lin,rr,save,line } = require('./lib');const fs=require('fs');const {Resvg}=require('@resvg/resvg-js');
const C=7,R=9,M=.45,U=100,W=(C+2*M)*U,H=(R+2*M)*U;
let s=rr(14,14,W-28,H-28,46,'url(#a)','stroke="#c78be8" stroke-width="5"')+rr(24,24,W-48,H-48,38,'none','stroke="#1d0c38" stroke-width="5" opacity=".6"');
for(let r=0;r<R;r++)for(let c=0;c<C;c++)s+=rr((M+c)*U+3,(M+r)*U+3,U-6,U-6,17,(r+c)%2?'#5a3a8c':'#50327f')+rr((M+c)*U+3,(M+r)*U+3,U-6,U-6,17,'none','stroke="#7a56b4" stroke-width="2.5" opacity=".6"');
const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${W*1.4}" height="${H*1.4}" viewBox="0 0 ${W} ${H}"><defs><linearGradient id="a" x2="0" y2="1"><stop stop-color="#38205f"/><stop offset="1" stop-color="#2a174c"/></linearGradient></defs>${s}</svg>`;
fs.writeFileSync(process.argv[2],new Resvg(svg).render().asPng());
