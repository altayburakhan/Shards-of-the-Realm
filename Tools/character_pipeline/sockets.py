import sys, json, math
# Soket kuralları (gövde kareleri için silah eli + kalkan eli):
# - Silah eli = saldırı animasyonunda savrulan kol; bekleme/koşuda da kılıç o elde (saldırıya geçerken el değiştirmez).
# - Kalkan eli = öbür el. Kalkan animasyonunda kalkan, kalkan kola (en yüksek el) geçer; kılıç öbür ele iner.
# - Eller kareden kareye en yakın komşuyla izlenir; bazı kareler elle düzeltilir (OVERRIDE).
# - Saldırıda kılıç bakış yönünün +70°'sinden -70°'sine yay çizer; yukarı bakarken gövdenin arkasında çizilir.
H=json.load(open(sys.argv[1])); out=sys.argv[2]
dirs=['south','south-west','west','north-west','north']
FACING={'south':-90,'south-west':-135,'west':180,'north-west':135,'north':90}
WEAPON_SIDE={'south':'right','south-west':'left','west':'front','north-west':'left','north':'left'}
BACKVIEW={'north','north-west'}
# yan görünüşte kol önce arkaya kurulur, sonra öne savrulur (en yakın komşu takibi bunu kaçırır)
OVERRIDE={'attack/west':[(60.4,48.9),(66.5,45.8),(15.7,38.8),(17.7,45.4)]}
res={}
def cands(k):
    v=H[k]; c=[(h['x'],h['y']) for h in v['hands']]
    cx,cy=v['center']
    return [p for p in c if not (abs(p[0]-cx)<6 and p[1]<cy-6)], v
def dist(a,b): return math.hypot(a[0]-b[0],a[1]-b[1])
for d in dirs:
    c,v=cands(f'idle/{d}/0'); c=sorted(c); idle_top=v['top']
    side=WEAPON_SIDE[d]
    if side=='front': weapon0=c[0]; shield0=(c[0][0]+5,c[0][1]-2)
    elif side=='right': shield0,weapon0=c[0],c[-1]
    else: weapon0,shield0=c[0],c[-1]
    for a in ['idle','run','attack','block']:
        pw,ps=None,None
        for i in range(4):
            c,v=cands(f'{a}/{d}/{i}'); dy=v['top']-idle_top; cx=v['center'][0]
            if pw is None: pw=(weapon0[0],weapon0[1]+dy); ps=(shield0[0],shield0[1]+dy)
            visible=True
            if a=='block':
                if c:
                    s=min(c,key=lambda p:p[1]); rest=[p for p in c if p!=s]
                    w=min(rest,key=lambda p:dist(p,pw)) if rest else ((s[0]+5,s[1]+12) if d=='west' else pw)
                    visible=bool(rest) or d=='west'      # silah eli gövdenin arkasında kaldıysa kılıç görünmez
                else: s,w=ps,pw
            else:
                key=f'{a}/{d}'
                if key in OVERRIDE: w=OVERRIDE[key][i]
                else:
                    ws=sorted(c,key=lambda p:dist(p,pw)); w=ws[0] if ws else pw
                rest=[p for p in c if dist(p,w)>2]
                if d=='west' and a!='attack': s=(w[0]+5,w[1]-2)          # kalkan arkadaki gizli elde
                elif d=='west': s=(v['center'][0]+6,v['center'][1]-2)     # saldırıda da gövdenin arkasında
                else: s=min(rest,key=lambda p:dist(p,ps)) if rest else ps
            if a=='attack':
                ang=FACING[d]+70-140*i/3
                wf=math.sin(math.radians(ang))<=0.35
            elif a=='block':
                ang=-40 if d=='west' else (-30 if w[0]>=cx else -150)     # kılıç yana-aşağı (ayak altına inmesin)
                wf=d not in BACKVIEW and d!='west'
            elif d=='west':
                ang=-150                                                   # yandan: kılıç öne-aşağı (yüzün önünden geçmesin)
                wf=True
            else:
                ang=90+(-28 if w[0]>cx else 28)                            # dik, dışa yatık (yüzün önünden geçmesin)
                wf=d not in BACKVIEW
            sf=(a=='block') or (d not in BACKVIEW and d!='west')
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
