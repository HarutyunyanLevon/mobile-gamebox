// White and grey pictures for the effects, tinted in the game. Pixels are computed: value and alpha of each.
const zlib=require('zlib');const {rng}=require('./lib');
function png(w,h,f){const raw=Buffer.alloc(h*(1+w*4));for(let y=0;y<h;y++)for(let x=0;x<w;x++){const [v,a]=f(x,y).map(k=>Math.round(255*Math.min(1,Math.max(0,k))));raw.set([v,v,v,a],y*(1+w*4)+1+x*4);}
 const chunk=(t,d)=>{const b=Buffer.concat([Buffer.from(t),d]),l=Buffer.alloc(4),e=Buffer.alloc(4);l.writeUInt32BE(d.length);e.writeUInt32BE(zlib.crc32(b));return Buffer.concat([l,b,e]);};
 const H=Buffer.alloc(13);H.writeUInt32BE(w,0);H.writeUInt32BE(h,4);H.set([8,6,0,0,0],8);
 return Buffer.concat([Buffer.from([137,80,78,71,13,10,26,10]),chunk('IHDR',H),chunk('IDAT',zlib.deflateSync(raw,{level:9})),chunk('IEND',Buffer.alloc(0))]);}
const smooth=(a,b,x)=>{x=Math.min(1,Math.max(0,(x-a)/(b-a)));return x*x*(3-2*x);};
// Value noise that repeats after `n` cells, summed over octaves; x and y in 0..1.
function fbm(seed,n,oct){const layers=[];for(let o=0;o<oct;o++){const r=rng(seed+o*77),m=n<<o;layers.push([m,Array.from({length:m*m},r)]);}
 return (x,y)=>{let s=0,k=.5,t=0;for(const [m,v] of layers){const X=x*m,Y=y*m,i=Math.floor(X),j=Math.floor(Y),u=smooth(0,1,X-i),w=smooth(0,1,Y-j),q=(a,b)=>v[((b%m+m)%m)*m+(a%m+m)%m];
  s+=k*((q(i,j)*(1-u)+q(i+1,j)*u)*(1-w)+(q(i,j+1)*(1-u)+q(i+1,j+1)*u)*w);t+=k;k*=.5;}return s/t;};}
// Every grey equally often, so that a dissolve runs at an even speed.
function noise(){const N=256,f=fbm(11,6,4),v=[];for(let i=0;i<N*N;i++)v.push(f(i%N/N,(i/N|0)/N));
 const rank=[];v.map((_,i)=>i).sort((a,b)=>v[a]-v[b]).forEach((i,k)=>rank[i]=k/(N*N-1));return png(N,N,(x,y)=>[rank[y*N+x],1]);}
function smoke(){const N=128,f=fbm(23,4,4);return png(N,N,(x,y)=>{const u=(x+.5)/N*2-1,v=(y+.5)/N*2-1,n=f(x/N,y/N),d=Math.hypot(u,v)+(n-.5)*.4;
 return [.72+.28*smooth(.7,-.7,v+(n-.5)*1.5),smooth(.9,.25,d)*smooth(1,.8,Math.hypot(u,v))*.9];});}
function spark(){const N=128;return png(N,N,(x,y)=>{const u=Math.abs((x+.5)/N*2-1),v=Math.abs((y+.5)/N*2-1),d=Math.hypot(u,v);
 return [1,smooth(1,.72,Math.sqrt(u)+Math.sqrt(v))*smooth(1,.8,d)+.4*smooth(.6,0,d)];});}
exports.all={noise,smoke,spark};
// A splinter of hard candy: three flat faces.
exports.svg={shard:()=>{const {p}=require('./lib');return p('M38 4L49 27L27 60L15 39Z','#dcdcdc')+p('M38 4L34 32L15 39Z','#ffffff')+p('M38 4L49 27L34 32Z','#e8e8e8')+p('M15 39L34 32L27 60Z','#c8c8c8')+p('M34 32L49 27L27 60Z','#a8a8a8');}};
