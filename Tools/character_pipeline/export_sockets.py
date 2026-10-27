import sys, json; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
# Gövde karelerinin soketlerini (bekleme, koşu, saldırı, kalkan, kalkan vuruşu) 8 yöne genişletir ve koşarken
# saldırı/kalkan karelerini ekler. Doğu yönleri batı yönlerinin '~m' soketlerinin aynasıdır (sockets.py: aynalama eli
# değiştirir, ~m öbür elle kurulur; kareleri variants/ klasöründe ya da ortak bekleme/koşu kareleridir).
# Yukarı ve aşağıda kılıç ve kalkan yer değiştirsin diye o yönlerin gövde kareleri oyunda aynalanır (mirror):
# soketler de aynalanmış görüntüye göre yazılır. İstisna: yukarı bakan blok aynalanmaz; aynalanınca kalkan kalkan kol
# kılıç tarafına geçiyordu. Kalkan kaldırılan elde, karakterin önünde (kameradan uzakta, gövdenin arkasında çizilir);
# kılıç kalkanın sağında, başın yanından yukarı çıkar (iki el birlikte önde). İlk karede kalkan henüz kalkmadığı için
# kılıç bekleme duruşundaki yerindedir.
SOCK=json.load(open(sys.argv[1])); B=sys.argv[2]; out=sys.argv[3]
VIEW={'south':0,'south-west':1,'west':2,'north-west':3,'north':4}
MIRROR={'south-east':'south-west','east':'west','north-east':'north-west'}
FLIP_BODY={'south','north'}
NORTH_BLOCK_SWORD=(32,8,70)   # yukarı blokta kılıcın kalkana göre yeri (piksel) ve açısı: başın sağından yukarı çıkar
NO_FLIP={('block','north')}   # (üst gövde animasyonu, yön): aynalanmaz
W=84
VARIANTS=__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)),'variants')
def top(name):
    path=f'{VARIANTS}/{name}.png' if '~m' in name else f'{B}/{name}.png'
    w,h,px=read_png(path); return min(y for y in range(h) for x in range(w) if px[y][x][3]>0)
def base(d): return d.split('~')[0]
def entry(s, d_src, mirror, dy=0, anim=None):
    wx,wy=s['w']; sx,sy=s['s']; a=s['a']
    body=d_src in FLIP_BODY and (anim,d_src) not in NO_FLIP
    if mirror or body: wx=W-1-wx; sx=W-1-sx; a=180-a
    a=((a+180)%360)-180
    return {'wx':round(wx,1),'wy':wy+dy,'wa':round(a,1),'wf':s['wf'],'wv':s.get('wv',True),
            'sx':round(sx,1),'sy':sy+dy,'sf':s['sf'],'view':VIEW[s.get('view',base(d_src))],'flip':mirror or body,'mirror':body}
frames=[]
alld=['south','south-west','west','north-west','north','south-east','east','north-east']
for d in alld:
    mirror=d in MIRROR; src=MIRROR[d]+'~m' if mirror else d
    for a in ['idle','run','attack','block','bash']:
        for i in range(4):
            e=entry(SOCK[f'{a}/{src}/{i}'],src,mirror,anim=a); e['sprite']=f'body_{a}_{d}_{i}'; frames.append(e)
    for upper,prefix in (('attack','runattack'),('block','runblock')):
        for a in range(4):
            ta=top(f'body_{upper}_{src}_{a}')
            for r in range(4):
                tr=top(f'body_run_{base(src)}_{r}')
                e=entry(SOCK[f'{upper}/{src}/{a}'],src,mirror,dy=tr-ta,anim=upper); e['sprite']=f'body_{prefix}_{d}_{a}_{r}'; frames.append(e)
# yukarı blok: kalkan kaldırılan elde gövdenin arkasında, kılıç kalkanın hemen sağında
by={f['sprite']:f for f in frames}
for i in range(4):
    idle=by[f'body_idle_north_{i}']
    for name in [f'body_block_north_{i}']+[f'body_runblock_north_{i}_{r}' for r in range(4)]:
        e=by[name]
        if i==0:
            lift=e['sy']-by['body_block_north_0']['sy']     # koşarken zıplama
            e['wx'],e['wy'],e['wa'],e['wf']=idle['wx'],round(idle['wy']+lift,1),idle['wa'],idle['wf']
        else:
            dx,dy,ang=NORTH_BLOCK_SWORD
            e['wx'],e['wy'],e['wa'],e['wf']=round(e['sx']+dx,1),round(e['sy']+dy,1),ang,False
        e['wv']=True
        e['sf']=False
# sol-aşağı vuruş: kalkan duruşunda kalkan ekranın solunda (öndeki kolda) kalkık; vuruş çiziminde kalkan eli ekranın
# sağında kalıyordu ve vuruş başlarken kalkan öbür yana sıçrıyordu. Kalkan duruşunun son karesindeki yerinden nişan
# yönüne (sol-aşağı) itilir; kılıç kalkanın arkasında (kalkan duruşundaki gibi).
SW_BASH_PUSH=[(0,0),(-1,1),(-3,3),(-1,1)]
held=by['body_block_south-west_3']
for i,(dx,dy) in enumerate(SW_BASH_PUSH):
    e=by[f'body_bash_south-west_{i}']
    e['sx'],e['sy']=round(held['sx']+dx,1),round(held['sy']+dy,1)
    e['sf'],e['view'],e['flip']=held['sf'],held['view'],held['flip']
    e['wf']=False
json.dump({'frameCenter':42,'frames':frames},open(out,'w'),indent=1)
print(len(frames))
