# The flower shop's sounds: soft bells and plucks, 44.1 kHz mono.
import os,math,random,struct,wave,sys
R=44100; out=sys.argv[1]; os.makedirs(out,exist_ok=True)
penta=[0,2,4,7,9]; C5=523.25
hz=lambda i:C5*2**(i//5+penta[i%5]/12)
sin=lambda f,t:math.sin(2*math.pi*f*t)
hit=lambda t,a,d:0 if t<0 else (t/a if t<a else math.exp(-(t-a)/d))
bell=lambda t,f,d:0 if t<0 else (sin(f,t)+.35*sin(2.01*f,t)*math.exp(-t/d)+.18*sin(3.98*f,t)*math.exp(-3*t/d))*hit(t,.003,d)
glide=lambda t,a,b,k:b*t+(a-b)*k*(1-math.exp(-t/k))
def tone(t,a,b,k): return math.sin(2*math.pi*glide(t,a,b,k))
class Noise:
    def __init__(s,seed): s.r=random.Random(seed); s.v=0
    def __call__(s,cut): s.v+=(s.r.uniform(-1,1)-s.v)*min(1,2*math.pi*cut/R); return s.v
def write(name,length,peak,f):
    n=int(length*R); v=[f(i/R) for i in range(n)]; top=max(map(abs,v)) or 1; fade=int(.012*R)
    w=wave.open(f'{out}/{name}.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(R)
    w.writeframes(b''.join(struct.pack('<h',int(32767*peak*x/top*min(1,(n-i)/fade))) for i,x in enumerate(v))); w.close()
phrase=lambda t,notes,gap,d:sum(bell(t-i*gap,hz(k),d) for i,k in enumerate(notes))
for i in range(7):
    n=Noise(i); write(f'Merge{i+2:02}',.34+.03*i,.3,lambda t,i=i,n=n:.8*tone(t,hz(i)/2,hz(i),.02)*hit(t,.003,.05)+bell(t-.035,hz(i+2),.09+.012*i)+(.7*bell(t-.09,hz(i+4),.12) if i>2 else 0)+(.6*bell(t-.15,hz(i+7),.16) if i>4 else 0)+.1*n(6000)*hit(t,.002,.02))
n=Noise(20); write('Make',.2,.24,lambda t:tone(t,300,820,.03)*hit(t,.004,.045)+.25*n(3000)*hit(t,.002,.02))
write('Take',.07,.16,lambda t:tone(t,760,1040,.012)*hit(t,.002,.014))
n2=Noise(21); write('Drop',.12,.2,lambda t:tone(t,260,150,.02)*hit(t,.002,.028)+.5*n2(900)*hit(t,.002,.015))
n3=Noise(22); write('Rustle',.32,.24,lambda t:(n3(5200)-.6*n3(1500))*(hit(t,.01,.05)+.8*hit(t-.09,.01,.05)+.5*hit(t-.17,.01,.05)))
write('Bubble',.42,.2,lambda t:tone(t,420,1150,.16)*hit(t,.05,.11)+.5*bell(t-.16,hz(9),.1))
n4=Noise(23); write('Burst',.18,.3,lambda t:tone(t,1300,420,.018)*hit(t,.001,.025)+.8*n4(7000)*hit(t,.001,.018))
write('Order',.6,.22,lambda t:bell(t,hz(7),.16)+.8*bell(t-.12,hz(5),.2))
n5=Noise(24); write('Serve',.85,.3,lambda t:phrase(t,[5,7,9,10],.075,.17)+.5*sum(bell(t-.34-i*.06,3100+i*170,.05) for i in range(5)))
write('Sell',.36,.26,lambda t:bell(t,2093,.05)+.9*bell(t-.07,2794,.09))
write('Rest',.5,.22,lambda t:bell(t,hz(4),.13)+.9*bell(t-.13,hz(2),.13)+.8*bell(t-.26,hz(0),.18))
write('Ready',.5,.22,lambda t:bell(t,hz(2),.1)+.9*bell(t-.1,hz(5),.2))
write('Refuse',.2,.24,lambda t:tone(t,215,180,.05)*hit(t,.003,.035)+.8*tone(max(0,t-.085),190,150,.05)*hit(t-.085,.003,.035))
write('Gift',.8,.26,lambda t:phrase(t,[4,6,8,9,11],.07,.16))
write('Discover',.65,.2,lambda t:phrase(t,[9,11,12],.08,.18))
n6=Noise(25); write('Restore',1.6,.32,lambda t:sum(.6*hit(t-k,.002,.03)*(tone(max(0,t-k),240,160,.03)+.8*n6(1400)) for k in(0,.14,.28))+.8*phrase(t-.42,[0,2,4,5,7,9,10],.075,.24)+.5*sum(bell(t-1.0,hz(k),.32) for k in(5,7,9)))
