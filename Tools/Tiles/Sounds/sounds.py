# The sounds of "Special Delivery": paper, wood, wax, string, a post horn. 44.1 kHz mono, no libraries.
# From the project's root: python Tools/Tiles/Sounds/sounds.py Assets/Games/Tiles/Sounds
# Then: python Tools/Tiles/Sounds/check.py Assets/Games/Tiles/Sounds <folder for the mix>
import array,hashlib,math,os,random,sys,wave
sys.dont_write_bytecode=True
from ear import R,db,loudness
out=sys.argv[1]; os.makedirs(out,exist_ok=True)

# Every note is from the pentatonic scale on C of the other games, so whatever overlaps stays in tune.
C4,G4,A4,C5,D5,E5,G5,A5,C6,D6,E6,G6=(261.63*2**(n/12) for n in(0,7,9,12,14,16,19,21,24,26,28,31))
sin=lambda f,t:math.sin(2*math.pi*f*t)
hit=lambda t,a,d:0 if t<0 else (t/a if t<a else math.exp(-(t-a)/d))
hump=lambda t,length:math.sin(math.pi*t/length)**2 if 0<t<length else 0 # soft at both ends
smooth=lambda t,a,b:0 if t<a else 1 if t>b else (3-2*(t-a)/(b-a))*((t-a)/(b-a))**2 # 0 at a, 1 at b
puff=lambda t,a,length:smooth(t,0,a)*(1-smooth(t,a,length)) # up in a, gone at length
wood=lambda t,f,d:0 if t<0 else sin(f,t)*hit(t,.002,d)+.3*sin(2.76*f,t)*hit(t,.0015,d*.35)+.08*sin(5.4*f,t)*hit(t,.001,d*.15) # a block
bar=lambda t,f,d:0 if t<0 else sin(f,t)*hit(t,.003,d)+.22*sin(4*f,t)*hit(t,.002,d*.25)+.1*sin(2*f,t)*hit(t,.003,d*.6) # a marimba

class Noise:
    """Noise between two frequencies. Call it once for each sample."""
    def __init__(s,seed): s.r=random.Random(seed).random; s.a=s.b=s.c=0
    def __call__(s,low,high):
        k=1-math.exp(-6.2832*high/R)
        s.a+=(2*s.r()-1-s.a)*k; s.b+=(s.a-s.b)*k; s.c+=(s.b-s.c)*(1-math.exp(-6.2832*low/R))
        return s.b-s.c

class Voice:
    """A tone whose pitch may change, with its overtones' strengths. Call it once for each sample."""
    def __init__(s,*parts): s.parts=parts; s.p=0
    def __call__(s,f): s.p+=f/R; return sum(a*math.sin(6.283185*k*s.p) for k,a in enumerate(s.parts,1))

class Horn:
    """The post horn: overtones that open with the breath, a small slide into the note."""
    def __init__(s): s.p=0
    def __call__(s,t,f,length):
        if not 0<=t<length: return 0
        breath=smooth(t,0,.03)*(1-smooth(t,length*.55,length)); s.p+=f*(1-.03*math.exp(-t/.018)+.004*sin(5.5,t)*smooth(t,.15,.4))/R
        return breath*sum(a*breath**(.35*k)*math.sin(6.283185*(k+1)*s.p) for k,a in enumerate((1,.75,.5,.3,.14,.06)))

META='''fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''
FOLDER='''fileFormatVersion: 2
guid: %s
folderAsset: yes
DefaultImporter:
  externalObjects: {}
  userData: 
  assetBundleName: 
  assetBundleVariant: 
'''
def meta(path,text):
    """The guid comes from the name. A .meta that is there already is left alone: Unity or the owner may have changed it."""
    if not os.path.exists(path+'.meta'):
        with open(path+'.meta','w',newline='\n') as f: f.write(text%hashlib.md5(('gamebox/tiles/sounds/'+os.path.basename(path)).encode()).hexdigest())

def save(name,level,v):
    """`level` is the loudness for the ear (ear.py), so the ranks are set here and nowhere else."""
    mean=sum(v)/len(v) if name in LOOPS else 0; v=[x-mean for x in v]
    gain=10**((level-loudness(v))/20); top=gain*max(map(abs,v))
    assert top<=.7,f'{name}: peak {db(top):.1f} dB, must be under -3'
    data=array.array('h',(round(32767*gain*x) for x in v))
    if sys.byteorder=='big': data.byteswap()
    path=f'{out}/{name}.wav'
    with wave.open(path,'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(data.tobytes())
    meta(path,META)

def write(name,length,level,f):
    n=int(length*R); fade=int(.012*R)
    save(name,level,[f(i/R)*min(1,(n-1-i)/fade) for i in range(n)])

LOOPS='Heartbeat','SortingRoom'
def loop(name,length,level,air,events):
    """`air` is noise whose end is blended into its beginning; each event (start, length, f) must end before the loop does."""
    n,x=int(length*R),R; v=[air(i/R) for i in range(n+x)]
    v=[v[i]*math.sqrt(i/x)+v[n+i]*math.sqrt(1-i/x) for i in range(x)]+v[x:n]
    for start,l,f in events:
        assert 0<=start and start+l<length,f'{name}: an event crosses the seam'
        for i in range(int(l*R)): v[int(start*R)+i]+=f(i/R)
    save(name,level,v)

def grains(seed,times,low,high,decay):
    """Short bits of noise at `times` = [(start, strength)]: a zip, a riffle, a crackle."""
    n=Noise(seed)
    return lambda t:n(low,high)*sum(a*hit(t-s,.0012,decay) for s,a in times if 0<=t-s<decay*7)

meta(out,FOLDER)

# --- A tap: up to ten a second ---
for i,(low,high,f,second) in enumerate([(700,2300,640,.021),(800,2600,700,.017),(620,2100,590,.025)]):
    n=Noise(20+i); write(f'Pick{i+1}',.065,-36,lambda t:3*n(low,high)*(hit(t,.002,.006)+.45*hit(t-second,.002,.007))+.28*sin(f,t)*hit(t,.002,.01))
# The note stays, the wood differs: another pitch would leave the key.
for i,(d,body,tick) in enumerate([(.03,.5,1.2),(.026,.7,.9),(.034,.35,1.5)]):
    n=Noise(30+i); write(f'Land{i+1}',.12,-34,lambda t:wood(t,C5,d)+body*wood(t,C4*1.5,d*.8)+tick*n(500,2200)*hit(t,.0015,.005))
for i,(d,body,tick) in enumerate([(.04,.4,1.1),(.036,.6,.8)]):
    n=Noise(35+i); write(f'Pair{i+1}',.16,-32,lambda t:wood(t,E5,d)+body*wood(t,C5,d*.7)+tick*n(500,2200)*hit(t,.0015,.005))
n=Noise(40); write('Refuse',.14,-31,lambda t:wood(t,392,.02)+.7*wood(t-.055,330,.022)+.8*n(250,900)*hit(t,.003,.012))
n=Noise(41); write('Freed',.05,-39,lambda t:2*n(900,3000)*hit(t,.002,.005)+.5*sin(G5,t)*hit(t,.002,.009))

# --- The clear: string zips, stamp thumps at 0.17 s, bundle drops at 0.37 s ---
def zipped():
    t,all=.003,[]
    while t<.15: all.append((t,.35+.65*t/.15)); t+=.0125-.045*t # quicker and quicker
    return all
z,ink,bag=grains(50,zipped(),700,2800,.0032),Noise(51),Noise(52)
def clear(t):
    u,w=t-.17,t-.37
    thump=wood(u,C4,.045)*.75+.85*wood(u,G4,.045)+.55*bar(u,C5,.11)+.3*bar(u,E5,.1)+2.2*ink(300,1700)*hit(u,.002,.016)
    return 1.4*z(t)+thump+2.2*bag(250,1100)*(hit(w,.008,.05)+.4*hit(w-.05,.01,.04))+.4*wood(w,G4,.035)
write('Clear',.62,-22,clear)
# One a level, played with the thump. A chord upwards: E G C E G.
for i,(f,level) in enumerate([(E5,-23),(G5,-22),(C6,-20.5),(E6,-19),(G6,-18.5)]):
    h=Horn(); write(f'Express{i+2}',.42+.06*i,level,lambda t:bar(t,f,.13+.015*i)+.3*bar(t-.07,f*1.5 if f in(C6,) else f*2 if i<2 else f,.09)+.1*(1+.25*i)*h(t,f/2,.4+.05*i))

# --- Blockers: play SealBreak and StringSnap 0.08 s after the thump, so that not all start in one instant ---
wax=grains(60,[(.002,1),(.011,.5),(.032,.85),(.041,.4),(.07,.3),(.1,.22),(.137,.16),(.19,.1)],600,3200,.004)
write('SealBreak',.32,-24,lambda t:3*wax(t)+.6*wood(t,392,.02)+.45*wood(t-.03,523,.018)+sum(a*wood(t-s,f,.014) for s,f,a in((.075,C6,.22),(.112,A5,.17),(.15,D6,.13),(.2,G5,.09))))
v,n=Voice(1,.55,.4,.22,.12),Noise(61); write('StringSnap',.24,-28,lambda t:v(G4*(1+.5*math.exp(-t/.02)))*hit(t,.0015,.045)*(.8+.2*sin(38,t))+1.6*n(900,3000)*hit(t,.001,.005))
n=Noise(62); write('EnvelopeOpen',.26,-29,lambda t:n(400+1500*t/.2,1500+1700*t/.2)*(.25+.75*t/.16)*(1-smooth(t,.14,.2))*smooth(t,0,.02)+.35*wood(t-.165,G4,.02)+.7*n(500,2000)*hit(t-.165,.002,.008))
n=Noise(63); write('InkDry',.24,-36,lambda t:n(1300-600*t/.24,3300-1500*t/.24)*puff(t,.03,.23))
def drop(t,f): return 0 if t<0 else math.sin(6.283185*(f*t+f*.55*(t-.022*(1-math.exp(-t/.022)))))*hit(t,.004,.026) # the pitch of a drop goes up
write('InkWet',.2,-36,lambda t:drop(t,G4)+.5*drop(t-.075,C5))

# --- Special delivery ---
h1,h2=Horn(),Horn(); write('GoldClear',.85,-19,lambda t:h1(t,G4,.24)+1.15*h2(t-.2,C5,.62)+.25*bar(t-.2,E6,.2)+.18*bar(t-.27,G6,.2))
for i,(gap,low) in enumerate([(.066,380),(.074,300)]):
    n=Noise(70+i); write(f'Wings{i+1}',.46,-29,lambda t:n(low,low+1500)*sum((1-.13*k)*hump(t-gap*k-.002,.058) for k in range(6)))
n=Noise(72); write('CourierDrop',.2,-29,lambda t:1.3*n(500,2200)*hump(t,.07)+wood(t-.05,G4,.03)+.5*wood(t-.05,C5,.025)+.25*wood(t-.115,G4,.02))

# --- Shelf at 6: four slow double beats. Overtones up to 600 Hz, or a phone would play nothing. ---
def beat(f,a): return lambda t:a*(.8*sin(f,t)+.8*sin(2*f,t)+.6*sin(3*f,t)+.25*sin(4*f,t))*puff(t,.028,.17)
loop('Heartbeat',4.4,-41,lambda t:0,[(.1+1.1*k+s,.2,beat(f*(1+.01*(k%2)),a*(1-.05*(k%3)))) for k in range(4) for s,f,a in((0,147,1),(.27,131,.7))])

# --- Boosters ---
n=Noise(80); write('Undo',.24,-28,lambda t:n(500+900*t/.2,1500+1800*t/.2)*(math.exp((t-.18)/.045) if t<.18 else 1-smooth(t,.18,.192))+.5*sin(C5+220*t,t)*(math.exp((t-.18)/.03) if t<.18 else 1-smooth(t,.18,.195)))
n=Noise(81); write('TakeOut',.52,-26,lambda t:1.1*n(500,1900)*sum(hump(t-.13*k,.12) for k in range(3))+.8*sum(wood(t-.13*k-.1,f,.035) for k,f in enumerate((C5,E5,G5))))
def cards():
    r,t,all=random.Random(82),.004,[]
    while t<.46: all.append((t,r.uniform(.6,1)*(.5+.5*hump(t+.05,.56)))); t+=(.03-.02*hump(t,.5))*r.uniform(.9,1.1)
    return all
riffle,n=grains(83,cards(),650,2700,.005),Noise(84); write('Shuffle',.66,-25,lambda t:1.6*riffle(t)+.5*wood(t-.52,G4,.03)+.5*wood(t-.52,C5,.025)+n(500,2000)*hit(t-.52,.002,.012))
v,n=Voice(1,.7,.5,.35,.2),Noise(85); write('Magnet',.72,-23,lambda t:.55*v(C4*(.75+.25*smooth(t,.05,.42)))*(.72+.28*sin(17,t))*smooth(t,0,.12)*(1-smooth(t,.44,.5))+1.1*wood(t-.49,C5,.04)+.8*wood(t-.49,G5,.035)+.5*wood(t-.545,C5,.03)+1.5*n(600,2400)*hit(t-.49,.0015,.006))

# --- The end of a level ---
for i,(f,level) in enumerate([(G5,-25),(C6,-24),(E6,-21)]): # the last three stamps land; the third is the last of the pile
    write(f'Last{i+1}',.3+.1*i,level,lambda t:bar(t,f,.09+.03*i)+.5*wood(t,f/2,.04)+(.4*bar(t-.06,G6,.12) if i==2 else 0))
tune=[(0,.13,G4),(.13,.13,C5),(.26,.13,E5),(.39,.3,G5),(.66,.13,E5),(.79,.71,G5)]
horns=[Horn() for _ in range(8)]
write('Win',1.5,-16,lambda t:sum(h(t-s,f,l) for h,(s,l,f) in zip(horns,tune))+.6*horns[6](t-.79,C5,.71)+.5*horns[7](t-.79,E5,.71)+.35*sum(bar(t-s,f,.2) for s,f in((.79,C6),(.86,E6),(.93,G6))))
for i,(f,level) in enumerate([(C6,-21),(E6,-20),(G6,-19)]):
    n=Noise(90+i); write(f'Star{i+1}',.5+.12*i,level,lambda t:bar(t,f,.14+.03*i)+.35*bar(t-.012,f/2,.12)+.6*n(500,1900)*hit(t,.002,.01)+(.3*bar(t-.09,C6,.2) if i==2 else 0))
# Wood slides into one corner, the stamps knock against each other, a low thud. No tune, no blame.
n=Noise(95); knocks=[(.16,A4,.3),(.29,G4,.4),(.39,C5,.35),(.47,G4,.5),(.53,A4,.45)]
write('Loss',.95,-24,lambda t:1.7*n(220,900)*smooth(t,0,.06)*(.3+.7*smooth(t,.05,.5))*(1-smooth(t,.5,.62))*(.75+.25*sin(23,t))+.6*sum(a*wood(t-s,f,.025) for s,f,a in knocks)+.6*wood(t-.6,196,.07)+.7*wood(t-.6,C4,.07)+.35*wood(t-.6,G4,.05)+.9*n(200,700)*hit(t-.6,.004,.03))

# --- Album, route ---
n=Noise(100); write('AlbumStamp',.3,-25,lambda t:.8*n(600,2200)*hump(t,.13)+.9*wood(t-.12,G4,.03)+.5*bar(t-.12,G5,.07)+1.2*n(350,1300)*hit(t-.12,.004,.02))
n=Noise(101); write('PageFull',1.2,-18,lambda t:.25*n(500,2200)*hump(t,.22)+sum(bar(t-.1-.09*k,f,.13+.03*k) for k,f in enumerate((C5,E5,G5,C6)))+.45*(bar(t-.5,E6,.22)+bar(t-.5,G5,.22)+bar(t-.5,C5,.22)))
n=Noise(102); write('HouseOpen',.95,-20,lambda t:.6*wood(t,G4,.022)+.5*wood(t-.06,C5,.02)+1.1*n(500,1800)*hit(t,.002,.008)+.22*n(300,1100)*hump(t-.08,.24)+sum(bar(t-s,f,.2)+.3*bar(t-s,2*f,.1) for s,f in((.24,E6),(.43,C6))))
for i,f in enumerate((349,311)):
    n=Noise(110+i); write(f'Step{i+1}',.12,-36,lambda t:.7*wood(t,f,.016)+1.4*n(350,1500)*(hit(t,.003,.011)+.5*hit(t-.034,.006,.016)))

# --- The sorting room, very quiet: air, now and then paper or a far stamp, one far bell ---
air,draught=Noise(120),Noise(121)
def rustle(seed,a):
    n=Noise(seed); r=random.Random(seed); at,l=r.uniform(.14,.24),r.uniform(.2,.34)
    return lambda t:a*n(500,1700)*(hump(t,at*1.4)+.7*hump(t-at,l))
def far(f,a): return lambda t:a*(sin(f,t)+.4*sin(1.5*f,t))*hit(t,.012,.05) # rounded by the distance
def church(t): return .1*(sin(C5,t)+.5*sin(E5,t)*math.exp(-t)+.3*sin(2*C5,t)*math.exp(-2*t))*hit(t,.05,.75)*(1-smooth(t,2.3,3))
r,events,t=random.Random(122),[(13.2,3,church)],.6
while t<23:
    events.append((t,.62,rustle(int(t*100),r.uniform(.4,.75))) if r.random()<.6 else (t,.3,far(r.choice((A4*.5,C4,G4*.75)),r.uniform(.08,.15)))); t+=r.uniform(.9,2.3)
loop('SortingRoom',24,-43,lambda t:air(170,560)*(.85+.15*sin(1/24,t))+.2*draught(500,1500)*(.8+.2*sin(2/24,t)),events)
