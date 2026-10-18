import sys, json
# Yeni saldırı (yatay yay, 4 kare) için PixelLab iskeletleri (animate_with_skeleton_v3).
# Koordinatlar 84x84 gövde karesinde piksel; PixelLab'e 0-1 oranı gider. Kılıç kolu bekleme duruşunda kılıcı tutan
# koldur (sword_arm: aşağı/sol/yukarı/kuzey-batıda SOL, güney-batıda SAĞ kol; yön değişince kılıç el değiştirmez);
# kalkan öbür kolda yanda durur, kılıç kolu göğüs hizasında kalkanın üstünden geçer (kalkan kılıcı örtmesin).
# Kılıcın açısı (0 sağ, 90 yukarı), kılıç/kalkan gövdenin önünde mi ve kalkan görünüşü de burada: sockets.py saldırı
# soketlerini doğrudan bu iskeletten alır (el algılama yok). Sağ yön, sol yönün aynasıdır.
# Kullanım: attack_skeleton.py <yön> [block]  -> {"first": [...], "frames": [[...] x4]} (JSON; block: kalkan pozu)
F = 84.0
POSE = {
  'south': {
    'idle': {'NOSE': (43.5, 36.5), 'RIGHT EYE': (37, 34), 'LEFT EYE': (50, 34), 'RIGHT EAR': (31, 33), 'LEFT EAR': (56, 33),
             'NECK': (43.5, 42), 'RIGHT SHOULDER': (35, 45), 'LEFT SHOULDER': (52, 45),
             'RIGHT ELBOW': (31, 51), 'RIGHT ARM': (27, 56), 'LEFT ELBOW': (56, 51), 'LEFT ARM': (60, 56),
             'RIGHT HIP': (38, 58), 'LEFT HIP': (49, 58), 'RIGHT KNEE': (37, 63), 'LEFT KNEE': (50, 63),
             'RIGHT LEG': (36, 68), 'LEFT LEG': (51, 68)},
    # kılıç kolu (SOL, ekranın sağı): hazırlık -> vuruş -> bitiş -> toparlanma; (dirsek, el, önde mi)
    'sword': [((58, 46), (63, 42), False), ((56, 50), (52, 55), True), ((45, 46), (36, 44), True), ((40, 45), (31, 43), True)],
    # kalkan kolu (SAĞ, ekranın solu): yanda, bekleme duruşuna yakın
    'shield': [((30, 51), (25, 57))] * 4,
    'angles': [60, -50, 170, 160], 'sword_front': [False, True, True, True], 'shield_front': True, 'shield_view': 'south',
  },
  'west': {
    # sola bakış: görünen (yakın) kol SOL kol, kalkanlı SAĞ kol gövdenin arkasında
    'idle': {'NOSE': (32, 37), 'RIGHT EYE': (34, 34), 'LEFT EYE': (39, 34), 'RIGHT EAR': (49, 33), 'LEFT EAR': (49, 35),
             'NECK': (42, 42), 'RIGHT SHOULDER': (40, 45), 'LEFT SHOULDER': (46, 46),
             'RIGHT ELBOW': (39, 51), 'RIGHT ARM': (40, 56), 'LEFT ELBOW': (49, 52), 'LEFT ARM': (47, 59),
             'RIGHT HIP': (41, 57), 'LEFT HIP': (43, 57), 'RIGHT KNEE': (41, 63), 'LEFT KNEE': (43, 63),
             'RIGHT LEG': (41, 68), 'LEFT LEG': (44, 69)},
    'sword': [((53, 46), (58, 42), True), ((38, 47), (30, 47), True), ((40, 52), (34, 56), True), ((44, 53), (40, 58), True)],
    'shield': [((40, 50), (36, 50))] * 4,
    'shield_z': 1, 'hidden': ('RIGHT EYE', 'RIGHT EAR'),
    'angles': [20, 175, -150, -120], 'sword_front': [True] * 4, 'shield_front': False, 'shield_view': 'south-west',
  },
  'north': {
    # sırtı dönük: SOL kol ekranın solunda (kılıç), SAĞ kol ekranın sağında (kalkan); yüz görünmez
    'idle': {'NOSE': (43.5, 32), 'RIGHT EYE': (50, 30), 'LEFT EYE': (37, 30), 'RIGHT EAR': (57, 32), 'LEFT EAR': (30, 32),
             'NECK': (43.5, 40), 'RIGHT SHOULDER': (52, 44), 'LEFT SHOULDER': (35, 44),
             'RIGHT ELBOW': (56, 50), 'RIGHT ARM': (60, 56), 'LEFT ELBOW': (31, 50), 'LEFT ARM': (28, 56),
             'RIGHT HIP': (48, 57), 'LEFT HIP': (39, 57), 'RIGHT KNEE': (49, 63), 'LEFT KNEE': (38, 63),
             'RIGHT LEG': (49, 68), 'LEFT LEG': (38, 68)},
    'sword': [((26, 47), (20, 50), True), ((31, 42), (32, 36), False), ((46, 40), (52, 37), False), ((56, 42), (60, 44), False)],
    'shield': [((56, 50), (60, 56))] * 4,
    'shield_z': 7, 'hidden': ('NOSE', 'RIGHT EYE', 'LEFT EYE'),
    'angles': [-150, 120, 45, 10], 'sword_front': [True, False, False, False], 'shield_front': False, 'shield_view': 'north',
  },
  'south-west': {
    # sola-aşağı: kılıç ekranın solundaki (SAĞ) kolda, kalkan ekranın sağındaki (SOL) kolda
    'idle': {'NOSE': (40, 37), 'RIGHT EYE': (34, 34), 'LEFT EYE': (46, 34), 'RIGHT EAR': (32, 31), 'LEFT EAR': (55, 33),
             'NECK': (42, 41), 'RIGHT SHOULDER': (37, 44), 'LEFT SHOULDER': (51, 43),
             'RIGHT ELBOW': (33, 49), 'RIGHT ARM': (29, 54), 'LEFT ELBOW': (56, 50), 'LEFT ARM': (59, 57),
             'RIGHT HIP': (40, 57), 'LEFT HIP': (48, 57), 'RIGHT KNEE': (38, 63), 'LEFT KNEE': (50, 63),
             'RIGHT LEG': (36, 67), 'LEFT LEG': (51, 69)},
    'sword_arm': 'RIGHT',
    'sword': [((33, 44), (30, 40), False), ((31, 48), (26, 52), True), ((36, 48), (44, 48), True), ((42, 46), (48, 45), True)],
    'shield': [((56, 51), (60, 56))] * 4,
    # hazırlıkta kılıç yukarı-sola (başın arkasında kaybolmasın), bitişte sağa-yukarı (kalkanın içine girmesin)
    'angles': [120, -175, 10, 30], 'sword_front': [True, True, True, True], 'shield_front': True, 'shield_view': 'south-west',
  },
  'north-west': {
    # sola-yukarı (sırtı dönük): kılıç ekranın solundaki (SOL) kolda, kalkan ekranın sağındaki (SAĞ) kolda
    'idle': {'NOSE': (36, 33), 'RIGHT EYE': (46, 30), 'LEFT EYE': (36, 30), 'RIGHT EAR': (55, 30), 'LEFT EAR': (33, 34),
             'NECK': (43, 40), 'RIGHT SHOULDER': (51, 43), 'LEFT SHOULDER': (36, 44),
             'RIGHT ELBOW': (55, 47), 'RIGHT ARM': (56, 52), 'LEFT ELBOW': (31, 50), 'LEFT ARM': (28, 57),
             'RIGHT HIP': (47, 57), 'LEFT HIP': (39, 57), 'RIGHT KNEE': (49, 62), 'LEFT KNEE': (37, 63),
             'RIGHT LEG': (49, 65), 'LEFT LEG': (37, 68)},
    'sword': [((27, 48), (22, 52), True), ((30, 42), (26, 38), False), ((38, 38), (44, 36), False), ((48, 39), (54, 42), False)],
    'shield': [((55, 47), (57, 52))] * 4,
    'shield_z': 7, 'hidden': ('NOSE', 'RIGHT EYE', 'LEFT EYE', 'RIGHT EAR'),
    # 3. karede kılıç başın arkasında tamamen kaybolmasın: ucu başın sağından çıksın
    'angles': [-105, 165, 15, 25], 'sword_front': [True, False, False, False], 'shield_front': False, 'shield_view': 'north-west',
  },
}
def frame(base, sword, shield, shield_z=7, hidden=(), sword_arm='LEFT'):
    p = dict(base)
    (se, sh, front) = sword; (ke, kh) = shield
    other = 'RIGHT' if sword_arm == 'LEFT' else 'LEFT'
    p[sword_arm + ' ELBOW'] = se; p[sword_arm + ' ARM'] = sh
    p[other + ' ELBOW'] = ke; p[other + ' ARM'] = kh
    out = []
    for k, (x, y) in p.items():
        z = 5
        if k in (sword_arm + ' ELBOW', sword_arm + ' ARM'): z = 9 if front else 1
        if k in (other + ' ELBOW', other + ' ARM'): z = shield_z
        if k in hidden: z = 0
        out.append({'label': k, 'x': round(x / F, 4), 'y': round(y / F, 4), 'z_index': z})
    return out
# Kalkan (blok) pozları: kılıç kolu bekleme duruşunda sabit, kalkan kolu dört karede göğsün önüne kalkar ve son karede
# bekler. Kalkan soketi o elin üstüne oturur.
BLOCK = {
  'south': {
    'shield': [((31, 50), (30, 54)), ((31, 49), (34, 51)), ((32, 48), (39, 49)), ((32, 48), (39, 49))],
  },
}
def block_frames(d):
    P = POSE[d]; B = BLOCK[d]
    arm = P.get('sword_arm', 'LEFT'); other = 'RIGHT' if arm == 'LEFT' else 'LEFT'
    idle = P['idle']
    sword = (idle[arm + ' ELBOW'], idle[arm + ' ARM'], False)
    # kalkan kolu gövdenin önünde (z yüksek)
    return [frame(idle, sword, B['shield'][i], shield_z=9, sword_arm=arm) for i in range(4)]
def block_sockets(d):
    P = POSE[d]; B = BLOCK[d]
    return [{'s': list(B['shield'][i][1]), 'sf': True, 'view': 'south'} for i in range(4)]
def sockets(d):
    # saldırı soketleri: kılıç eli = SOL el, kalkan = SAĞ el (iskeletteki el noktası, piksel)
    P = POSE[d]
    return [{'w': list(P['sword'][i][1]), 'a': P['angles'][i], 'wf': P['sword_front'][i], 'wv': True,
             's': list(P['shield'][i][1]), 'sf': P['shield_front'], 'view': P['shield_view']} for i in range(4)]
if __name__ == '__main__':
    d = sys.argv[1]; P = POSE[d]
    if len(sys.argv) > 2 and sys.argv[2] == 'block':
        arm = P.get('sword_arm', 'LEFT'); other = 'RIGHT' if arm == 'LEFT' else 'LEFT'
        first = frame(P['idle'], (P['idle'][arm + ' ELBOW'], P['idle'][arm + ' ARM'], False),
                      (P['idle'][other + ' ELBOW'], P['idle'][other + ' ARM']), shield_z=9, sword_arm=arm)
        json.dump({'first': first, 'frames': block_frames(d)}, sys.stdout, separators=(',', ':'))
        sys.exit(0)
    arm = P.get('sword_arm', 'LEFT'); other = 'RIGHT' if arm == 'LEFT' else 'LEFT'
    opt = {'shield_z': P.get('shield_z', 7), 'hidden': P.get('hidden', ()), 'sword_arm': arm}
    first = frame(P['idle'], (P['idle'][arm + ' ELBOW'], P['idle'][arm + ' ARM'], d in ('west', 'south-west')),
                  (P['idle'][other + ' ELBOW'], P['idle'][other + ' ARM']), **opt)
    frames = [frame(P['idle'], P['sword'][i], P['shield'][i], **opt) for i in range(4)]
    json.dump({'first': first, 'frames': frames}, sys.stdout, separators=(',', ':'))
