import sys, json, os; sys.path.insert(0, os.path.dirname(__file__)); import attack_skeleton
# Aşağı ve yukarı koşu (4 kare) için PixelLab iskeletleri (animate_with_skeleton_v3). Kollar ve bacaklar çapraz zıt
# sallanır (sağ bacak öndeyken sol kol önde); eski koşuda iki kol birlikte açılıp kapanıyordu (at sürer gibi).
# Kareler: 0 sağ bacak önde, 1 geçiş (gövde yukarıda), 2 sol bacak önde, 3 geçiş.
# Aşağıda "ön" kameraya doğru (ayak ekranda aşağı, el gövdenin önünde); yukarıda "ön" kameradan uzak (ayak yukarı, el
# gövdenin arkasında gizlenir). Koordinatlar 84x84 gövde karesinde piksel (attack_skeleton.POSE bekleme duruşu).
# Kullanım: run_skeleton.py <south|north>  -> {"first": [...], "frames": [[...] x4]}
F = attack_skeleton.F
HEAD = attack_skeleton.HEAD
# (diz, ayak) öne atılan / geride kalan bacak; (dirsek, el, z) öne / geriye sallanan kol. Taraf: 'R' sağ, 'L' sol.
RUN = {
  'south': {
    'leg': {'R': {'fwd': ((37, 64), (37, 71)), 'back': ((37, 61), (36, 65)), 'pass': ((37, 62), (37, 67))},
            'L': {'fwd': ((50, 64), (50, 71)), 'back': ((50, 61), (51, 65)), 'pass': ((50, 62), (50, 67))}},
    'arm': {'R': {'fwd': ((32, 52), (34, 56), 9), 'back': ((31, 49), (29, 52), 3), 'pass': ((31, 51), (28, 55), 5)},
            'L': {'fwd': ((55, 52), (53, 56), 9), 'back': ((56, 49), (58, 52), 3), 'pass': ((56, 51), (59, 55), 5)}},
  },
  'north': {
    'leg': {'R': {'fwd': ((49, 61), (49, 65)), 'back': ((49, 64), (49, 71)), 'pass': ((49, 62), (49, 67))},
            'L': {'fwd': ((38, 61), (38, 65)), 'back': ((38, 64), (38, 71)), 'pass': ((38, 62), (38, 67))}},
    'arm': {'R': {'fwd': ((55, 49), (54, 52), 3), 'back': ((56, 51), (58, 57), 9), 'pass': ((56, 50), (59, 55), 7)},
            'L': {'fwd': ((32, 49), (33, 52), 3), 'back': ((31, 51), (29, 57), 9), 'pass': ((31, 50), (28, 55), 7)}},
  },
}
# kare -> (sağ bacak, sol bacak, sağ kol, sol kol, baş/gövde zıplaması)
CYCLE = [('fwd', 'back', 'back', 'fwd', 0), ('pass', 'pass', 'pass', 'pass', -1),
         ('back', 'fwd', 'fwd', 'back', 0), ('pass', 'pass', 'pass', 'pass', -1)]
SIDE = {'R': 'RIGHT', 'L': 'LEFT'}
def frames(d):
    P = attack_skeleton.POSE[d]; R = RUN[d]; hidden = P.get('hidden', ())
    out = []
    for rl, ll, ra, la, bob in CYCLE:
        p = dict(P['idle']); z = {}
        for k in HEAD + ('RIGHT HIP', 'LEFT HIP'): p[k] = (p[k][0], p[k][1] + bob)
        for s, phase in (('R', rl), ('L', ll)):
            p[SIDE[s] + ' KNEE'], p[SIDE[s] + ' LEG'] = R['leg'][s][phase]
        for s, phase in (('R', ra), ('L', la)):
            e, h, zi = R['arm'][s][phase]
            p[SIDE[s] + ' ELBOW'] = (e[0], e[1] + bob); p[SIDE[s] + ' ARM'] = (h[0], h[1] + bob)
            z[SIDE[s] + ' ELBOW'] = z[SIDE[s] + ' ARM'] = zi
        out.append([{'label': k, 'x': round(x / F, 4), 'y': round(y / F, 4),
                     'z_index': 0 if k in hidden else z.get(k, 5)} for k, (x, y) in p.items()])
    return out
def first(d):
    P = attack_skeleton.POSE[d]; hidden = P.get('hidden', ())
    return [{'label': k, 'x': round(x / F, 4), 'y': round(y / F, 4), 'z_index': 0 if k in hidden else 5}
            for k, (x, y) in P['idle'].items()]
if __name__ == '__main__':
    d = sys.argv[1]
    json.dump({'first': first(d), 'frames': frames(d)}, sys.stdout, separators=(',', ':'))
