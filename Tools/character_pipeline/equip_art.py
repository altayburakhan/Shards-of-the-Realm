import sys, os, math; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
C,ART=sys.argv[1],sys.argv[2]
# İsteğe bağlı: hangi adaylar hangi parça olsun, ör. weapon:8:frost_sword shield:9:frost_shield (yoksa ilk takım).
PICKS=[a.split(':') for a in sys.argv[3:]]
WEAPONS=[(int(i),n) for k,i,n in PICKS if k=='weapon'] if PICKS else [(0,'iron_sword'),(1,'gold_sword'),(2,'meteorite_sword')]
SHIELDS=[(int(i),n) for k,i,n in PICKS if k=='shield'] if PICKS else [(3,'iron_shield'),(4,'gold_shield'),(5,'meteorite_shield')]
def largest_part(px,w,h):
    # Adaydaki kopuk tek tük pikselleri at: yalnızca en büyük bitişik parça kalır.
    seen=set(); best=set()
    for y in range(h):
        for x in range(w):
            if px[y][x][3]==0 or (x,y) in seen: continue
            part={(x,y)}; stack=[(x,y)]; seen.add((x,y))
            while stack:
                cx,cy=stack.pop()
                for dx in (-1,0,1):
                    for dy in (-1,0,1):
                        q=(cx+dx,cy+dy)
                        if 0<=q[0]<w and 0<=q[1]<h and q not in seen and px[q[1]][q[0]][3]>0:
                            seen.add(q); part.add(q); stack.append(q)
            if len(part)>len(best): best=part
    return [[px[y][x] if (x,y) in best else (0,0,0,0) for x in range(w)] for y in range(h)]
def crop(px,w,h,pad=1):
    px=largest_part(px,w,h)
    ys=[y for y in range(h) for x in range(w) if px[y][x][3]>0]; xs=[x for y in range(h) for x in range(w) if px[y][x][3]>0]
    x0,x1,y0,y1=max(0,min(xs)-pad),min(w,max(xs)+1+pad),max(0,min(ys)-pad),min(h,max(ys)+1+pad)
    return [row[x0:x1] for row in px[y0:y1]],x1-x0,y1-y0
def grip(px,w,h):
    width=[sum(1 for x in range(w) if px[y][x][3]>0) for y in range(h)]
    lower=range(int(h*0.55),h)
    guard=max(lower,key=lambda y:width[y])                     # kabza koruması: alt kısmın en geniş satırı
    rows=[y for y in range(guard+1,h) if 0<width[y]<=width[guard]*0.6]
    gy=sum(rows[:max(1,len(rows)-2)])/max(1,len(rows[:max(1,len(rows)-2)])) if rows else guard+2
    gx=sum(x for x in range(w) if px[int(gy)][x][3]>0)/max(1,width[int(gy)])
    return round(gx,1),round(gy,1)
for i,name in WEAPONS:
    w,h,px=read_png(f'{C}/f_{i}.png'); px,w,h=crop(px,w,h)
    write_png(f'{ART}/Weapons/{name}.png',w,h,px)
    print(name,w,h,'grip',grip(px,w,h))
def scale_x(px,w,h,f):
    nw=max(3,int(round(w*f))); return [[px[y][min(w-1,int((x+0.5)*w/nw))] for x in range(nw)] for y in range(h)],nw
def darken(c,k): return (int(c[0]*k),int(c[1]*k),int(c[2]*k),c[3])
def outline_color(px,w,h):
    from collections import Counter
    dark=Counter(px[y][x] for y in range(h) for x in range(w) if px[y][x][3]>0 and sum(px[y][x][:3])<120)
    if dark: return dark.most_common(1)[0][0]
    # Koyu konturu olmayan (buz gibi açık) kalkan: en koyu rengi kontur say.
    return min((px[y][x] for y in range(h) for x in range(w) if px[y][x][3]>0), key=lambda c:sum(c[:3]))
def back(px,w,h):
    O=outline_color(px,w,h)
    ring=set()
    filled={(x,y) for y in range(h) for x in range(w) if px[y][x][3]>0}
    edge={(x,y) for (x,y) in filled if any((x+dx,y+dy) not in filled for dx,dy in ((1,0),(-1,0),(0,1),(0,-1)))}
    for (x,y) in filled:
        if min(abs(x-ex)+abs(y-ey) for (ex,ey) in edge)<=2: ring.add((x,y))
    inner=[px[y][x] for (x,y) in filled if (x,y) not in ring]
    avg=tuple(int(sum(c[k] for c in inner)/len(inner)) for k in range(3))+(255,)
    base=darken(avg,0.55); line=darken(avg,0.4)
    out=[[(0,0,0,0)]*w for _ in range(h)]
    for (x,y) in filled:
        if (x,y) in edge: out[y][x]=O
        elif (x,y) in ring: out[y][x]=darken(px[y][x],0.8)
        else: out[y][x]=line if x%3==0 else base
    cy=h//2; strap=(60,40,28,255)
    for x in range(w//4,w-w//4):
        if (x,cy) in filled and (x,cy) not in ring: out[cy][x]=strap
    return out
for i,name in SHIELDS:
    w,h,px=read_png(f'{C}/f_{i}.png'); px,w,h=crop(px,w,h,0)
    sw,sww=scale_x(px,w,h,0.72)
    side,sdw=scale_x(px,w,h,0.22)
    bk=back(px,w,h); bkd,bdw=scale_x(bk,w,h,0.72)
    views={'south':(px,w),'south-west':(sw,sww),'west':(side,sdw),'north-west':(bkd,bdw),'north':(bk,w)}
    for v,(img,iw) in views.items(): write_png(f'{ART}/Shields/{name}_{v}.png',iw,h,img)
    print(name,w,h)
