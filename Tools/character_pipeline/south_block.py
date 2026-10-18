import sys, json, os; sys.path.insert(0, os.path.dirname(__file__)); from png import *
import attack_skeleton
# Aşağı bakan kalkan kareleri PixelLab'de iskeletle üretildi (attack_skeleton.BLOCK): kılıç kolu bekleme duruşunda
# sabit, kalkan kolu göğsün önüne kalkar. Kılıç soketi bekleme karesinden, kalkan soketi iskeletin elinden gelir;
# koşarken kalkan soketleri de buna uyar. export_sockets.py'den sonra çalışır.
# Kullanım: south_block.py <Body klasörü> <body_sockets.json>
B, path = sys.argv[1], sys.argv[2]
W = 84
data = json.load(open(path))
by = {f['sprite']: f for f in data['frames']}
shield = attack_skeleton.block_sockets('south')
for i in range(4):
    idle, block = by[f'body_idle_south_{i}'], by[f'body_block_south_{i}']
    for k in ('wx', 'wy', 'wa', 'wf', 'wv', 'flip', 'mirror'):
        block[k] = idle[k]
    sx, sy = shield[i]['s']
    block['sx'] = round(W - 1 - sx if block.get('mirror') else sx, 1)     # gövde aynalanıyorsa el de aynalı
    block['sy'] = round(sy, 1)
    block['sf'] = shield[i]['sf']
    block['view'] = 0
def top(name):
    w, h, px = read_png(os.path.join(B, name + '.png'))
    return min(y for y in range(h) for x in range(w) if px[y][x][3] > 0)
for b in range(4):
    block = by[f'body_block_south_{b}']; tb = top(f'body_block_south_{b}')
    for r in range(4):
        dy = top(f'body_run_south_{r}') - tb
        moving = by.get(f'body_runblock_south_{b}_{r}')
        if moving is None:
            continue
        for k in ('wx', 'wa', 'wf', 'wv', 'sx', 'sf', 'view', 'flip', 'mirror'):
            moving[k] = block[k]
        moving['wy'] = block['wy'] + dy
        moving['sy'] = block['sy'] + dy
json.dump(data, open(path, 'w'), indent=1)
print('south block: 4')
