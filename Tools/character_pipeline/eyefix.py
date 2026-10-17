import sys; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
# Kafa bölgesindeki gri göz bebeğini paletin mavi göz tonlarına taşır (göz rengi kıyafet/tokadan ayrı boyanabilsin).
# Ayrıca paletin dışına kaymış pikselleri en yakın palet rengine çeker.
PALETTE=["#1a1220","#3b2a2f","#fbe0c8","#f2b994","#d98b6c","#a85a4a","#f4f1ea","#5b8fd1","#2f4f86",
         "#8a6a4c","#6b4e36","#4b3626","#33241b","#a7adb8","#5f6573","#c9734f"]
P=[tuple(int(c[i:i+2],16) for i in (1,3,5)) for c in PALETTE]
EYE={P[13]:P[7], P[14]:P[8]}
def nearest(c): return min(P,key=lambda p:sum((a-b)**2 for a,b in zip(p,c)))
for f in sys.argv[1:]:
    w,h,px=read_png(f)
    ys=[y for y in range(h) for x in range(w) if px[y][x][3]>0]
    top,bot=min(ys),max(ys); head_end=top+0.45*(bot-top)
    snapped=eyes=0
    for y in range(h):
        for x in range(w):
            r,g,b,a=px[y][x]
            if a==0: continue
            c=(r,g,b)
            if c not in P: c=nearest(c); snapped+=1
            px[y][x]=c+(255,)
    # göz çapaları: kafadaki göz akı ve gri bebek pikselleri
    anchors=[(x,y) for y in range(h) for x in range(w) if y<head_end and px[y][x][3]>0 and px[y][x][:3] in (P[6],P[13],P[14])]
    near=set()
    for ax,ay in anchors:
        # kaşlar gözün üstünde kalır: yukarı 1, aşağı 3, yana 2 piksel
        for dy in range(-1,4):
            for dx in range(-2,3): near.add((ax+dx,ay+dy))
    LIGHT,DARK=P[7],P[8]
    REMAP={P[13]:LIGHT,P[14]:DARK,P[9]:LIGHT,P[10]:LIGHT,P[11]:DARK,P[12]:DARK}
    # Gri bebekten başlayıp yalnızca ona bitişik kahverengi piksellere yayıl (pencere içinde); yanak noktaları ayrı kalır.
    seeds=list(anchors)
    eye=set(seeds); stack=list(seeds)
    while stack:
        x,y=stack.pop()
        for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)):
            q=(x+dx,y+dy)
            if q in eye or q not in near: continue
            qx,qy=q
            if 0<=qx<w and 0<=qy<h and qy<head_end and px[qy][qx][3]>0 and px[qy][qx][:3] in REMAP:
                eye.add(q); stack.append(q)
    for (x,y) in eye:
        if px[y][x][:3] in REMAP:
            px[y][x]=REMAP[px[y][x][:3]]+(255,); eyes+=1
    write_png(f,w,h,px)
    print(f.split('/')[-1],'eyes',eyes,'snapped',snapped)
