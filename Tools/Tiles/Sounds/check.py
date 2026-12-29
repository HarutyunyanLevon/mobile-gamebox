# Measures the clips and mixes 20 s of a level into a file. Never plays anything.
# python Tools/Tiles/Sounds/check.py Assets/Games/Tiles/Sounds <folder for mix.wav>
import array,cmath,math,random,sys,wave
from pathlib import Path
sys.dont_write_bytecode=True
from ear import R,db,levels,loudness,weigh

def read(path):
    with wave.open(str(path)) as w: return [x/32768 for x in array.array('h',w.readframes(w.getnframes()))]
def fft(x):
    if len(x)==1: return x
    a,b=fft(x[::2]),fft(x[1::2]); n=len(x); o=[cmath.exp(-2j*math.pi*k/n)*b[k] for k in range(n//2)]
    return [p+q for p,q in zip(a,o)]+[p-q for p,q in zip(a,o)]
def shares(v):
    """Percent of the energy under 300 Hz (a phone is silent there), and from 2 to 5 kHz (harsh)."""
    n=4096; s=[0]*(n//2)
    for i in range(0,min(len(v),8*n),n):
        for k,c in enumerate(fft([x*(.5-.5*math.cos(2*math.pi*j/n)) for j,x in enumerate((v[i:i+n]+[0]*n)[:n])][:n])[:n//2]): s[k]+=abs(c)**2
    part=lambda a,b:round(100*sum(s[int(a*n/R):int(b*n/R)])/sum(s)); return part(0,300),part(2000,5000)

LOOPS='Heartbeat','SortingRoom'
clips={p.stem:read(p) for p in sorted(Path(sys.argv[1]).glob('*.wav'))}
print(f'{"clip":13} sec   ear  peak start  dc    end  <300 2-5k'); bad=[]
for name,v in clips.items():
    peak=max(map(abs,v)); start=next(i for i,x in enumerate(v) if abs(x)>peak*.1)/R*1000; dc=sum(v)/len(v); low,harsh=shares(v)
    step=max(abs(b-a) for a,b in zip(v,v[1:])); seam=abs(v[0]-v[-1])
    print(f'{name:13}{len(v)/R:5.2f}{loudness(v):6.1f}{db(peak):6.1f}{start:6.1f}{dc:8.4f}{abs(v[-1]):7.4f}{low:4}{harsh:5}')
    if db(peak)>-3 or abs(dc)>.001: bad.append(name+': peak or dc')
    if name in LOOPS and seam>step: bad.append(name+': seam')
    if name not in LOOPS and (abs(v[-1])>.0005 or abs(v[0])>.02): bad.append(name+': click at an end')

# --- 20 s of a level, as the code would play it ---
r=random.Random(1); log=[]; last={}; plays=[]
def play(t,name,spread=.014,gap=.045,volume=1):
    if t<last.get(name,-9)+gap: log.append(f'{t:.2f} {name}'); return # SoundPlayer drops it
    last[name]=t; plays.append((t,name,1+r.uniform(-spread,spread),volume))
def one(name,count,before={}):
    k=r.choice([i for i in range(1,count+1) if i!=before.get(name)]); before[name]=k; return f'{name}{k}'
def tap(t,kind='Land'):
    play(t,one('Pick',3),.05); play(t+.3,one(kind,3 if kind=='Land' else 2))
    for k in range(r.choice((0,1,2,3))): play(t+.06+.04*k,'Freed',.06,.03)
clears=[]
def triple(t,step,express=1,gold=False):
    for k,kind in enumerate(('Land','Pair','Pair')): tap(t+k*step,kind)
    c=t+2*step+.34; clears.append((c,express)); play(c,'Clear')
    if express>1: play(c+.17,f'Express{express}')
    if gold:
        play(c+.17,'GoldClear')
        for k in range(3): play(c+.5+.15*k,one('Wings',2),.05); play(c+1+.15*k,'CourierDrop',.03)
    return c
for t in(.3,.8,1.2,1.9): tap(t)
triple(2.6,.4); play(3.95,'SealBreak')
for i in range(8): tap(4.6+.1*i) # ten taps a second
t=5.7
for e in range(1,6): triple(t,.22 if e>2 else .3,e); t+=1.15 # Express to x5
play(11.2,'Refuse'); play(11.6,'InkDry'); play(11.62,'InkWet'); play(11.9,'StringSnap'); play(12.1,'EnvelopeOpen')
triple(12.4,.3,gold=True); tap(15.2); tap(15.6)
for k in range(3): play(16.3+.42*k,one('Pick',3),.05); play(16.6+.42*k+(.15 if k==2 else 0),f'Last{k+1}')
clears.append((17.65,1)); play(17.65,'Clear'); play(18.4,'Win')
n=20*R; bus={k:[0]*(n+3*R) for k in('taps','clear','rest')}
for t,name,pitch,volume in plays:
    v=clips[name]; b=bus['taps' if name[:4] in('Pick','Land','Pair','Free') else 'clear' if name[:4] in('Clea','Expr') else 'rest']; at=int(t*R)
    for i in range(int((len(v)-1)/pitch)): x=i*pitch; j=int(x); b[at+i]+=volume*(v[j]+(v[j+1]-v[j])*(x-j))
room,heart=clips['SortingRoom'],clips['Heartbeat']
for i in range(n):
    bus['rest'][i]+=room[i%len(room)]
    if 14.2*R<i<17.65*R: bus['rest'][i]+=heart[(i-int(14.2*R))%len(heart)]
mix=[a+b+c for a,b,c in zip(*bus.values())][:n]
top=max(range(n),key=lambda i:abs(mix[i])); L={k:levels(weigh(v[:n])) for k,v in bus.items()}; whole=levels(weigh(mix))
ends=[(t,t+len(clips[name])/R) for t,name,*_ in plays]; most=max((sum(a<=t<b for a,b in ends),t) for t,_ in ends)
print(f'\nmix: peak {db(abs(mix[top])):.1f} dB at {top/R:.2f} s, loudest {max(whole):.1f}, most voices at once {most[0]} at {most[1]:.2f} s, dropped by the gap: {log or "none"}')
quiet=levels(weigh(bus['taps'][int(4.5*R):int(5.7*R)])); print(f'ten taps a second: loudest {max(quiet):.1f}')
for c,e in clears:
    span=range(int(c/.005),int((c+.55)/.005)); a,b=max(L['clear'][i] for i in span),max(L['taps'][i] for i in span)
    print(f'clear at {c:5.2f} x{e}: {a:.1f}, picks and landings meanwhile {b:.1f}, over them by {a-b:.1f}')
    if a-b<6: bad.append(f'clear at {c:.2f} is not on top')
worst=[0]*(3*R) # everything that one clear can set off
for name,at in(('Clear',0),('Express6',.17),('GoldClear',.17),('SealBreak',.25),('StringSnap',.25),('Pair1',.1),('Pick2',.17)):
    for i,x in enumerate(clips[name]): worst[int(at*R)+i]+=x
worst=db(max(map(abs,worst))); print(f'gold clear at x6 that breaks a seal: peak {worst:.1f} dB')
if worst>-.5: bad.append('the worst moment clips')
print('seconds, loudest each:',*(round(max(whole[i:i+200])) for i in range(0,len(whole),200)))
if db(max(map(abs,mix)))>-1: bad.append('mix too loud')
with wave.open(sys.argv[2]+'/mix.wav','wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(array.array('h',(round(32767*max(-1,min(1,x))) for x in mix)).tobytes())
print('\nPROBLEMS: '+'; '.join(bad) if bad else '\nall checks pass'); sys.exit(bool(bad))
