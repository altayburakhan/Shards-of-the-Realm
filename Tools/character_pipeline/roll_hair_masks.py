# Takla karelerinde saç çizilecek bölge (PixelLab inpaint maskesi): en büyük ten bölgesi (kafa) 4 piksel genişletilir;
# gözlerin çevresi ve yüz (önden bakışta göz hizasının altı, yandan bakışta yüzün önü) dışarıda kalır.
# 3 pikselden küçük mavi kümeler (kafadaki parıltı) göz sayılmaz.
# Kullanim: python3 roll_hair_masks.py <Body klasörü> <çıktı klasörü>
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from png import read_png, write_png

SKIN = [(0xfb, 0xe0, 0xc8), (0xf2, 0xb9, 0x94), (0xd9, 0x8b, 0x6c), (0xa8, 0x5a, 0x4a), (0xc9, 0x73, 0x4f)]
EYE = [(0x5b, 0x8f, 0xd1), (0x2f, 0x4f, 0x86)]
# Benzersiz takla kareleri (çaprazlar yan taklayı kullanır, doğu aynadır; kuzey 2'de kafa görünmez) ve yüzün görünüşü.
FRAMES = {('south', 0): 'front', ('south', 1): 'top', ('south', 2): 'top', ('south', 3): 'front',
          ('south-west', 0): 'side', ('south-west', 1): 'tilted', ('south-west', 2): 'top', ('south-west', 3): 'side',
          ('north', 0): 'back', ('north', 1): 'top', ('north', 3): 'back'}


def components(points):
    seen, comps = set(), []
    for p in points:
        if p in seen:
            continue
        stack, comp = [p], []
        seen.add(p)
        while stack:
            x, y = stack.pop()
            comp.append((x, y))
            for q in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
                if q in points and q not in seen:
                    seen.add(q)
                    stack.append(q)
        comps.append(comp)
    return comps


def mask_of(px, kind):
    h, w = len(px), len(px[0])
    skin = {(x, y) for y in range(h) for x in range(w) if px[y][x][3] and px[y][x][:3] in SKIN}
    head = max(components(skin), key=len)
    eye_px = {(x, y) for y in range(h) for x in range(w) if px[y][x][3] and px[y][x][:3] in EYE}
    eyes = [p for comp in components(eye_px) if len(comp) >= 3 for p in comp]
    m = set()
    for x, y in head:
        for dx in range(-4, 5):
            for dy in range(-4, 5):
                if 0 <= x + dx < w and 0 <= y + dy < h:
                    m.add((x + dx, y + dy))
    if eyes:
        ex0, ex1 = min(x for x, _ in eyes), max(x for x, _ in eyes)
        ey0 = min(y for _, y in eyes)
        for x, y in list(m):
            if any(abs(x - a) <= 5 and abs(y - b) <= 5 for a, b in eyes):
                m.discard((x, y))
            elif kind == 'front' and y >= ey0 - 3 and ex0 - 4 <= x <= ex1 + 4:
                m.discard((x, y))
            elif kind == 'side' and y >= ey0 - 3 and x <= ex1 + 3:
                m.discard((x, y))
    return m


def main():
    body, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    for (direction, frame), kind in FRAMES.items():
        w, h, px = read_png(f'{body}/body_roll_{direction}_{frame}.png')
        m = mask_of(px, kind)
        write_png(f'{out}/roll_{direction}_{frame}.png', w, h, px)
        write_png(f'{out}/mask_roll_{direction}_{frame}.png', w, h,
                  [[(255, 255, 255, 255) if (x, y) in m else (0, 0, 0, 255) for x in range(w)] for y in range(h)])
        print(direction, frame, kind, len(m))


if __name__ == '__main__':
    main()
