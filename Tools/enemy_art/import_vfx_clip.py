# PixelLab VFX oyun paketinden (--game-pack: manifest.json + sayfalar) bir klibi karelere ayırır.
# Her kare, verilen çapa noktası (efektin tuvalindeki x, y: ör. kılıcın çıktığı yer, işaretin ortası) tam ortada
# olacak şekilde aynı boyutta tuvale yazılır; Unity'de pivot ortada kalır, efekt çapadan döndürülür.
# Kullanım: python3 import_vfx_clip.py <paket_klasörü> <klip> <çapa_x> <çapa_y> <çıkış_klasörü> <önek>
# Örnek:    python3 import_vfx_clip.py /tmp/echo/pack whole 68 87 Assets/.../CursedKnight/Effects echo_slash
import json, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'character_pipeline'))
from png import read_png, write_png


def main():
    pack, clip_name, ax, ay, out, prefix = sys.argv[1:7]
    ax, ay = int(ax), int(ay)
    manifest = json.load(open(os.path.join(pack, 'manifest.json')))
    clip = next(c for c in manifest['clips'] if c['name'] == clip_name)
    anchor = manifest['anchor']
    fw, fh = clip['frame']['w'], clip['frame']['h']
    # Klibin karesinin sol üstü efekt tuvalinde: çapa + offset.
    left0 = anchor['x'] + clip['offset']['x']
    top0 = anchor['y'] + clip['offset']['y']
    px_x, px_y = ax - left0, ay - top0
    half_w = max(px_x, fw - px_x)
    half_h = max(px_y, fh - px_y)
    clear = (0, 0, 0, 0)
    os.makedirs(out, exist_ok=True)
    index = 0
    for sheet in clip['sheets']:
        _, _, px = read_png(os.path.join(pack, sheet['file']))
        for i in range(sheet['frames']):
            col, row = i % sheet['columns'], i // sheet['columns']
            sx, sy = col * fw, row * fh
            rows = [[clear] * (half_w * 2) for _ in range(half_h * 2)]
            ox, oy = half_w - px_x, half_h - px_y
            for y in range(fh):
                rows[oy + y][ox:ox + fw] = px[sy + y][sx:sx + fw]
            write_png(os.path.join(out, f'{prefix}_{index}.png'), half_w * 2, half_h * 2, rows)
            index += 1
    print(prefix, index, 'kare', half_w * 2, 'x', half_h * 2, 'fps', manifest['fps'])


if __name__ == '__main__':
    main()
