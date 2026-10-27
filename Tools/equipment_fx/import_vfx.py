# PixelLab VFX dışa aktarımını (spritesheet .png + .json) eşya efekti karelerine ayırır.
# Her kare, efektin çapası (origin: dalganın çıktığı yer, köklerin ayak hizası) tam ortada olacak şekilde
# aynı boyutta tuvale yazılır; Unity'de pivot ortada kalır ve efekt çapadan döndürülür.
# Kullanım: python3 import_vfx.py <indirme_klasörü> <dosya_adı> <çıkış_klasörü> <önek>
# Örnek:    python3 import_vfx.py /tmp/vine sarmasik-kamcisi Assets/_Project/Art/Characters/Effects/VineLash vinelash
import json, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import read_png, write_png


def main():
    src, name, out, prefix = sys.argv[1:5]
    meta = json.load(open(os.path.join(src, name + '.json')))
    _, _, px = read_png(os.path.join(src, name + '.png'))
    os.makedirs(out, exist_ok=True)
    clear = (0, 0, 0, 0)
    for i, f in enumerate(meta['frames']):
        r = f['frame']
        ox = round(f['pivot']['x'] * r['w'])
        oy = round(f['pivot']['y'] * r['h'])
        half_w, half_h = max(ox, r['w'] - ox), max(oy, r['h'] - oy)
        left, top = half_w - ox, half_h - oy
        rows = [[clear] * (half_w * 2) for _ in range(half_h * 2)]
        for y in range(r['h']):
            rows[top + y][left:left + r['w']] = px[r['y'] + y][r['x']:r['x'] + r['w']]
        write_png(os.path.join(out, f'{prefix}_{i}.png'), half_w * 2, half_h * 2, rows)
    print(prefix, len(meta['frames']), 'kare', half_w * 2, 'x', half_h * 2)


if __name__ == '__main__':
    main()
