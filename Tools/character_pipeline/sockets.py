import sys, json, math, os; sys.path.insert(0, os.path.dirname(__file__)); import attack_skeleton
# Soket kuralları (gövde kareleri için silah eli + kalkan eli):
# - Silah eli = saldırı animasyonunda savrulan kol; bekleme/koşuda da kılıç o elde (saldırıya geçerken el değiştirmez).
# - Kalkan eli = öbür el. Kalkan animasyonunda kalkan, kalkan kola geçer: son karede en yüksek el, önceki karelerde
#   sondan geriye o ele en yakın el (kol kalkarken kalkan elden kopmaz); kılıç öbür ele iner.
# - Arkadan görünüşte (kuzey, kuzey-batı) öne uzatılan kalkan kameradan uzaktadır: gövdenin arkasında çizilir, kol üstünden geçer.
# - Saldırı (aşağı, sol, yukarı): PixelLab'de iskeletle üretildi; soketler doğrudan iskeletten gelir (attack_skeleton.py).
# - Çapraz yönlerin eski saldırısında eller kareden kareye en yakın komşuyla izlenir; kalkan eli görünmüyorsa kalkan
#   bekleme konumuna (gövdenin yanına) döner.
# - Bekleme/koşuda eller bekleme duruşundaki ele göre eşlenir (kılıç eli ile kalkan eli toplam uzaklığı en küçük olacak
#   biçimde); el görünmüyorsa bekleme konumu (zıplamayla kayarak) kullanılır. Böylece sallanan kollar elleri karıştırmaz.
# - Yandan görünüşte kalkan gövdenin arkasındadır: sallanan kılıç eline değil gövdeye bağlıdır.
# - Saldırıda kılıç bakış yönünün +70°'sinden -70°'sine yay çizer; yukarı bakarken gövdenin arkasında çizilir.
H=json.load(open(sys.argv[1])); out=sys.argv[2]
dirs=['south','south-west','west','north-west','north']
FACING={'south':-90,'south-west':-135,'west':180,'north-west':135,'north':90}
WEAPON_SIDE={'south':'right','south-west':'left','west':'front','north-west':'left','north':'left'}
BACKVIEW={'north','north-west'}
res={}
def cands(k):
    v=H[k]; c=[(h['x'],h['y']) for h in v['hands']]
    cx,cy=v['center']
    return [p for p in c if not (abs(p[0]-cx)<6 and p[1]<cy-6)], v
def dist(a,b): return math.hypot(a[0]-b[0],a[1]-b[1])
MISS=14   # el görünmüyor sayılmanın bedeli (piksel)
SIDE_BLOCK_GRIP=(0,-3)   # yandan blokta kılıç eli: bekleme duruşundaki elin yeri + bu kayma (el gövdenin arkasında)
SIDE_BLOCK_ANGLE=-35     # yandan blokta kılıç sırta doğru aşağı iner (elde, gövdenin arkasında)
def match(c, rw, rs):
    # c adaylarından kılıç ve kalkan elini seçer; None = görünmüyor (referans kullanılır)
    best=None
    for w in c+[None]:
        for s in (c+[None] if rs is not None else [None]):
            if w is not None and w==s: continue
            cost=(dist(w,rw) if w else MISS)+((dist(s,rs) if s else MISS) if rs is not None else 0)
            if best is None or cost<best[0]: best=(cost,w,s)
    return (best[1] or rw), (best[2] or rs)
for d in dirs:
    c,v=cands(f'idle/{d}/0'); c=sorted(c); idle_top=v['top']
    side=WEAPON_SIDE[d]
    if side=='front': weapon0=c[0]; shield0=(c[0][0]+5,c[0][1]-2)
    elif side=='right': shield0,weapon0=c[0],c[-1]
    else: weapon0,shield0=c[0],c[-1]
    # kalkan karelerinde kalkan elinin izi: son kareden geriye
    block_shield=[None]*4
    for i in (3,2,1,0):
        c,v=cands(f'block/{d}/{i}')
        if not c: block_shield[i]=block_shield[i+1] if i<3 else None; continue
        block_shield[i]=min(c,key=lambda p:p[1]) if i==3 else min(c,key=lambda p:dist(p,block_shield[i+1]))
    for a in ['idle','run','attack','block']:
        if a=='attack' and d in attack_skeleton.POSE:
            for i,e in enumerate(attack_skeleton.sockets(d)): res[f'attack/{d}/{i}']=e
            continue
        pw,ps=None,None
        for i in range(4):
            c,v=cands(f'{a}/{d}/{i}'); dy=v['top']-idle_top; cx=v['center'][0]
            if pw is None: pw=(weapon0[0],weapon0[1]+dy); ps=(shield0[0],shield0[1]+dy)
            visible=True
            if a=='block':
                if c:
                    s=block_shield[i]; rest=[p for p in c if dist(p,s)>2]
                    w=min(rest,key=lambda p:dist(p,pw)) if rest else ((s[0]+5,s[1]+12) if d=='west' else pw)
                    visible=bool(rest) or d=='west'      # silah eli gövdenin arkasında kaldıysa kılıç görünmez
                else: s,w=ps,pw
                if d=='west':     # yandan: kılıç eli gövdenin arkasında, bekleme duruşundaki yerinde; kılıç oradan sırta doğru iner
                    w=(weapon0[0]+SIDE_BLOCK_GRIP[0],weapon0[1]+dy+SIDE_BLOCK_GRIP[1])
            elif a in ('idle','run'):
                rw=(weapon0[0],weapon0[1]+dy); rs=(shield0[0],shield0[1]+dy)
                if d=='west':
                    w,_=match(c,rw,None); s=rs                                # kalkan gövdenin arkasında, gövdeyle kayar
                else: w,s=match(c,rw,rs)
            else:
                ws=sorted(c,key=lambda p:dist(p,pw)); w=ws[0] if ws else pw
                rest=[p for p in c if dist(p,w)>2]
                if d=='west': s=(w[0]+5,w[1]-2)                          # kalkan arkadaki gizli elde
                else:
                    s=min(rest,key=lambda p:dist(p,ps)) if rest else (shield0[0],shield0[1]+dy)
            if a=='attack':
                ang=FACING[d]+70-140*i/3
                wf=math.sin(math.radians(ang))<=0.35
            elif a=='block':
                # yandan: kılıç elde, sırta doğru aşağı; diğerlerinde yana-aşağı
                ang=SIDE_BLOCK_ANGLE if d=='west' else (-30 if w[0]>=cx else -150)
                wf=d not in BACKVIEW and d!='west'
            elif d=='west':
                # yandan: kılıç öne-aşağı (yüzün önünden geçmesin); kol öne sallanınca uç öne kalkar, geriye gidince sarkar
                ang=-150+max(-15,min(15,(w[0]-weapon0[0])*2))
                wf=True
            else:
                ang=90+(-28 if w[0]>cx else 28)                            # dik, dışa yatık (yüzün önünden geçmesin)
                wf=d not in BACKVIEW
            sf=d not in BACKVIEW and (a=='block' or d!='west')
            res[f'{a}/{d}/{i}']={'w':[round(w[0],1),round(w[1],1)],'a':round(((ang+180)%360)-180,1),'wf':wf,'wv':visible,
                                  's':[round(s[0],1),round(s[1],1)],'sf':sf}
            pw,ps=w,s
# kalkan karelerinde kılıç bir yönde bazen görünüp bazen kaybolmasın: biri gizliyse hepsi gizli
for d in dirs:
    keys=[f'block/{d}/{i}' for i in range(4)]
    if not all(res[k]['wv'] for k in keys):
        for k in keys: res[k]['wv']=False
json.dump(res,open(out,'w'),indent=0)
print(len(res))
