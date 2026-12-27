# The sounds of "Where's My Umbrella?": wood, paper, small brass bells. 44.1 kHz mono. The list is in SOUNDS.md.
# From the project's root: python Tools/HiddenObject/sounds.py Assets/Games/Hidden/Sounds
import array,math,os,random,sys,wave
R=44100; out=sys.argv[1]; os.makedirs(out,exist_ok=True)
penta=[0,2,4,7,9]; C5=523.25 # the scale of the flower shop, so its clips can be used here too
hz=lambda i:C5*2**(i//5+penta[i%5]/12)
sin=lambda f,t:math.sin(2*math.pi*f*t)
hit=lambda t,a,d:0 if t<0 else (t/a if t<a else math.exp(-(t-a)/d))
hump=lambda t,length:math.sin(math.pi*t/length)**2 if 0<t<length else 0 # soft at both ends
smooth=lambda t,a,b:0 if t<a else 1 if t>b else (3-2*(t-a)/(b-a))*((t-a)/(b-a))**2 # 0 at a, 1 at b
puff=lambda t,a,length:smooth(t,0,a)*(1-smooth(t,a,length)) # up in a, gone at length
bell=lambda t,f,d:0 if t<0 else (sin(f,t)+.35*sin(2.01*f,t)*math.exp(-t/d)+.18*sin(3.98*f,t)*math.exp(-3*t/d))*hit(t,.003,d)
wood=lambda t,f,d:0 if t<0 else (sin(f,t)*hit(t,.0015,d)+.5*sin(2.76*f,t)*hit(t,.001,d*.4)+.2*sin(5.4*f,t)*hit(t,.001,d*.15)) # a struck bar

class Noise:
    """Noise between two frequencies. Call it once for each sample."""
    def __init__(s,seed): s.r=random.Random(seed); s.a=s.b=s.c=0
    def __call__(s,low,high):
        k=lambda f:1-math.exp(-2*math.pi*f/R)
        s.a+=(s.r.uniform(-1,1)-s.a)*k(high); s.b+=(s.a-s.b)*k(high); s.c+=(s.b-s.c)*k(low)
        return s.b-s.c

class Voice:
    """A tone whose pitch may change, with its overtones' strengths. Call it once for each sample."""
    def __init__(s,*parts): s.parts=parts; s.p=0
    def __call__(s,f): s.p+=f/R; return sum(a*math.sin(2*math.pi*k*s.p) for k,a in enumerate(s.parts,1))

def save(name,v,peak):
    top=max(map(abs,v)); data=array.array('h',(round(32767*peak*x/top) for x in v))
    if sys.byteorder=='big': data.byteswap()
    with wave.open(f'{out}/{name}.wav','wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(data.tobytes())

def write(name,length,peak,f):
    n=int(length*R); fade=int(.012*R)
    save(name,[f(i/R)*min(1,(n-1-i)/fade) for i in range(n)],peak)

def loop(name,length,peak,air,events):
    """`air` is noise whose end is blended into its beginning; each event (start, length, f) must end before the loop does."""
    n,x=length*R,2*R; v=[air(i/R) for i in range(n+x)]
    v=[v[i]*math.sqrt(i/x)+v[n+i]*math.sqrt(1-i/x) for i in range(x)]+v[x:n]
    for start,l,f in events:
        assert 0<=start and start+l<length,f'{name}: an event crosses the seam'
        for i in range(int(l*R)): v[int(start*R)+i]+=f(i/R)
    save(name,v,peak)

# Finding
for i,k in enumerate([0,2,3,5,7]):
    write(f'Find{i+1}',.42+.04*i,.3,lambda t:.7*wood(t,hz(k-5),.05)+bell(t-.012,hz(k),.1+.012*i)+.55*bell(t-.085,hz(k+2),.12+.012*i))
n1=Noise(1); write('Fly',.3,.11,lambda t:n1(300+900*t/.3,900+2600*t/.3)*hump(t,.3)*(.4+t/.3))
n2=Noise(2); write('Stamp',.13,.24,lambda t:.7*wood(t,210,.022)+.8*wood(t,440,.02)+4*n2(500,3000)*(hit(t,.001,.012)+.35*hit(t-.045,.004,.014)))
v1=Voice(1,.42,.2,.07,.03); write('Thanks',.56,.18,lambda t:v1((hz(-2)+(hz(0)-hz(-2))*smooth(t,.17,.24))*(1+.008*sin(5.5,t)))*(puff(t,.03,.23)+1.1*puff(t-.18,.05,.37)))

# Wrong taps
for i,f in enumerate([330,352,311]):
    write(f'Miss{i+1}',.1,.16,lambda t:wood(t,f,.017+.002*i)+.3*wood(t,f*1.52,.01))
v2=Voice(1,.5,.25,.1,.04); write('Close',.44,.14,lambda t:v2(hz(-3)*(1-.03*smooth(t,.05,.18)) if t<.21 else hz(-4)*(1-.05*smooth(t,.26,.42)))*(puff(t,.03,.19)+puff(t-.21,.03,.22)))
v3,n3=Voice(1,.06),Noise(3); write('Whistle',.3,.13,lambda t:(v3(hz(8)*(1+.018*sin(26,t)-.05*math.exp(-t/.02)))*(.72+.28*sin(26,t))+.5*n3(1100,2400))*smooth(t,0,.018)*(1-smooth(t,.2,.29)))
v4=Voice(1,.2,.05); write('ComboDown',.26,.11,lambda t:v4(hz(2)+(hz(0)-hz(2))*smooth(t,.04,.17))*hit(t,.008,.07))

# Things that open
n4=Noise(4); write('Drawer',.46,.2,lambda t:2.6*n4(260,1100)*(.65+.35*sin(31,t))*smooth(t,0,.02)*(1-smooth(t,.26,.36))+.4*wood(t-.34,210,.03)+.4*wood(t-.34,560,.02))
n5=Noise(5); write('Curtain',.5,.17,lambda t:3*n5(500,2600)*(puff(t,.04,.3)+.6*hump(t-.18,.3))+.28*sum(bell(t-.05-.055*i-.004*i*i,hz(10+i%3),.02) for i in range(6)))
def creak(seed):
    r=random.Random(seed); t,pulses=.002,[]
    while t<.4: pulses.append((t,r.uniform(.6,1))); t+=r.uniform(.85,1.15)/(48+70*(t/.4)) # the wood slips more and more often
    return lambda t:sum(a*(sin(520+500*p,t-p)*hit(t-p,.0008,.006)+.5*sin(1180+700*p,t-p)*hit(t-p,.0006,.003)) for p,a in pulses if 0<=t-p<.05)*(.5+.5*hump(t,.44))
c1=creak(6); write('Lid',.6,.19,lambda t:c1(t)+.4*wood(t-.44,235,.03)+.4*wood(t-.44,610,.02))

# Animals
n7=Noise(7); write('Sniff',.42,.16,lambda t:n7(700+1500*(t%.2),1900+3000*(t%.2))*(puff(t,.03,.14)+.9*puff(t-.2,.03,.16)))
v8,n8=Voice(1,.7,.5,.28,.14,.06),Noise(8); write('Bark',.24,.24,lambda t:(v8(250+230*hump(t+.01,.13))+2.2*n8(400,1500))*hit(t,.008,.045))
v9,n9=Voice(1,.8,.7,.5,.35,.2),Noise(9); write('Purr',1.5,.2,lambda t:(.35*v9(125)+6*n9(350,1000))*(.12+.88*max(0,sin(24,t))**1.5)*(puff(t,.15,.74)+.85*puff(t-.76,.15,.74)))

# Rare moments
kazoo=Voice(1,.75,.7,.42,.25,.1); tune=[(0,-2),(.13,0),(.26,2),(.39,0),(.52,3)]
def fanfare(t):
    start,k=[x for x in tune if x[0]<=t][-1]; u=t-start
    return kazoo(hz(k)*(1-.05*math.exp(-u/.015)+(.012*sin(6,u) if start==.52 else 0)))*smooth(u,0,.012)*(1-smooth(u,.09,.128) if start<.52 else 1-smooth(u,.22,.42))
write('Oddity',.96,.2,fanfare)
v10,n10=Voice(1,.1,.08),Noise(10); write('Cuckoo',.72,.13,lambda t:(v10(hz(3) if t<.27 else hz(2))+.5*n10(500,1500))*(puff(t,.025,.23)+1.1*puff(t-.29,.03,.4)))

# The station, very quiet
def swell(t,length,k): return .8+.2*sin(k/length,t)
hall,room=Noise(11),Noise(12)
def thump(a,seed):
    n=Noise(seed); return lambda t:a*(sin(170,t)+.6*sin(290,t)+4*n(200,600))*hit(t,.012,.05)
far=lambda s:math.exp(-((s-11.5)/3.6)**2) # the train comes and goes once
train=[(s+d,.3,thump(.16*g*far(s),i)) for i,s in enumerate(3+.98*j for j in range(18)) for d,g in((0,1),(.17,.7))]
loop('StationDay',24,.05,lambda t:hall(160,520)*swell(t,24,1)+.25*room(500,1500)*swell(t,24,2),train)
night,leaves=Noise(13),Noise(14)
def chirp(f,a): return lambda t:a*sin(f,t)*sum(hump(t-.042*i,.034) for i in range(4))
def crickets():
    r=random.Random(15); all=[]
    for f,a,gap in((2510,.03,1.5),(2790,.017,2.1)):
        t=r.uniform(.3,1)
        while t<19.6: all.append((t,.17,chirp(f,a*r.uniform(.6,1)))); t+=gap*r.uniform(.75,1.5)
    return all
loop('StationEvening',20,.035,lambda t:night(140,420)*swell(t,20,1)+.2*leaves(500,1300)*swell(t,20,3),crickets())
