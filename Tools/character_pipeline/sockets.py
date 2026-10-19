import sys, json, math, os; sys.path.insert(0, os.path.dirname(__file__)); import attack_skeleton
# Soket kuralları (gövde kareleri için kılıç eli + kalkan eli).
# El kuralı: kılıç her yönde karakterin SAĞ, kalkan SOL elindedir. Batı tarafı yönlerde sağ el uzak taraftadır:
#   sol: kılıç gövdenin arkasında (uzak el), kalkan önde (yakın el); sol-aşağı: kılıç ekranın solunda, kalkan sağında;
#   sol-yukarı: kılıç ekranın sağında, kalkan solunda. Aşağı ve yukarı oyunda aynalanarak doğru ele gelir.
# Doğu yönleri batı karelerinin aynasıdır; aynalama eli değiştirdiği için doğu yönleri batı karesinde ÖBÜR elle kurulur:
#   '<yön>~m' anahtarları (sol~m -> sağ, sol-aşağı~m -> sağ-aşağı, sol-yukarı~m -> sağ-yukarı) export_sockets.py'de
#   aynalanır. Bekleme/koşu kareleri ortaktır (eller boş); saldırı, kalkan ve kalkan vuruşunun ~m kareleri ayrı
#   çizildi (variants/).
# - Bekleme/koşuda eller bekleme duruşundaki ele göre eşlenir (kılıç eli ile kalkan eli toplam uzaklığı en küçük olacak
#   biçimde); el görünmüyorsa bekleme konumu (zıplamayla kayarak) kullanılır. Gövdenin arkasındaki (uzak) el görünmez:
#   o eldeki parça gövdeye bağlıdır ve gövdenin arkasında çizilir.
# - Saldırı soketleri doğrudan iskeletten gelir (attack_skeleton.POSE).
# - Kalkanda kalkan, kalkan kola geçer: son karede en yüksek el, önceki karelerde sondan geriye o ele en yakın el.
#   Kılıç bekleme duruşundaki elinde kalır (çizimde o el görünüyorsa ona oturur).
# - Arkadan görünüşte (yukarı, sol-yukarı) parçalar kameradan uzaktadır: gövdenin arkasında çizilir.
# - Kalkan vuruşu (bash) iskeletten: kalkan çizimdeki kalkan elinde (sırtı dönükken başın yanından taşar), kılıç
#   bekleme duruşundaki elde.
# Elle ince ayar Unity'dedir: Player > EquipmentTuning (Data/Characters/EquipmentAdjustments.asset).
H=json.load(open(sys.argv[1])); out=sys.argv[2]
KEYS=['south','south-west','west','north-west','north','south-west~m','west~m','north-west~m']
BACKVIEW={'north','north-west'}
# Bekleme duruşunda kılıç hangi elde: 'left'/'right' = ekranın solundaki/sağındaki el; 'near' = görünen (yakın) el,
# 'far' = gövdenin arkasındaki (uzak) el. Kalkan öbür elde.
SWORD_HAND={'south':'right','north':'left','south-west':'left','south-west~m':'right',
            'west':'far','west~m':'near','north-west':'right','north-west~m':'left'}
# Bekleme/koşuda parça gövdenin önünde mi: (kılıç, kalkan)
FRONT={'south':(True,True),'north':(False,False),'south-west':(True,True),'south-west~m':(True,False),
       'west':(False,True),'west~m':(True,False),'north-west':(False,False),'north-west~m':(False,False)}
MISS=14   # el görünmüyor sayılmanın bedeli (piksel)
NEAR=10   # çizimdeki el, beklenen yere en çok bu kadar uzaksa kullanılır (piksel)
FAR_HAND=(5,-2)          # yandan uzak el (görünmez): yakın elin bu kadar arkası/üstü
FAR_SWING=0.8            # koşuda uzak el yakın elin tersine sallanır: yakın elin kaymasının bu katı kadar
SIDE_BLOCK_GRIP=(0,-3)   # sola bakan blokta kılıç eli: bekleme duruşundaki elin yeri + bu kayma
SIDE_BLOCK_ANGLE=120     # sola bakan blokta kılıç yukarı-öne, gövdenin arkasında (60°'lik duruşun dikey eksende aynası)
SIDE_SHIELD_VIEW='south' # yandan bakarken (bekleme, koşu, saldırı) kalkanın yüzü kameraya döner (ön görünüş)
# Kalkan kalkarken kılıç da kalkar (ilk karede bekleme yerinde): kabza gövdenin arkasında omuz hizasında, kılıç oradan
# yukarı çıkar. (kabza, açı), bekleme duruşu karesinde piksel.
RAISED_BLOCK_SWORD={'north-west':((56,44),75),'south-west':((30,42),105)}
res={}
def base(k): return k.split('~')[0]
def hk(a,k,i): return f'{a}/{base(k) if a in ("idle","run") else k}/{i}'   # bekleme/koşu kareleri ortak
def cands(key):
    v=H[key]; c=[(h['x'],h['y']) for h in v['hands']]
    cx,cy=v['center']
    return [p for p in c if not (abs(p[0]-cx)<6 and p[1]<cy-6)], v
def dist(a,b): return math.hypot(a[0]-b[0],a[1]-b[1])
def nearest(c,p,limit=NEAR):
    near=[q for q in c if dist(q,p)<=limit]
    return min(near,key=lambda q:dist(q,p)) if near else None
def match(c, rw, rs):
    # c adaylarından kılıç ve kalkan elini seçer; rs/rw None = o el görünmez (eşlenmez)
    best=None
    for w in (c+[None] if rw is not None else [None]):
        for s in (c+[None] if rs is not None else [None]):
            if w is not None and w==s: continue
            cost=((dist(w,rw) if w else MISS) if rw is not None else 0)+((dist(s,rs) if s else MISS) if rs is not None else 0)
            if best is None or cost<best[0]: best=(cost,w,s)
    return best[1], best[2]
def idle_angle(k, w, cx, w0):
    if base(k)=='west':
        # yandan: kılıç öne-aşağı; kol öne sallanınca uç öne kalkar, geriye gidince sarkar
        return -150+max(-15,min(15,(w[0]-w0[0])*2))
    return 90+(-28 if w[0]>cx else 28)                            # dik, dışa yatık (yüzün önünden geçmesin)
def entry(w,a,wf,wv,s,sf,view=None):
    e={'w':[round(w[0],1),round(w[1],1)],'a':round(((a+180)%360)-180,1),'wf':wf,'wv':wv,
       's':[round(s[0],1),round(s[1],1)],'sf':sf}
    if view: e['view']=view
    return e
for k in KEYS:
    c,v=cands(hk('idle',k,0)); c=sorted(c); idle_top=v['top']
    hand=SWORD_HAND[k]
    if hand in ('near','far'):
        near=c[0]; hidden=(near[0]+FAR_HAND[0],near[1]+FAR_HAND[1])
        weapon0,shield0=(near,hidden) if hand=='near' else (hidden,near)
    elif hand=='right': shield0,weapon0=c[0],c[-1]
    else: weapon0,shield0=c[0],c[-1]
    wvis=hand!='far'; svis=hand!='near'                          # uzak el görünmez: o parça gövdeyle kayar
    wf0,sf0=FRONT[k]
    # bekleme ve koşu
    for a in ('idle','run'):
        for i in range(4):
            c,v=cands(hk(a,k,i)); dy=v['top']-idle_top; cx=v['center'][0]
            rw=(weapon0[0],weapon0[1]+dy); rs=(shield0[0],shield0[1]+dy)
            w,s=match(c, rw if wvis else None, rs if svis else None)
            if a=='run' and not svis and w is not None:
                rs=(rs[0]-FAR_SWING*(w[0]-weapon0[0]),rs[1])   # kollar zıt sallanır (sağa koşarken kalkan)
            if a=='run' and not wvis and s is not None:
                rw=(rw[0]-FAR_SWING*(s[0]-shield0[0]),rw[1])   # sola koşarken kılıç
            w=w or rw; s=s or rs
            res[f'{a}/{k}/{i}']=entry(w,idle_angle(k,w,cx,weapon0),wf0,True,s,sf0,
                                      SIDE_SHIELD_VIEW if base(k)=='west' else None)
    # saldırı: iskeletten
    for i,e in enumerate(attack_skeleton.sockets(k)): res[f'attack/{k}/{i}']=e
    # kalkan: kalkan elinin izi son kareden geriye; kılıç bekleme duruşundaki elde
    if f'block/{k}/0' in H:
        block_shield=[None]*4
        for i in (3,2,1,0):
            c,v=cands(f'block/{k}/{i}')
            if not c: block_shield[i]=block_shield[i+1] if i<3 else shield0; continue
            block_shield[i]=min(c,key=lambda p:p[1]) if i==3 else min(c,key=lambda p:dist(p,block_shield[i+1]))
        # kalkanı kaldıran el başın arkasında kalıyorsa (sırtı dönük) kalkan iskeletteki sabit yerden başın yanına taşar
        peek=[e['s'] if e['peek'] else None for e in attack_skeleton.block_sockets(k)] if k in attack_skeleton.BLOCK else [None]*4
        for i in range(4):
            c,v=cands(f'block/{k}/{i}'); dy=v['top']-idle_top; cx=v['center'][0]
            s=tuple(peek[i]) if peek[i] else block_shield[i]; rest=[p for p in c if dist(p,s)>2]
            ref=(weapon0[0],weapon0[1]+dy)
            if k=='west':
                # sola bakış: kılıç uzak (sağ) elde, gövdenin arkasında yukarı-öne
                w=(2*cx-(weapon0[0]+SIDE_BLOCK_GRIP[0]),weapon0[1]+dy+SIDE_BLOCK_GRIP[1]); ang=SIDE_BLOCK_ANGLE; wf=False
            else:
                w=nearest(rest,ref) or ref; ang=idle_angle(k,w,cx,weapon0); wf=wf0
                if k in RAISED_BLOCK_SWORD and i>0:
                    (gx,gy),ang=RAISED_BLOCK_SWORD[k]; w=(gx,gy+dy); wf=False
            sf=base(k) not in BACKVIEW
            res[f'block/{k}/{i}']=entry(w,ang,wf,True,s,sf,base(k))
    # kalkan vuruşu: iskeletten; kalkan çizimdeki kalkan eline oturur
    if k in attack_skeleton.BASH:
        idle=res[f'idle/{k}/0']
        for i,e in enumerate(attack_skeleton.bash_sockets(k)):
            s=tuple(e['s'])
            if not e['peek'] and f'bash/{k}/{i}' in H:
                c,_=cands(f'bash/{k}/{i}'); s=nearest(c,s) or s     # çizimdeki el iskeletten birkaç piksel kayabilir
            res[f'bash/{k}/{i}']={'w':idle['w'],'a':idle['a'],'wf':idle['wf'],'wv':idle['wv'],
                                  's':[round(s[0],1),round(s[1],1)],'sf':e['sf'],'view':e['view']}
json.dump(res,open(out,'w'),indent=0)
print(len(res))
