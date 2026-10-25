import sys, os; sys.path.insert(0,__import__('os').path.dirname(__file__)); from png import *
# Koşarken saldırı/kalkan: kemer üstü saldırıdan (ya da kalkandan), kemer altı (bacaklar) koşudan; üst gövde koşunun zıplamasıyla kayar.
# Kullanım: runattack_body.py <Body> <çıktı> <yönler,virgüllü> [attack|block]  -> body_runattack_* / body_runblock_*
# Yön '<yön>~m' ise üst gövde variants/ kaynağından, bacaklar o yönün koşusundan alınır; sonuç aynalanıp doğu yönünün
# adıyla yazılır (sol~m -> sağ, sol-aşağı~m -> sağ-aşağı, sol-yukarı~m -> sağ-yukarı).
B=sys.argv[1]; out=sys.argv[2]; dirs=sys.argv[3].split(',')
UPPER=sys.argv[4] if len(sys.argv)>4 else 'attack'
PREFIX={'attack':'runattack','block':'runblock'}[UPPER]
SKIN={(0xfb,0xe0,0xc8),(0xf2,0xb9,0x94),(0xd9,0x8b,0x6c),(0xa8,0x5a,0x4a),(0xc9,0x73,0x4f)}
OUT=(0x1a,0x12,0x20)
CUT=54; REST_TOP=13
# VARIANTS ortam değişkeni başka bir ~m klasörü verir (ör. zırhlı kareler için).
VARIANTS=os.environ.get('VARIANTS') or os.path.join(os.path.dirname(os.path.abspath(__file__)),'variants')
EAST={'west~m':'east','south-west~m':'south-east','north-west~m':'north-east'}
def load(a,d,i):
    if a=='run': d=d.split('~')[0]
    return read_png(f'{VARIANTS}/body_{a}_{d}_{i}.png' if '~m' in d else f'{B}/body_{a}_{d}_{i}.png')[2]
def top(px): return min(y for y in range(84) for x in range(84) if px[y][x][3]>0)
def near_skin(px,x,y):
    return any(0<=x+dx<84 and 0<=y+dy<84 and px[y+dy][x+dx][3]>0 and px[y+dy][x+dx][:3] in SKIN for dx in (-1,0,1) for dy in (-1,0,1))
os.makedirs(out,exist_ok=True)
for d in dirs:
    for a in range(4):
        att=load(UPPER,d,a); ta=top(att)
        for r in range(4):
            run=load('run',d,r); tr=top(run)
            dy=tr-ta; cut=CUT+(tr-REST_TOP)
            img=[[(0,0,0,0)]*84 for _ in range(84)]
            # alt: koşunun bacakları (ten ve ten konturu hariç: sallanan eller alta düşmesin)
            for y in range(cut,84):
                for x in range(84):
                    p=run[y][x]
                    if p[3]==0 or p[:3] in SKIN: continue
                    if p[:3]==OUT and near_skin(run,x,y) and not any(run[y+1][x+k][:3] not in SKIN and run[y+1][x+k][3]>0 and run[y+1][x+k][:3]!=OUT for k in (-1,0,1) if y+1<84 and 0<=x+k<84): continue
                    img[y][x]=p
            # üst: saldırının gövdesi (zıplamaya göre kaydırılmış); kemer altındaki saldırı elleri de
            for y in range(84):
                Y=y+dy
                if not 0<=Y<84: continue
                for x in range(84):
                    p=att[y][x]
                    if p[3]==0: continue
                    if Y<cut or p[:3] in SKIN or (p[:3]==OUT and near_skin(att,x,y)):
                        img[Y][x]=p
            # gövdeden kopuk küçük kırıntıları (koşu ellerinin kontur artıkları) sil
            seen=set()
            for sy in range(84):
                for sx in range(84):
                    if img[sy][sx][3]==0 or (sx,sy) in seen: continue
                    comp=[]; st=[(sx,sy)]; seen.add((sx,sy))
                    while st:
                        x,y=st.pop(); comp.append((x,y))
                        for ddx in (-1,0,1):
                            for ddy in (-1,0,1):
                                q=(x+ddx,y+ddy)
                                if 0<=q[0]<84 and 0<=q[1]<84 and q not in seen and img[q[1]][q[0]][3]>0: seen.add(q); st.append(q)
                    if len(comp)<10:
                        for x,y in comp: img[y][x]=(0,0,0,0)
            if d in EAST: write_png(f'{out}/body_{PREFIX}_{EAST[d]}_{a}_{r}.png',84,84,[row[::-1] for row in img])
            else: write_png(f'{out}/body_{PREFIX}_{d}_{a}_{r}.png',84,84,img)
print('ok')
