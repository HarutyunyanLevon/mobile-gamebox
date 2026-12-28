# strip.py <folder of strips> <out.png> <moment>[:x0,y0,x1,y1][@ms,ms,...] ...   crop in parts of the screen
import sys,os
from PIL import Image,ImageDraw
src,out,*rows=sys.argv[1:]
lines=[]
for r in rows:
    r,_,at=r.partition('@'); name,_,crop=r.partition(':')
    files=sorted(os.listdir(f'{src}/{name}')); ms=[int(f[:-4]) for f in files]
    want=[int(a) for a in at.split(',')] if at else ms[::max(1,len(ms)//10)]
    c=[float(v) for v in crop.split(',')] if crop else [0,0,1,1]
    ims=[]
    for w in want:
        i=min(range(len(ms)),key=lambda k:abs(ms[k]-w)); im=Image.open(f'{src}/{name}/{files[i]}').convert('RGB'); W,H=im.size
        im=im.crop((int(c[0]*W),int(c[1]*H),int(c[2]*W),int(c[3]*H))); ImageDraw.Draw(im).rectangle((0,0,58,13),fill=(0,0,0)); ImageDraw.Draw(im).text((2,1),f'{ms[i]} ms',fill=(255,255,0)); ims.append(im)
    w=sum(i.width+3 for i in ims); S=Image.new('RGB',(w,ims[0].height+14),(30,30,30)); ImageDraw.Draw(S).text((3,1),name,fill=(255,255,255)); x=0
    for i in ims: S.paste(i,(x,14)); x+=i.width+3
    lines.append(S)
W=max(l.width for l in lines); O=Image.new('RGB',(W,sum(l.height for l in lines)),(30,30,30)); y=0
for l in lines: O.paste(l,(0,y)); y+=l.height
O.save(out); print(O.size)
