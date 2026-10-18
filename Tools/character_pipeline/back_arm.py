import sys, os; sys.path.insert(0, os.path.dirname(__file__)); from png import *
# Sırtı dönük saldırılarda (yukarı, yukarı-sol) kol uzak tarafa savrulurken gövdenin ARKASINDA kalmalı; PixelLab kolu
# ense/sırt üstüne çizdi. Bekleme karesinde baş ve gövdenin kapladığı alan (kılıç kolu hariç) bekleme pikselleriyle
# örtülür: kol yalnızca gövdenin dışına taştığı yerde görünür. Gövde ve bacaklar saldırıda kıpırdamadığı için hizalıdır.
# Kullanım: back_arm.py <Body klasörü> <yön> <kare,kare,...> [aynası]   (ör. north-west 1,2,3 north-east)
B, d, frames = sys.argv[1], sys.argv[2], [int(i) for i in sys.argv[3].split(',')]
mirror = sys.argv[4] if len(sys.argv) > 4 else None
SKIN = {(0xfb,0xe0,0xc8),(0xf2,0xb9,0x94),(0xd9,0x8b,0x6c),(0xa8,0x5a,0x4a),(0xc9,0x73,0x4f)}
W = 84
_, _, idle = read_png(f'{B}/body_idle_{d}_0.png')
op = [(x, y) for y in range(W) for x in range(W) if idle[y][x][3] > 0]
top = min(y for x, y in op); cx = sum(x for x, y in op) / len(op)
# kılıç kolu: çene altında, gövdenin solundaki ten bileşeni (bekleme duruşunda kılıç ekranın solundaki elde)
skin = {(x, y) for (x, y) in op if idle[y][x][:3] in SKIN and y > top + 30 and x < cx}
arm, seen = set(), set()
for p in sorted(skin):
    if p in seen: continue
    comp, st = [], [p]; seen.add(p)
    while st:
        x, y = st.pop(); comp.append((x, y))
        for dx in (-1, 0, 1):
            for dy in (-1, 0, 1):
                q = (x + dx, y + dy)
                if q in skin and q not in seen: seen.add(q); st.append(q)
    if len(comp) >= 12: arm |= set(comp)
arm = {(x + dx, y + dy) for (x, y) in arm for dx in (-1, 0, 1) for dy in (-1, 0, 1)}   # kolun konturu da
mask = [(x, y) for (x, y) in op if (x, y) not in arm]
for i in frames:
    path = f'{B}/body_attack_{d}_{i}.png'
    w, h, px = read_png(path)
    for x, y in mask: px[y][x] = idle[y][x]
    write_png(path, w, h, px)
    if mirror: write_png(f'{B}/body_attack_{mirror}_{i}.png', w, h, [row[::-1] for row in px])
print(d, 'kol maskesi', len(arm), 'gövde', len(mask), 'kareler', frames)
