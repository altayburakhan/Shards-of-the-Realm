# PixelLab VFX "game pack" klibini tek tek karelere ayirir.
# Her kare, efektin capa noktasi (ayaklar) tam ortada olacak sekilde ayni boyutta tuvale yazilir;
# klibin start_frame'inden onceki kareler bos yazilir, boylece ayni efektin klipleri (behind/front) esit uzunlukta olur.
# Kullanim: python3 export_vfx.py <acilmis_zip_klasoru> <klip_adi> <cikis_klasoru> <ad_oneki>
# Ornek:    python3 export_vfx.py /tmp/slam behind ../../Assets/_Project/Art/Characters/Enemies/MadSoldier/Effects slamfx_behind
import json, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png


def main():
    pack, clip_name, out_dir, prefix = sys.argv[1:5]
    manifest = json.load(open(os.path.join(pack, 'manifest.json')))
    clip = next(c for c in manifest['clips'] if c['name'] == clip_name)
    total = manifest['frames']
    fw, fh = clip['frame']['w'], clip['frame']['h']
    ox, oy = clip['offset']['x'], clip['offset']['y']
    # Capa ortada: tuval her yone klibin en uzak kenari kadar uzanir.
    half_w = max(-ox, ox + fw)
    half_h = max(-oy, oy + fh)
    cw, ch = half_w * 2, half_h * 2

    frames = []
    for sheet in clip['sheets']:
        w, h, px = read_png(os.path.join(pack, sheet['file']))
        for i in range(sheet['frames']):
            col, row = i % sheet['columns'], i // sheet['columns']
            frames.append([r[col * fw:(col + 1) * fw] for r in px[row * fh:(row + 1) * fh]])

    os.makedirs(out_dir, exist_ok=True)
    clear = (0, 0, 0, 0)
    for index in range(total):
        canvas = [[clear] * cw for _ in range(ch)]
        source = index - clip['start_frame']
        if 0 <= source < len(frames):
            for y, row in enumerate(frames[source]):
                for x, p in enumerate(row):
                    if p[3] > 0:
                        canvas[half_h + oy + y][half_w + ox + x] = p
        write_png(os.path.join(out_dir, f'{prefix}_{index}.png'), cw, ch, canvas)
    print(f'{total} kare, {cw}x{ch} -> {out_dir}/{prefix}_*.png')


if __name__ == '__main__':
    main()
