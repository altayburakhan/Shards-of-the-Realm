# Yosunlu Tapinak seti (SHA-273): zindan setinin araclariyla (dungeon_tiles, dungeon_rock, dungeon_pit, wall_torch) ayni
# karo parcalari, tapinagin kaynak ve renkleriyle:
#   zemin        : temple_floor.py (kesme tas levhalar, oyma isaretler, yosun)
#   duvar yuzu   : source/temple/wall/w0..w13.png, zindan yuzlerinin PixelLab (edit_image_pro_flash) ile tapinaga
#                  cevrilmisi: w0-w1 duz, w2-w3 kok surmus catlak, w4-w5 yosun ve sarmasik, w6-w7 yilan oymasi,
#                  w8-w9 gozleri parlayan yilan totemi, w10-w11 koklerin yardigi cokuntu, w12-w13 sarkan yosun ve kok.
#   kaya         : dungeon_rock, yesile calan koyu tas
#   cukur        : dungeon_pit, tapinak taslariyla
#   isik         : wall_torch, alev yerine soluk yesil ruh atesi
#   susler       : source/temple/props
# Kullanim: python3 temple_tiles.py <cikti klasoru>
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', 'character_pipeline'))
sys.path.insert(0, HERE)
from png import write_png
import dungeon_tiles, dungeon_rock, dungeon_pit, wall_torch, temple_floor

dungeon_tiles.SRC = os.path.join(HERE, 'source', 'temple')
dungeon_tiles.FACE_COUNT = 14
dungeon_tiles.FLOOR = temple_floor
# Kenar cizgisi yesile calan acik tas: duvarin zemine bakan kenari karanlikta da secilsin.
dungeon_tiles.RIM = (128, 146, 120, 255)
dungeon_tiles.RIM_INNER = (66, 80, 62, 255)
dungeon_tiles.RIM_DARK = (10, 14, 10, 255)
dungeon_tiles.PEBBLE = (70, 82, 64, 255)

dungeon_rock.ROCKS = [(30, 36, 30), (33, 39, 32), (28, 33, 29), (32, 38, 34)]
dungeon_rock.CREVICE_COLOR = (10, 13, 10)

dungeon_pit.STONES = temple_floor.STONES
dungeon_pit.MORTAR_COLOR = temple_floor.MORTAR
dungeon_pit.MOSS = temple_floor.MOSS
dungeon_pit.LIP = (118, 132, 110)
dungeon_pit.VOID = (5, 8, 6)

# Ruh atesi: koyu yesilden neredeyse beyaz acik yesile.
wall_torch.FLAME = [(24, 84, 40, 255), (46, 150, 70, 255), (96, 208, 110, 255), (170, 244, 170, 255), (232, 255, 228, 255)]


def main(out):
    dungeon_tiles.main(out)
    write_png(os.path.join(out, 'pit.png'), *dungeon_pit.build(7))
    wall_torch.main(out)


if __name__ == '__main__':
    main(sys.argv[1])
