# Düşman karelerini Unity'ye aktarır: PixelLab kaynakları (5 yön: güney, güneybatı, batı, kuzeybatı, kuzey) ortalanarak
# tek tuval boyutuna genişletilir, doğu yönleri batı karelerinin aynasıdır.
#   kaynak: <src>/rotation_<yön>.png (bekleme, tek kare; <src>/idle_<yön>_<i>.png varsa onlar, ör. kanat çırpan yarasa),
#           <src>/<anim>_<yön>_<i>.png
#   hedef : <dst>/<ad>_<anim>_<yön>_<i>.png  (8 yön, Facing8.Names)
# Kullanim: python3 export_enemy.py <src> <dst> <ad> <tuval> <anim> [anim ...]
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

SOURCE_DIRECTIONS = ['south', 'south-west', 'west', 'north-west', 'north']
# Doğu yönleri: hangi batı yönünün aynası.
MIRRORS = {'south-east': 'south-west', 'east': 'west', 'north-east': 'north-west'}

def pad(img, size):
    w, h, px = img
    if w > size or h > size:
        raise ValueError(f'{w}x{h} kare {size} tuvale sığmaz')
    ox, oy = (size - w) // 2, (size - h) // 2
    out = [[(0, 0, 0, 0)] * size for _ in range(size)]
    for y in range(h):
        out[oy + y][ox:ox + w] = px[y]
    return size, size, out

def mirror(img):
    w, h, px = img
    return w, h, [list(reversed(row)) for row in px]

def frames(src, anim, direction):
    if anim == 'idle' and not os.path.exists(os.path.join(src, f'idle_{direction}_0.png')):
        return [read_png(os.path.join(src, f'rotation_{direction}.png'))]
    result = []
    while os.path.exists(path := os.path.join(src, f'{anim}_{direction}_{len(result)}.png')):
        result.append(read_png(path))
    if not result:
        raise FileNotFoundError(f'{src}: {anim}_{direction}_0.png yok')
    return result

def export(src, dst, name, size, anims):
    os.makedirs(dst, exist_ok=True)
    count = 0
    for anim in anims:
        for direction in SOURCE_DIRECTIONS:
            padded = [pad(f, size) for f in frames(src, anim, direction)]
            targets = [(direction, padded)]
            for east, west in MIRRORS.items():
                if west == direction:
                    targets.append((east, [mirror(f) for f in padded]))
            for target, images in targets:
                for i, img in enumerate(images):
                    write_png(os.path.join(dst, f'{name}_{anim}_{target}_{i}.png'), *img)
                    count += 1
    return count

if __name__ == '__main__':
    src, dst, name, size = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])
    print(export(src, dst, name, size, sys.argv[5:]), 'kare yazildi')
