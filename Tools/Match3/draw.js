// node draw.js [--install]   makes everything in out/, checks it, and with --install copies it into the game
const fs=require('fs'),path=require('path'),{Resvg}=require('@resvg/resvg-js');const {save}=require('./lib'),B=require('./bonuses'),E=require('./effects');
const ART=path.join(__dirname,'../../Assets/Games/Match3/Art'),OUT=path.join(__dirname,'out');
for(const d of ['Pieces','Effects'])fs.mkdirSync(path.join(OUT,d),{recursive:true});
for(const [k,d] of Object.entries(B.all))save(path.join(OUT,'Pieces',k+'.png'),d,204,false,204);
for(const [k,f] of Object.entries(E.all))fs.writeFileSync(path.join(OUT,'Effects',k+'.png'),f());
for(const [k,d] of Object.entries(E.svg))save(path.join(OUT,'Effects',k+'.png'),d,64,false,64);
for(const d of ['Pieces','Effects'])for(const f of fs.readdirSync(path.join(OUT,d))){
 const file=path.join(OUT,d,f),s=fs.readFileSync(file),w=s.readUInt32BE(16),h=s.readUInt32BE(20);
 const px=new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}"><image width="${w}" height="${h}" href="data:image/png;base64,${s.toString('base64')}"/></svg>`).render().pixels;
 let edge=0;for(let i=0;i<w*h;i++){const x=i%w,y=i/w|0;if(!x||!y||x==w-1||y==h-1)edge=Math.max(edge,px[i*4+3]);}
 if(f!='noise.png'&&edge>2)throw Error(`${f} is cut at its border (alpha ${edge})`);
 if(process.argv.includes('--install'))fs.copyFileSync(file,path.join(ART,d,f));console.log(d,f,w,h);}
