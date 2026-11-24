# Uretilen (Demirci) parcalarin gorseli: sablon cizim alt sinif rengine boyanir (SHA-98 ile ayni yontem).
# Ton alt sinifin tonuna cekilir, parlaklik korunur, doygunluk biraz artar; neredeyse gri pikseller (doygunluk < 0.05)
# dokunulmaz. Alt sinif tonlari: Dovuscu kizil, Sentinel celik mavisi, Elementci zumrut, Runbilimci mor.
# Kullanim: python3 crafted_recolor.py <sablon.png> <alt_sinif> <cikti.png>
import colorsys, os, sys
sys.path.insert(0, os.path.join(os.path.dirname(__file__), '..', 'character_pipeline'))
from png import read_png, write_png

HUES = {'fighter': 0.0, 'sentinel': 0.52, 'elementalist': 0.40, 'runesmith': 0.77}

def recolor(px, hue):
    out = []
    for row in px:
        line = []
        for r, g, b, a in row:
            if a == 0:
                line.append((r, g, b, a)); continue
            h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
            if s < 0.05:
                line.append((r, g, b, a)); continue
            s = min(1.0, s * 1.1 + 0.06)
            nr, ng, nb = colorsys.hsv_to_rgb(hue, s, v)
            line.append((round(nr * 255), round(ng * 255), round(nb * 255), a))
        out.append(line)
    return out

if __name__ == '__main__':
    src, sub, dst = sys.argv[1], sys.argv[2], sys.argv[3]
    w, h, px = read_png(src)
    write_png(dst, w, h, recolor(px, HUES[sub]))
