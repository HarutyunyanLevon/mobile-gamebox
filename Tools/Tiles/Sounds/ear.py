# Loudness as the ear weighs it. Used by sounds.py (sets the levels) and check.py (measures the files).
import math
R=44100
db=lambda x:20*math.log10(max(x,1e-7))

def weigh(v):
    """A-weighting: four high passes and two low passes, 0 dB at 1 kHz."""
    for f in(20.6,20.6,107.7,737.9):
        w=math.tan(math.pi*f/R); g,k=1/(1+w),(1-w)/(1+w); x0=y=0; o=[]
        for x in v: y=g*(x-x0)+k*y; x0=x; o.append(y)
        v=o
    for _ in range(2):
        w=math.tan(math.pi*12194/R); g,k=w/(1+w),(1-w)/(1+w); x0=y=0; o=[]
        for x in v: y=g*(x+x0)+k*y; x0=x; o.append(y)
        v=o
    return [x*1.2589 for x in v]

def levels(weighed,window=.125,hop=.005):
    """RMS in dB of each window. 125 ms is about how long the ear adds up, so a click of 20 ms counts for less than a tone."""
    n,h=int(window*R),int(hop*R); s=[0]
    for x in weighed+[0]*n: s.append(s[-1]+x*x)
    return [db(math.sqrt(max(0,s[i+n]-s[i])/n)) for i in range(0,len(weighed),h)]

loudness=lambda v:max(levels(weigh(v)))

for f,want in((100,-19.1),(1000,0),(4000,1)): # the values of the standard
    got=loudness([math.sin(2*math.pi*f*i/R) for i in range(R//2)])+3.01
    assert abs(got-want)<.5,f'A-weighting at {f} Hz: {got:.1f} instead of {want}'
