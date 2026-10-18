import sys, json, os, shutil; sys.path.insert(0, os.path.dirname(__file__)); from png import *
# Aşağı bakan kalkan kareleri: PixelLab bu yönde iki kolu da göğse kaldırıyor (kılıç eli yer değiştiriyor).
# Gövde bekleme duruşunda kalır (kılıç eli sabit), kalkan 4 karede yandaki elden gövdenin önüne kayar ve
# göğüsten kalçaya kadar önü kapatır; koşarken kalkan soketleri de buna uyar. export_sockets.py'den sonra çalışır
# (gövde kareleri yeniden üretilirse koşarken kalkan karelerinden önce bir kez daha: kopyaladığı kareler onlara girer).
# Kullanım: south_block.py <Body klasörü> <body_sockets.json>
B, path = sys.argv[1], sys.argv[2]
FRONT = (39.0, 52.0)            # kalkanın merkezi: gövdenin önü, sol eli de örter
STEPS = [0.4, 0.75, 1.0, 1.0]   # kareden kareye kalkanın öne gelme oranı (son karede bekler)
data = json.load(open(path))
by = {f['sprite']: f for f in data['frames']}
for i, t in enumerate(STEPS):
    shutil.copyfile(os.path.join(B, f'body_idle_south_{i}.png'), os.path.join(B, f'body_block_south_{i}.png'))
    idle, block = by[f'body_idle_south_{i}'], by[f'body_block_south_{i}']
    for k in ('wx', 'wy', 'wa', 'wf', 'wv', 'view', 'flip', 'mirror'):
        block[k] = idle[k]
    front_x = 83 - FRONT[0] if idle.get('mirror') else FRONT[0]     # gövde aynalanıyorsa ön de aynalı
    block['sx'] = round(idle['sx'] + (front_x - idle['sx']) * t, 1)
    block['sy'] = round(idle['sy'] + (FRONT[1] - idle['sy']) * t, 1)
    block['sf'] = True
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
        for k in ('wx', 'wa', 'wf', 'wv', 'sx', 'sf', 'view', 'flip'):
            moving[k] = block[k]
        moving['wy'] = block['wy'] + dy
        moving['sy'] = block['sy'] + dy
json.dump(data, open(path, 'w'), indent=1)
print('south block: 4')
