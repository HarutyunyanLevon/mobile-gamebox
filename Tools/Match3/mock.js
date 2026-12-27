// node mock.js out.png [width]   a full board with the new pictures from out/, to judge them among the candies
const fs=require('fs'),path=require('path'),{Resvg}=require('@resvg/resvg-js');
const ART=path.join(__dirname,'../../Assets/Games/Match3/Art'),OUT=path.join(__dirname,'out');
const [,,out,width=1080]=process.argv;
const img=f=>{const mine=path.join(OUT,f+'.png');return 'data:image/png;base64,'+fs.readFileSync(fs.existsSync(mine)?mine:path.join(ART,f+'.png')).toString('base64');};
const N={r:'gem_red',b:'gem_blue',g:'gem_green',y:'gem_yellow',p:'gem_purple',H:'line_h',V:'line_v',B:'bomb',F:'butterfly',C:'color_ball',X:'box',c:'cherry'};
// * = on jelly, + = lit
const rows=['r b y p g r* b* y','p H g r b* V* y g','y r B g y* p* B* r','b X X F r b F* p','g X X y C g C* b','r p b H+ V+ B+ F+ C+','y g r b p y r g','V r H y B g F p'].map(r=>r.split(' '));
const P=127,Z=165,BOARD=1130; // from a shot of the game at 1080: cells 127 apart, a 204 picture drawn at 165, the board's picture at 1130
const pic=(f,x,y,s,e='')=>`<image x="${x-s/2}" y="${y-s/2}" width="${s}" height="${s}" href="${img(f)}" ${e}/>`;
let s='';rows.forEach((r,j)=>r.forEach((t,i)=>{const x=540+(i-3.5)*P,y=540+(j-3.5)*P;if(t.includes('*'))s+=pic('Pieces/jelly',x,y,Z);}));
rows.forEach((r,j)=>r.forEach((t,i)=>{const x=540+(i-3.5)*P,y=540+(j-3.5)*P,n=N[t[0]];s+=pic('Pieces/'+n,x,y,Z);if(t.includes('+'))s+=pic(`Pieces/${n}_light`,x,y,Z,'style="mix-blend-mode:screen"');}));
fs.writeFileSync(out,new Resvg(`<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1080 1080" width="${width}" height="${width}"><rect width="1080" height="1080" fill="#5b2b80"/>${pic('Board/board',540,540,BOARD)}${s}</svg>`,{fitTo:{mode:'width',value:+width}}).render().asPng());
