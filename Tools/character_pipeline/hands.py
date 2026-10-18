import sys, os, json, math; sys.path.insert(0,os.path.dirname(__file__)); from png import *
B=sys.argv[1]; out=sys.argv[2]
SKIN={(0xfb,0xe0,0xc8),(0xf2,0xb9,0x94),(0xd9,0x8b,0x6c),(0xa8,0x5a,0x4a),(0xc9,0x73,0x4f)}
CLOTH={(0x8a,0x6a,0x4c),(0x6b,0x4e,0x36),(0x4b,0x36,0x26),(0x33,0x24,0x1b)}
dirs=['south','south-west','west','north-west','north']
anims=['idle','run','attack','block','bash']
# Doğu yönlerinin batı koordinatındaki kaynakları (variants/body_<anim>_<yön>~m_<i>.png) da ölçülür: '<anim>/<yön>~m/<i>'.
VARIANTS=os.path.join(os.path.dirname(os.path.abspath(__file__)),'variants')
def frames():
    for a in anims:
        for d in dirs:
            for i in range(4):
                yield a, d, i, f'{B}/body_{a}_{d}_{i}.png'
                v=f'{VARIANTS}/body_{a}_{d}~m_{i}.png'
                if os.path.exists(v): yield a, d+'~m', i, v
res={}
for a,d,i,path in frames():
            w,h,px=read_png(path)
            op=[(x,y) for y in range(h) for x in range(w) if px[y][x][3]>0]
            top=min(y for x,y in op)
            cl=[(x,y) for (x,y) in op if px[y][x][:3] in CLOTH]
            cx=sum(x for x,y in cl)/len(cl); cy=sum(y for x,y in cl)/len(cl)
            skin={(x,y) for (x,y) in op if px[y][x][:3] in SKIN}
            # bileşenler
            seen=set(); comps=[]
            for p in sorted(skin,key=lambda q:(q[1],q[0])):
                if p in seen: continue
                st=[p]; seen.add(p); c=[]
                while st:
                    x,y=st.pop(); c.append((x,y))
                    for dx in (-1,0,1):
                        for dy in (-1,0,1):
                            q=(x+dx,y+dy)
                            if q in skin and q not in seen: seen.add(q); st.append(q)
                comps.append(c)
            headc=max(comps,key=lambda c:(min(y for x,y in c)==top, len(c)))
            chin=top+28
            arms=[]
            for c in comps:
                if c is headc:
                    c=[(x,y) for x,y in c if y>chin]   # kafayla birleşmiş kolun çene altı kısmı
                if len(c)<12 or max(y for x,y in c)<top+30: continue   # boyun/kulak gibi küçük parçalar
                # el: gövde merkezinden en uzak nokta
                hx,hy=max(c,key=lambda q:(q[0]-cx)**2+(q[1]-cy)**2)
                # elin etrafındaki ortalama (fistin merkezi): 3 px içindekiler
                near=[q for q in c if abs(q[0]-hx)<=3 and abs(q[1]-hy)<=3]
                mx=sum(q[0] for q in near)/len(near); my=sum(q[1] for q in near)/len(near)
                arms.append({'x':round(mx,1),'y':round(my,1),'n':len(c)})
            res[f'{a}/{d}/{i}']={'center':[round(cx,1),round(cy,1)],'top':top,'hands':arms}
json.dump(res,open(out,'w'),indent=0)
print(len(res))
