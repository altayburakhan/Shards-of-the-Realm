import sys, json; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
# Gövde karelerinin soketlerini 8 yöne genişletir (sağ = sol aynası) ve koşarken saldırı karelerini ekler.
SOCK=json.load(open(sys.argv[1])); B=sys.argv[2]; out=sys.argv[3]
VIEW={'south':0,'south-west':1,'west':2,'north-west':3,'north':4}
MIRROR={'south-east':'south-west','east':'west','north-east':'north-west'}
W=84
def top(name):
    w,h,px=read_png(f'{B}/{name}.png'); return min(y for y in range(h) for x in range(w) if px[y][x][3]>0)
def entry(s, d_src, mirror, dy=0):
    wx,wy=s['w']; sx,sy=s['s']; a=s['a']
    if mirror: wx=W-1-wx; sx=W-1-sx; a=180-a
    a=((a+180)%360)-180
    return {'wx':wx,'wy':wy+dy,'wa':round(a,1),'wf':s['wf'],'wv':s.get('wv',True),
            'sx':sx,'sy':sy+dy,'sf':s['sf'],'view':VIEW[d_src],'flip':mirror}
frames=[]
alld=['south','south-west','west','north-west','north','south-east','east','north-east']
for d in alld:
    src=MIRROR.get(d,d); mirror=d in MIRROR
    for a in ['idle','run','attack','block']:
        for i in range(4):
            e=entry(SOCK[f'{a}/{src}/{i}'],src,mirror); e['sprite']=f'body_{a}_{d}_{i}'; frames.append(e)
    for a in range(4):
        ta=top(f'body_attack_{src}_{a}')
        for r in range(4):
            tr=top(f'body_run_{src}_{r}')
            e=entry(SOCK[f'attack/{src}/{a}'],src,mirror,dy=tr-ta); e['sprite']=f'body_runattack_{d}_{a}_{r}'; frames.append(e)
json.dump({'frameCenter':42,'pixelsPerUnit':64,'frames':frames},open(out,'w'),indent=1)
print(len(frames))
